---
name: create-feature
description: Implements a vertical feature slice — classifies the use case as a command or a query, writes the Application slice (command/query, handler, validator, model DTO) and the Minimal API endpoint. Use when the user asks to implement a feature or use case from a spec, add an operation like "create/update/delete/pay/transfer X", expose an endpoint or route, or fetch data with "get X by id" or "list all X". Also use when modifying an existing handler, validator, or endpoint.
argument-hint: <use case, e.g. "archive a budget" or "list transactions due this week">
---

# Create a feature

Classify the use case, write the Application slice, expose the endpoint.

The domain entity must already exist — if it does not, or a business rule has no home yet, start with the `domain-entity` skill.

## Workflow

1. **Classify.** A state change is a **command**; a read is a **query**. Name it verb + entity: `TransferBetweenWalletsCommand`, `GetBudgetListQuery`.
2. **Check the domain first.** If the operation needs a new aggregate method, a new `{Entity}Errors` entry, or a new domain event, add those before writing the handler. The rule belongs in the aggregate, never in the handler.
3. **Write the Application slice** in `src/Aurora.Coinly.Application/{Feature}/{UseCase}/`. Templates: [references/command-slice.md](references/command-slice.md) and [references/query-slice.md](references/query-slice.md).
4. **Write the endpoint** in `src/Aurora.Coinly.Api/Endpoints/{Feature}/{UseCase}.cs`. Template: [references/endpoint.md](references/endpoint.md).
5. **Write the tests.** Domain methods the slice relies on get tests in `Aurora.Coinly.Domain.UnitTests` (use the `unit-testing` skill). Handler tests go in `Aurora.Coinly.Application.UnitTests`, following `.claude/rules/unit-tests.md`; the `unit-testing` skill doesn't cover them yet. Also check the endpoint by hand (Swagger or `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`).
6. **Verify** — run `dotnet test "Aurora Coinly.slnx"`. It builds the solution (warnings are errors here) and runs every test project. The feature is done only when it exits with 0; the architecture tests catch most naming, sealing and visibility mistakes in a new slice.

## Command or query

| | Command | Query |
|---|---|---|
| Interface | `ICommand` / `ICommand<T>` | `IQuery<TResponse>` |
| Handler | `ICommandHandler<TCommand>` / `<TCommand, TResponse>` | `IQueryHandler<TQuery, TResponse>` |
| Returns | `Result` / `Result<Guid>` | `Result<TResponse>` |
| Tracking | tracked load, then `SaveChangesAsync` | `AsNoTracking()` for lists; see query-slice.md |
| Validator | yes | yes, when the query has input rules (`GetWalletHistoryValidator`) |

## Conventions

- **Folder = use case.** One folder per use case under `src/Aurora.Coinly.Application/{Feature}/` (e.g. `Wallets/Transfer/`) holding the command/query, its handler and its validator. A query's response record lives in its folder too (`Categories/GetById/CategoryResponse.cs`); no model is shared between a feature's queries.
- **Handlers are `internal sealed`** with a primary constructor, and the method is `Handle` (not `HandleAsync`). The parameter is named `command` in a command handler and `query` in a query handler, after the type it receives; a local `IQueryable` in a query handler takes another name (`categoriesQuery`). Categories, Authentication and `GetUserByIdHandler` follow this; the other handlers still name it `request` and are renamed when their handlers are touched.
- **Handlers and validators are named after the use case** — the command or query name without its `Command`/`Query` suffix: `CreateWalletCommand` → `CreateWalletHandler` and `CreateWalletValidator`, `GetWalletByIdQuery` → `GetWalletByIdHandler`. The architecture tests compare each name with the request it handles and fail otherwise.
- **Commands and queries are `public sealed record`s**; handlers, validators and endpoint request records are `internal`.
- **No manual DI registration.** Scrutor discovers handlers, validators and domain event handlers; endpoints are discovered by reflection. Never touch a `DependencyInjection.cs` for a new slice.
- **Return `Result`, never throw** for an expected failure. Errors come from `{Entity}Errors` in the Domain layer.
- **Validation lives in the validator**, not the handler. It runs automatically for commands and queries; the handler never checks input shape.
- **Every query filters by owner.** Load with `x.UserId == userContext.UserId` (plus the id); nothing found → `{Entity}Errors.NotFound`. Never return another user's row and never answer "forbidden".
- **Data access through `ICoinlyDbContext`.** A handler with several queries awaits them one after another (`GetDashboardHandler`). Application never references Infrastructure.
- **Don't call `Update()` on a tracked entity** — it only needs `SaveChangesAsync`. See `.claude/rules/ef-core-queries.md`.
- **Queries return a response record of their own, never domain entities.** `{Entity}Response` for get by id, `{Entity}SummaryResponse` for a list, mapped in the handler. Every response record, nested ones included, has a unique name, because Swagger uses it as the schema id. Older features still share a `{Entity}Model`; see [query-slice.md](references/query-slice.md).
- **Endpoints implement `IBaseEndpoint`**, resolve the handler interface from DI, close with `result.Match(..., ApiResponses.Problem)`, tag with `EndpointTags`, and call `.RequireAuthorization()`.
- **Time comes from `IDateTimeService`** (`UtcNow`, `Today`), never `DateTime.UtcNow` in a handler.
- **`CancellationToken` is threaded through every async call.**

## The behavior pipeline

Handlers are wrapped by decorators registered with Scrutor's `Decorate(...)` in `Application/DependencyInjection.cs`. Execution order:

```
LoggingBehavior → PerformanceBehavior → ValidationBehavior → ConcurrencyBehavior → handler      (commands)
LoggingBehavior → PerformanceBehavior → ValidationBehavior → handler                            (queries)
```

Logging wraps validation so the log captures the full round-trip, including validation failures. `PerformanceBehavior` sits between them and logs a `Warning` for any request over 500 ms, measured in a `finally` so a request that throws is reported too. A failed validation returns a `ValidationError` (400 with an `errors` extension) without reaching the handler. `ConcurrencyBehavior` returns `ConcurrencyErrors.ConcurrentUpdate` (409) when another request changed the same row first, so handlers don't catch `DbUpdateConcurrencyException`; see `.claude/rules/concurrency.md`. `LoggingBehavior` logs a failure as `Warning` with its error code, and as `Error` only for `BaseErrorType.Failure`; expected outcomes (validation, not found, conflict, unauthorized) are not faults.

## Domain event handlers

A figure that one grouped query can work out (what was spent, what is left) is never stored, so it needs no event. A side effect that does change another aggregate is a domain event handler, not a second write in the command handler. The exception is ending a budget, a goal or a contribution when its subcategory or wallet is archived, which goes in the same save (`RecurringAmountExtensions.EndAsync`). An event handler is named `{Effect}On{Event}EventHandler : IDomainEventHandler<TEvent>` in the folder of the use case that raises the event. None exists today. It builds a command and calls that command's handler; on failure it throws `AuroraCoinlyException` so the outbox records the error. See `.claude/rules/domain-events-outbox.md`.

## Naming

| Artifact | Pattern | Example |
|---|---|---|
| Command | `{Verb}{Entity}Command` | `CreateWalletCommand` |
| Query | `Get{X}Query` | `GetWalletByIdQuery`, `GetWalletListQuery` |
| Command handler | `{UseCase}Handler` | `CreateWalletHandler` |
| Query handler | `{UseCase}Handler` | `GetWalletListHandler` |
| Validator | `{UseCase}Validator` | `CreateWalletValidator` |
| Response (get by id) | `{Entity}Response` in `GetById/` | `CategoryResponse` |
| Response (list item) | `{Entity}SummaryResponse` in `GetList/` | `CategorySummaryResponse` |
| Event handler | `{Effect}On{Event}EventHandler` | `SendWelcomeEmailOnUserCreatedEventHandler` |
| Endpoint | `{UseCase}.cs` in `Endpoints/{Feature}/` | `Endpoints/Wallets/CreateWallet.cs` |
| Request | nested `internal sealed record {UseCase}Request` | inside the endpoint class |
