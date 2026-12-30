# Error catalogs and domain events

## Domain errors

The error type is `BaseError` (`Domain/Abstractions/BaseError.cs`). Build it with a static factory — the record's constructor takes three arguments `(Code, Message, ErrorType)`.

**Pick the factory by semantics** — the category drives the HTTP status the endpoint returns (`Api/Responses/ApiResponses.cs`):

| Factory | `BaseErrorType` | HTTP |
|---|---|---|
| `BaseError.Validation` | `Validation` | 400 |
| `BaseError.NotFound` | `NotFound` | 404 |
| `BaseError.Conflict` | `Conflict` | 409 |
| `BaseError.Unauthorized` | `Unauthorized` | 401 |
| `BaseError.Forbidden` | `Forbidden` | 403 |
| `BaseError.Failure` | `Failure` | 500 |

`Unauthorized` is for authentication failures (`AuthenticationErrors` in Application: bad credentials, an invalid refresh token). Don't use `Forbidden` for a row that belongs to another user: return `NotFound`, so its existence is not leaked. Adding a new `BaseErrorType` means touching `ApiResponses` too.

Error codes are `"{Entity}.{Reason}"` — the entity name is **singular**: `"Wallet.NotFound"`, not `"Wallets.NotFound"`.

```csharp
// src/Aurora.Coinly.Domain/{Aggregate}/{Entity}Errors.cs
namespace Aurora.Coinly.Domain.{Aggregate};

public static class {Entity}Errors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "{Entity}.NotFound",
        "The {entity} with the specified identifier was not found");

    public static readonly BaseError IsArchived = BaseError.Validation(
        "{Entity}.IsArchived",
        "The {entity} is archived");

    public static readonly BaseError IsNotArchived = BaseError.Validation(
        "{Entity}.IsNotArchived",
        "The {entity} is not archived");

    public static readonly BaseError CurrenciesNotMatch = BaseError.Validation(
        "{Entity}.CurrenciesNotMatch",
        "The currencies do not match");

    public static readonly BaseError AlreadyExists = BaseError.Conflict(
        "{Entity}.AlreadyExists",
        "A {entity} with this name already exists");
}
```

## Domain events

Each event has **its own file** in the `Events/` folder of its aggregate, with the matching namespace (`Users/Events/UserCreatedDomainEvent.cs`). Moving or renaming one breaks its pending outbox messages. Each is a `sealed class` inheriting `DomainEvent`, which supplies `Id` and `OccurredOnUtc`. The name ends with `Event` — the architecture tests check both.

Events carry **ids and simple values, never entity instances**. The event is serialized into the outbox and read back later, possibly after the entity changed; an entity in the payload is a stale snapshot and drags its whole graph into the JSON.

```csharp
// src/Aurora.Coinly.Domain/{Aggregate}/Events/{Entity}CreatedEvent.cs
namespace Aurora.Coinly.Domain.{Aggregate}.Events;

public sealed class {Entity}CreatedEvent(Guid {entity}Id, Guid userId) : DomainEvent
{
    public Guid {Entity}Id { get; init; } = {entity}Id;
    public Guid UserId { get; init; } = userId;
}
```

```csharp
// src/Aurora.Coinly.Domain/{Aggregate}/Events/{Entity}AmountChangedEvent.cs
namespace Aurora.Coinly.Domain.{Aggregate}.Events;

public sealed class {Entity}AmountChangedEvent(Guid {entity}Id, Guid userId, Money amount, DateOnly changedOn) : DomainEvent
{
    public Guid {Entity}Id { get; init; } = {entity}Id;
    public Guid UserId { get; init; } = userId;
    public Money Amount { get; init; } = amount;
    public DateOnly ChangedOn { get; init; } = changedOn;
}
```

Carry the `UserId` whenever the handler will need it: event handlers run inside the outbox job, where there is no `IUserContext`. Small value objects like `Money` are fine. Collections and any other class are not: `DomainSerializationBinder` only accepts events and value objects of Domain, and an event that carries something else fails the `SaveChanges` that raises it.

## How events get published

The aggregate only *records* the event with `AddDomainEvent(...)`. Persisting and dispatching is Infrastructure's job:

1. `InsertOutboxMessagesInterceptor` extracts the events on `SaveChanges` and writes them to `coinly.outbox_messages` in the same transaction.
2. `ProcessOutboxJob` (Quartz) deserializes them and dispatches to every `IDomainEventHandler<TEvent>`. A failed message is tried again up to `Outbox:MaxAttempts` times, so a handler must be idempotent.

A command handler must never publish a domain event itself — it calls the aggregate method and saves. Renaming an event class breaks pending outbox rows of the old name; see `.claude/rules/domain-events-outbox.md`.
