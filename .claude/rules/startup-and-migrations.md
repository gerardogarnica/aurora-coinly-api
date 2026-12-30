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

- `Program.cs` calls `ApplyMigrationsAsync` (`Api/Extensions/MigrationServiceExtensions.cs`) on startup in **every environment, Production included**, unless `Database:ApplyMigrationsOnStartup` is `false` (it is `true` when missing). The decision and its costs are in `docs/architecture/adr/0001-apply-migrations-on-startup.md`.
- The API listens only after the migrations and the first user seeding end, so a migration that fails takes the deploy down. Review migrations with the `code-reviewer` agent before merging into `staging`, and back up the production database before merging a release with migrations into `main`.
- **A model change without its migration also stops the API**: `MigrateAsync` throws on EF's `PendingModelChangesWarning`. No test catches it, so run `dotnet ef migrations has-pending-model-changes` after any change to an entity or its configuration.
- Migrations live in `Infrastructure/Database/Migrations/` (pass `--output-dir Database/Migrations`). The history table is `coinly.__EFMigrationsHistory`.
- There is a single `InitialMigration` (`20261230165732`). It replaced the whole previous history on 2026-12-30, before the first 2.0 release. A database that still has the old history fails with `relation "categories" already exists`: drop its `coinly` schema, history table included, and start the API again. That deletes its data.
- The columns have no database defaults, because EF always sends every value. SQL written by hand (a data import) must give a value to every `NOT NULL` column, such as `users.is_active` or `outbox_messages.attempts`.
- Don't edit an applied migration, nor replace the history again once production has data; add a new one.
- Generated migrations are committed as scaffolded. The `[**/Migrations/*.cs]` section at the end of `.editorconfig` turns off IDE0161 (block-scoped namespace) and CA1861 (constant arrays in `InsertData` and composite indexes) for them, so don't hand-edit a new migration to satisfy the analyzers.

## First user

There is no registration, so `SeedBootstrapUserAsync` (`Api/Extensions/SeedingServiceExtensions.cs`) creates the first user from the `Bootstrap` section, right after the migrations and in every environment:

- Without `FirstUserEmail`, or when a user with that email exists, it does nothing. It never updates an existing user, so changing the password in the configuration has no effect.
- `FirstUserPassword` is only needed to create the user, and can be removed afterwards. With an email, no such user and no password, the API doesn't start.
- The password is hashed, but `MustBeStrongPassword` isn't applied to it.
- The user is a `Member` with a random id. Data imported from another database must point to that id.

## Configuration

| Section | Bound to | Notes |
|---|---|---|
| `ConnectionStrings:AuroraCoinlyConnection` | Npgsql | Docker Compose provides Postgres on 5432 (`auroracoinly` / `postgres`). Without it the API doesn't start |
| `Database:ApplyMigrationsOnStartup` | read in `Program.cs` | `true` when missing |
| `Bootstrap` | `BootstrapOptions` | `FirstUserEmail`, `FirstUserPassword`, `FirstUserFirstName`, `FirstUserLastName`. Optional |
| `Jwt` | `JwtAuthOptions` | `Key` (at least 32 bytes), `Issuer`, `Audience`, `LifeTimeInMinutes`, `RefreshTokenExpirationDays` |
| `Encryption` | `EncryptionOptions` | `MasterKey` (base64). `EncryptionService` is still registered, but nothing uses it since passwords moved to PBKDF2 hashes, so it isn't validated |
| `Outbox` | `OutboxOptions` | `IntervalInSeconds`, `BatchSize`, `MaxAttempts` (5 when missing) |
| `RateLimiting:Auth` | `RateLimitingExtensions` | `PermitLimit` (10) and `WindowInSeconds` (60), per client IP |
| `Cors:AllowedOrigins` | `CorsExtensions.FrontendPolicy` | empty array in `appsettings.json` |

- `JwtAuthOptions` and `OutboxOptions` are validated with `ValidateOnStart`, and `RateLimiting:Auth` when the services are registered: a missing or wrong value stops the API with a message that names the section, never the secret. `Program.cs` runs the `ValidateOnStart` checks (`IStartupValidator`) before the migrations, so a wrong configuration never touches the database. A new options class gets the same treatment.
- **Behind a reverse proxy set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`** (staging and production). Without it every request seems to come from the proxy, and all the clients share one rate limit.
- Secrets (`Jwt:Key`, `Encryption:MasterKey`, `Bootstrap:FirstUserPassword`, the connection string password) come from user secrets locally and environment variables in staging/production (`Jwt__Key`). `appsettings.Development.json` keeps placeholders. **Never commit real values**, and never stage local changes to `appsettings.Development.json` along with feature work.

## Pipeline order

`Program.cs` maps the endpoints under the `/api/v1/coinly` route group, and `/health` and `/alive` outside it. Then: Swagger (Development/Staging) → options validation → migrations → first user → `UseHttpsRedirection` (Development only: in the other environments the proxy ends TLS) → `UseCors(FrontendPolicy)` → `UseExceptionHandler` → `UseStatusCodePages` → `UseRateLimiter` → `UseAuthentication` → `UseAuthorization`. A new middleware that must see authenticated requests goes after `UseAuthentication`; one whose responses need CORS headers goes after `UseCors`, as the rate limiter does so that the browser can read a 429.

## Quartz

Quartz is registered with `WaitForJobsToComplete = true`; jobs are configured through `IConfigureOptions<QuartzOptions>` (`ConfigureProcessOutboxJob`). A new recurring job follows that pattern and reads its interval from its own options section.
