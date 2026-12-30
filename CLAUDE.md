# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

Aurora Coinly is a personal finance REST API (.NET 10 / C# 14, EF Core + PostgreSQL) built with Clean Architecture: `Domain` ← `Application` ← `Infrastructure` ← `Api`. All endpoints are mounted under the `/api/v1/coinly` route prefix; Swagger is at `/swagger` (Development and Staging only).

## Commands

The solution file is `Aurora Coinly.slnx` (quote it — the name has a space).

```bash
dotnet restore "Aurora Coinly.slnx"
dotnet build "Aurora Coinly.slnx"
dotnet test "Aurora Coinly.slnx"

# Single test project / single test
dotnet test test/Aurora.Coinly.Domain.UnitTests
dotnet test test/Aurora.Coinly.ArchitectureTests --filter-method "*.Request_Should_BeSealed"

# Run the API (needs PostgreSQL; connection string "AuroraCoinlyConnection")
dotnet run --project src/Aurora.Coinly.Api

# Full stack: API (5000/5001), PostgreSQL (5432), Seq (UI 8080, OTLP ingest 5341)
docker compose up -d

# EF Core migrations
dotnet ef migrations add <Name> --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --output-dir Database/Migrations
dotnet ef database update --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api
```

Migrations are applied automatically at startup in every environment, Production included (`ApplyMigrationsAsync`, ADR 0001), unless `Database:ApplyMigrationsOnStartup` is `false`. A model change without its migration stops the API from starting; check it with `dotnet ef migrations has-pending-model-changes` and the same `--project` and `--startup-project`.

CI (`.github/workflows/build.yml`) runs restore → build (Release) → test on pushes to `main`/`staging`, then builds the Docker image to GHCR and triggers a Dokploy deploy webhook. Pull requests to `main`/`staging` only build and test. A `vX.Y.Z` tag (matching `<Version>` in `Directory.Build.props`) re-tags the already-built image without rebuilding; see `.claude/rules/build-and-packaging.md`.

## Build strictness

`Directory.Build.props` sets `TreatWarningsAsErrors`, `AnalysisMode=All`, `EnforceCodeStyleInBuild`, and adds SonarAnalyzer to every project. Many `.editorconfig` style rules are severity `error`. **Any analyzer or style warning breaks the build** — expect to fix style issues (e.g. namespace must match folder, explicit accessibility modifiers, no `this.` qualification) rather than ignore them. Suppress Sonar rules only locally with `#pragma warning disable` when justified (see `ICommand.cs`).

Package versions are centrally managed in `Directory.Packages.props` — add `<PackageReference>` without a version in the `.csproj` and put the version there.

## Architecture

### Request flow (vertical slices, no MediatR)

Each use case lives in its own folder: `src/Aurora.Coinly.Application/<Feature>/<UseCase>/` containing `XxxCommand`/`XxxQuery`, its handler `XxxHandler` and optionally `XxxValidator` (named after the use case: `CreateWalletCommand` → `CreateWalletHandler`, `CreateWalletValidator`). The matching endpoint is one class per file in `src/Aurora.Coinly.Api/Endpoints/<Feature>/`.

- Custom messaging abstractions in `Application/Abstractions/Messaging`: `ICommand`, `ICommand<TResponse>`, `IQuery<TResponse>`, `ICommandHandler<>`, `ICommandHandler<,>`, `IQueryHandler<,>`, `IDomainEventHandler<>`, `IDomainEventsDispatcher`.
- Handlers are auto-registered via Scrutor assembly scanning (`Application/DependencyInjection.cs`) and decorated, outermost first, with `LoggingBehavior`, `PerformanceBehavior` (warns over 500 ms), `ValidationBehavior` (runs FluentValidation validators, for commands and queries) and `ConcurrencyBehavior` (commands only: a concurrent update of the same row is a 409).
- Endpoints implement `IBaseEndpoint.MapEndpoint`, are discovered by reflection (`BaseEndpointExtensions`), and inject the handler interface directly (e.g. `ICommandHandler<CreateWalletCommand, Guid>`). Endpoints map an API request record → command, call `handler.Handle`, and convert with `result.Match(onSuccess, ApiResponses.Problem)`.
- Endpoint tag names live in `Endpoints/EndpointTags.cs`. Most endpoints call `.RequireAuthorization()`; the anonymous ones (`auth/login`, `auth/refresh`) are rate limited per IP. The current user comes from `IUserContext.UserId`.

### Results and errors

Handlers return `Result` / `Result<T>` (Domain `Abstractions/Result.cs`) instead of throwing. Errors are `BaseError` instances with a `BaseErrorType` (Failure/Validation/NotFound/Conflict/Forbidden/Unauthorized), defined as static fields in per-aggregate `XxxErrors` classes (e.g. `WalletErrors`). `ApiResponses.Problem` maps the error type to an HTTP status and ProblemDetails; validation failures surface as a `ValidationError` with an `errors` extension.

### Domain model

- Entities inherit `BaseEntity` (Guid `Id`, domain event list), are `sealed`, have a private parameterless ctor (for EF), and are constructed only through a `public static Create(...)` factory. Behavior lives on the entity and returns `Result`.
- Value objects are `sealed record`s that implement the marker `IValueObject`: `Money`, `Currency`, `Color`, `Icon`, `DateRange` in `Domain/Shared`, `BillingCycle` in `Domain/Methods`, and `Email` and `Password` in `Domain/Users`.
- Domain events derive from `DomainEvent`, are `sealed`, and end with `Event` (e.g. `UserCreatedDomainEvent`). They go in the `Events/` folder of their aggregate, one file per event, as in `Users/Events/`.
- `Budget`, `AnnualGoal`, `SavingsContribution` and `ExpectedIncome` inherit `RecurringAmount` (`Domain/Shared`), the only base class between `BaseEntity` and an aggregate: a monthly amount that repeats until it changes or ends.

### Domain events via Outbox

Domain events are **not** dispatched in-process on save. Flow:
1. Entity raises an event via `AddDomainEvent`.
2. `InsertOutboxMessagesInterceptor` (EF `SaveChangesInterceptor`) serializes events (Newtonsoft + `SerializerSettings.Instance`, with a type allow-list: only Domain events and value objects) into the `outbox_messages` table in the same transaction.
3. Quartz `ProcessOutboxJob` polls (`Outbox:IntervalInSeconds`, `Outbox:BatchSize`), deserializes, and dispatches through `DomainEventsDispatcher` to all `IDomainEventHandler<T>` implementations, in one scope per event. A failed message is retried on the next runs, up to `Outbox:MaxAttempts`.

No event has a handler today: only `User` raises events, and the job just marks them as processed. The dashboard, the budgets and the plan of a month use no events: their figures are added up on every query. A new event handler delegates to another command handler and recalculates instead of adding and subtracting, so it can run twice or out of order (delivery is at least once). Changing an event's shape affects already-persisted outbox rows.

### Persistence

- `ApplicationDbContext` uses schema `coinly`, snake_case naming (`UseSnakeCaseNamingConvention`), and applies all `IEntityTypeConfiguration` classes from `Infrastructure/Configurations`.
- Application code depends on `ICoinlyDbContext` (scoped, one context per request). A handler with several queries awaits them one after another (see `GetDashboardHandler`).
- Time comes from `IDateTimeService` (`UtcNow`, `Today`) — don't use `DateTime.UtcNow` directly in handlers.

### Configuration

Key sections: `ConnectionStrings:AuroraCoinlyConnection`, `Database:ApplyMigrationsOnStartup`, `Bootstrap` (`BootstrapOptions`, the first user: there is no registration), `Jwt` (`JwtAuthOptions`), `Encryption` (`EncryptionOptions`), `Outbox`, `RateLimiting:Auth`, `Cors:AllowedOrigins`. `Jwt`, `Outbox` and `RateLimiting:Auth` are validated on startup. Secrets are expected from user secrets / environment variables (docker-compose mounts the user-secrets folder).

## Conventions enforced by architecture tests

`test/Aurora.Coinly.ArchitectureTests` (NetArchTest) fails if these are violated, which fails CI:

- Layer dependencies: Domain → nothing; Application ↛ Infrastructure/Api; Infrastructure ↛ Api. Domain references only `System.*` assemblies. Infrastructure depends on Application only through `Application.Abstractions`, never on a use-case slice.
- Commands/queries: `sealed`, names end with `Command`/`Query`.
- Command/query handlers and validators: `sealed`, **not public** (use `internal`), named after the command or query they handle without its `Command`/`Query` suffix: `{UseCase}Handler` and `{UseCase}Validator`.
- Domain event handlers: `sealed`, suffix `EventHandler`.
- Endpoints: `public sealed`.
- Entities: `sealed`, private parameterless ctor, public static `Create`, no public setters (`init` is allowed). Domain events: `sealed`, inherit `DomainEvent`, suffix `Event`.
- Value objects (`IValueObject`): `sealed record`, no public ctor, public static `Create` returning `Result<T>` (except the positional `Money`, and `Currency`, a catalog resolved with `FromCode`). Every public record in Domain outside `Abstractions` must implement `IValueObject`.
- Errors: a public static class in Domain is an `XxxErrors` class, and it exposes only `static readonly BaseError` fields whose code starts with `Xxx.`, or static methods returning `BaseError` for parameterized errors. No enums in `Domain.Shared`.
- EF model: `Wallet`, `Transaction`, `User` and `UserToken` have the `xmin` concurrency token.

## Tests

- `Aurora.Coinly.Domain.UnitTests` — xUnit + AwesomeAssertions, organized per aggregate.
- `Aurora.Coinly.Application.UnitTests` — xUnit + AwesomeAssertions + NSubstitute, handlers and helpers against a substituted `ICoinlyDbContext`.
- `Aurora.Coinly.ArchitectureTests` — xUnit + NetArchTest + Shouldly.
- There are no integration tests yet, though `Program` is exposed as `public partial class` for future `WebApplicationFactory` use.
- The test projects are xUnit v3 on Microsoft.Testing.Platform (MTP). `global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`, which the .NET 10 SDK needs for `dotnet test` to run them; every test project must use MTP, or `dotnet test` refuses to start. Narrow a run with `--filter-class` / `--filter-method`.
- `dotnet test` exits with 0 when every test passed and with 8 when no test ran (a filter that matched nothing); any other code is a failure. `MSB3021` / `MSB3027` ("file is locked by another process") means the API is running: stop it and run again. A change is done only when `dotnet test "Aurora Coinly.slnx"` exits with 0.

## Area-specific rules

Detailed conventions live in `.claude/rules/` and load automatically when you read files matching their `paths:`. When creating something in an area without reading its existing files first, read the relevant rule.

| Rule | Covers |
|---|---|
| `ef-core-queries.md` | `UserId` ownership filter, several queries in one handler, query shape, raw SQL, tracking and `Update()`, pagination |
| `concurrency.md` | `xmin` concurrency token, the behavior that translates conflicts, aggregates still unprotected |
| `authentication.md` | Refresh token hashing and rotation, filtered token includes, 401 vs 400, rate limit, known gaps |
| `domain-model.md` | Enum placement, value objects, `Money`, soft delete, wallet balances and history, event payloads |
| `domain-events-outbox.md` | Outbox flow, eventual consistency, retries and recovery, idempotent handlers, serialization and allowed types, job conventions |
| `startup-and-migrations.md` | Migrations on startup, first user, configuration sections, validation and secrets, pipeline order, Quartz |
| `health-and-observability.md` | `/health` and `/alive`, error responses, Swagger, OpenTelemetry/Seq |
| `unit-tests.md` | Domain and Application test layout, `Seed` and `MockDbSetHelper`, fixed dates, assertions, naming |
| `architecture-tests.md` | NetArchTest pitfalls (`.Or()`, records, zero-type selectors), what the selectors cover |
| `build-and-packaging.md` | No spaces in project names, central package management, warnings as errors, CI |
| `documentation.md` | `docs/` layout, feature/story/spec/plan/ADR naming, header and status lifecycle, Spanish for new documents |

When a change introduces a new area-specific decision, add it to the matching rule (or a new one), not here. This file only changes when the architecture, stack or workflow changes.

## Workflow

1. Ask clarifying questions if requirements are unclear.
2. Propose a plan and list files to change.
3. Implement the smallest viable change.
4. Add or update tests when appropriate.
5. Verify with `dotnet test "Aurora Coinly.slnx"`.

Scale the process to the change:
- **Idea or roadmap item** to define or prioritize first: `backlog` (the feature) → `story` (each user story) → `spec`, which decides whether it is bounded or architectural.
- **Bounded** (an existing flow: a handler, an entity, an endpoint): short design in chat, approval, then implement with `domain-entity` / `create-feature` / `unit-testing`.
- **Architectural** (new feature, several aggregates, a new pattern or dependency, a complex migration): `spec` → `write-plan` → `execute-plan`, with documents in `docs/` (see `.claude/rules/documentation.md`).
- Before a PR: the `code-reviewer` agent.

Agent: `code-reviewer` (branch diff: correctness, layering, data ownership, EF query shape, migrations, conventions and test gaps; read-only).

## Working conventions

- Talk to the user in Spanish; code, commits and PRs are in English.
- Never commit, push or open a PR until asked. An approved plan authorizes one commit per task during `execute-plan`, nothing more.
- Stage files one by one (`git add <file>`), never `git add -A` / `git add .`. Local changes to `appsettings.Development.json` and `.claude/settings.local.json` never go into a commit.
- Branches are `feature/<topic>` from `origin/staging`; PRs target `staging`, and `staging` is merged into `main`.
- On Windows, run shell commands with the Bash tool, not PowerShell.
