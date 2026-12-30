---
paths:
  - "src/Aurora.Coinly.Infrastructure/Outbox/**/*.cs"
  - "src/Aurora.Coinly.Infrastructure/Serialization/**/*.cs"
  - "src/Aurora.Coinly.Infrastructure/Interceptors/InsertOutboxMessagesInterceptor.cs"
  - "src/Aurora.Coinly.Infrastructure/DomainEvents/**/*.cs"
  - "src/Aurora.Coinly.Application/Abstractions/Messaging/IDomainEventHandler.cs"
  - "src/Aurora.Coinly.Application/**/*EventHandler.cs"
  - "src/Aurora.Coinly.Domain/**/Events/*.cs"
---

# Domain events and the outbox

## Flow

1. Entities raise events (`BaseEntity.AddDomainEvent`).
2. `InsertOutboxMessagesInterceptor` writes them to `coinly.outbox_messages` in the same `SaveChanges` as the change, so an event exists only if its change was committed. `Type` is the event's class name; `Content` is the Json.NET payload.
3. `ProcessOutboxJob` (Quartz, `[DisallowConcurrentExecution]`, every `Outbox:IntervalInSeconds`) reads up to `Outbox:BatchSize` pending messages `FOR UPDATE`, ordered by `occurred_on_utc`, in one transaction. It dispatches each one to every `IDomainEventHandler<T>` (`DomainEventsDispatcher`, a new DI scope per event), records the result of each and commits.

No event has a handler today, and transactions raise none. The outbox stays for the `Users` events and for side effects to come (reminders and notifications are on the roadmap). Such an effect is **eventually consistent**: it lags the change by up to one job interval (60 s in `appsettings.Development.json`).

The dashboard, budgets, goals, contributions and the plan of a month use no events: what was spent or set aside is added up on every query, so it is never late or wrong because of a failed message. Prefer this for a figure that can be calculated with one grouped query over a month or a year. Ending a budget when its subcategory is archived isn't an event either: it goes in the same save, because the next request may already depend on it.

The `Users` events (`UserCreatedDomainEvent`, `UserPasswordChangedDomainEvent`, `UserTokenIssuedDomainEvent`, `UserTokenRevokedDomainEvent`) have no handlers yet: every refresh and password change writes outbox rows that the job marks processed without dispatching anything. Login loads the user with `AsNoTracking()` and adds the token directly, so its `UserTokenIssuedDomainEvent` never reaches the outbox; track the user there before adding a handler for that event.

## Handlers

- An event handler builds a command and calls that command's handler (`ICommandHandler<TCommand>` injected); it holds no logic of its own. If the result fails it throws `AuroraCoinlyException`, so the job records the error.
- A handler writes through its own scope's `DbContext`, outside the job's transaction, and commits on its own. Its writes stay even if a later message in the batch fails.
- There is no `IUserContext` in the job: the `UserId` comes from the event, or from the transaction it points to.
- **Recalculate, don't add or subtract.** A handler that keeps a figure reads the current state and works it out again. Running it twice, late or out of order then gives the same result, and the next event repairs it if one failed.

## Delivery: at least once, up to `MaxAttempts`

- A message that succeeds is marked `is_processed = true` with an empty `error`. One that fails stays pending, with its `attempts` and `error` (truncated to 4000 characters), and the next run tries it again. After `Outbox:MaxAttempts` failures it is also marked `is_processed = true`, keeps its `error`, and isn't tried again.
- There is no backoff: one attempt per run, so with 60 seconds and 5 attempts a message is given up 4 minutes after its first failure. Failed messages don't block the others, but each one takes a place in the batch until then.
- **Handlers must be idempotent**, because the same event can arrive more than once: on a retry, or when a run is cancelled and its whole batch rolls back after a handler committed. Check before inserting, key on the event `Id`, or upsert.
- With several handlers for one event, a failure in one stops the rest (`DispatchAsync` awaits them in sequence). The retry runs **all** of them again, including the ones that had finished.
- Find the messages given up with `SELECT * FROM coinly.outbox_messages WHERE is_processed AND error <> '' ORDER BY occurred_on_utc DESC`. To recover them, fix the cause and set `is_processed = false, attempts = 0` on those rows.
- The interceptor clears an entity's events only after the save succeeds. If `SaveChangesAsync` fails, the events and their messages stay in that context: return the error, and don't save again with it, or the same message is added twice.

## Serialization

- Content is Json.NET with `TypeNameHandling.All` (`Infrastructure/Serialization/SerializerSettings.cs`), and the job deserializes with the same settings, always as `DeserializeObject<IDomainEvent>`. `DomainSerializationBinder` accepts only the concrete Domain types that implement `IDomainEvent` or `IValueObject`; any other `$type` is rejected before it is created. It rejects them on write too, so an event with a collection, or with any other type outside that list, fails the `SaveChanges` that raises it. To allow one, extend the binder on purpose.
- Domain has no Json.NET reference, so value objects carry no serializer attributes. `ValueObjectContractResolver` (`Infrastructure/Outbox/`, set in `SerializerSettings`) builds any Domain `IValueObject` without a public constructor through its private one (such as the `Currency` inside a `Money`), skipping the record's copy constructor. Without it, Json.NET fails to deserialize an event that carries one. No event raised today does. No test covers the round trip: it was checked by hand when the resolver was added, so re-check it (serialize and deserialize each event with `SerializerSettings.Instance`) when changing a value object's constructor or the settings.
- Keep events flat: ids, dates, enums, numbers, and small value objects like `Money`. An entity in the payload serializes its whole graph and is a stale snapshot when the handler reads it.
- `Content` is `varchar(4000)`: a payload that grows past it fails the `SaveChanges` of the business change itself.
- **Renaming or moving an event class breaks pending messages** of the old name (the `$type` no longer resolves and the attempt fails). Drain the outbox first, or keep the old type until it is empty.

## Job conventions

- The job passes `context.CancellationToken` to every call, and logs Information only when it processed messages. A failed attempt is a `Warning`, and the last one an `Error`.
- Only the run's own cancellation propagates. A timeout inside a handler counts as a failed attempt; if it propagated, the batch and its attempt count would roll back on every run and the message would block the queue.
- `OutboxOptions` is validated on start: `IntervalInSeconds`, `BatchSize` and `MaxAttempts` must be greater than 0.
- `IDomainEventsDispatcher` lives in `Application/Abstractions/Messaging` and its implementation in `Infrastructure/DomainEvents`.
