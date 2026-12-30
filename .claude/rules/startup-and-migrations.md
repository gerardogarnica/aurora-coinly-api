---
paths:
  - "src/Aurora.Coinly.Api/Program.cs"
  - "src/Aurora.Coinly.Api/Extensions/**/*.cs"
  - "src/Aurora.Coinly.Api/DependencyInjection.cs"
  - "src/**/appsettings*.json"
  - "src/Aurora.Coinly.Infrastructure/DependencyInjection.cs"
  - "src/Aurora.Coinly.Infrastructure/Database/Migrations/**"
  - "docker-compose*.yml"
---

# Startup, configuration and migrations

## Migrations

- `Program.cs` calls `ApplyMigrationsAsync` (`Api/Extensions/MigrationServiceExtensions.cs`) only when the environment is Development or Staging. **Production does not migrate on startup**: a release with a migration needs it applied by hand (`dotnet ef database update`, or a generated script) before or with the deploy.
- Because Staging migrates on startup, a broken migration takes the staging deploy down on its first request. Review migrations with the `code-reviewer` agent before merging into `staging`.
- Migrations live in `Infrastructure/Database/Migrations/` (pass `--output-dir Database/Migrations`). The history table is `coinly.__EFMigrationsHistory`.
- Migrations so far: `InitialMigration`, `IncreaseColorMaxLength`, `IncreaseEmailMaxLength`, `ReworkUsersAggregate`, `RedesignCategories`, `RedesignPaymentMethods`, `RedesignWallets`, `RedesignTransactions`, `RedesignBudgets` and `RemoveMonthlySummary`. `ReworkUsersAggregate` deletes every row of `user_tokens` (their raw tokens can't become hashes), so everyone logs in again after it runs. `RedesignCategories` is hand-edited with SQL: it creates a "General" subcategory per existing category and points every transaction to it, so staging keeps its data. `RedesignPaymentMethods` only changes the schema: existing payment methods become `Immediate`, through a hand-set default value, and its `Down` fails if there is any credit method, because `wallet_id` becomes required again. `RedesignWallets` is hand-edited with SQL: it adds savings to the balance, makes every wallet `Daily`, archives the deleted ones, turns the history into signed amounts and deletes the pending outbox messages of the wallet events that no longer exist; its `Down` doesn't bring back the split between available and savings. `RedesignTransactions` only changes the schema and expects no transactions, budget transactions, summaries or pending outbox messages: a `Removed` transaction can't be read anymore, and the events moved to another namespace. `RedesignBudgets` only changes the schema and expects a database with nothing but users: with rows in `budgets` it fails, so the API doesn't start, and expense subcategories created before it are left without a budget type. `RemoveMonthlySummary` drops the `monthly_summaries` table and an index that only served it. In production, apply it after deploying, because the previous version still uses the table; its `Down` brings the table back empty. Don't edit an applied migration; add a new one.
- Generated migrations are committed as scaffolded. The `[**/Migrations/*.cs]` section at the end of `.editorconfig` turns off IDE0161 (block-scoped namespace) and CA1861 (constant arrays in `InsertData` and composite indexes) for them, so don't hand-edit a new migration to satisfy the analyzers.

## Configuration

| Section | Bound to | Notes |
|---|---|---|
| `ConnectionStrings:AuroraCoinlyConnection` | Npgsql | Docker Compose provides Postgres on 5432 (`auroracoinly` / `postgres`) |
| `Jwt` | `JwtAuthOptions` | `Key`, `Issuer`, `Audience`, `LifeTimeInMinutes`, `RefreshTokenExpirationDays` |
| `Encryption` | `EncryptionOptions` | `MasterKey` (base64). `EncryptionService` is still registered, but nothing uses it since passwords moved to PBKDF2 hashes. |
| `Outbox` | `OutboxOptions` | `IntervalInSeconds`, `BatchSize` |
| `Cors:AllowedOrigins` | `CorsExtensions.FrontendPolicy` | empty array in `appsettings.json` |

- None of these options is validated on start: a missing `Jwt:Key` or `Outbox:IntervalInSeconds` shows up as a failure at first use, not as a startup error. Adding `ValidateOnStart` is a welcome change when touching an options class.
- Secrets (`Jwt:Key`, `Encryption:MasterKey`, the connection string password) come from user secrets locally and environment variables in staging/production (`Jwt__Key`). `appsettings.Development.json` keeps placeholders. **Never commit real values**, and never stage local changes to `appsettings.Development.json` along with feature work.

## Pipeline order

`Program.cs` maps endpoints under the `aurora/coinly/` route group, then: Swagger → migrations (Dev/Staging) → `UseHttpsRedirection` → `UseCors(FrontendPolicy)` → `UseExceptionHandler` → `UseStatusCodePages` → `UseAuthentication` → `UseAuthorization`. A new middleware that must see authenticated requests goes after `UseAuthentication`; one whose responses need CORS headers goes after `UseCors`.

## Quartz

Quartz is registered with `WaitForJobsToComplete = true`; jobs are configured through `IConfigureOptions<QuartzOptions>` (`ConfigureProcessOutboxJob`). A new recurring job follows that pattern and reads its interval from its own options section.
