---
paths:
  - "test/Aurora.Coinly.ArchitectureTests/**/*.cs"
  - "Directory.Packages.props"
---

# Architecture test conventions

Stack: xUnit **v3** + NetArchTest.Rules 1.3.2 + Shouldly (**not** AwesomeAssertions — that stays in the unit test projects). One file per layer: `DomainLayerTests`, `ApplicationLayerTests`, `InfrastructureLayerTests`, `ApiLayerTests`, plus `LayerDependencyTests` for the inter-assembly rules. The project references only `Aurora.Coinly.Api`; `BaseTest` exposes the four assemblies.

What they enforce is listed in `CLAUDE.md` ("Conventions enforced by architecture tests"). When a convention changes, change the test in the same commit.

## NetArchTest pitfalls

- **`.Or()` starts a new predicate sequence.** A later `.And()` applies only to the *last* sequence, so `.ImplementInterface(A).Or().ImplementInterface(B).And().AreNotAbstract()` leaves branch A unfiltered. Write one test per interface instead of chaining with `.Or()`: `ApplicationLayerTests` runs each rule as a `[Theory]` over `Requests` (`ICommand`, `ICommand<>`, `IQuery<>`) and `Handlers` (`ICommandHandler<>`, `ICommandHandler<,>`, `IQueryHandler<,>`). `ICommand<T>` doesn't extend `ICommand`, so both need an entry.
- **Never use `.BeImmutable()` on records.** `init` accessors compile to non-readonly backing fields, so every record is reported as mutable. Detect a record by the synthesized `<Clone>$` method instead.
- **`Type.Name` carries the generic arity** (``Result`1``), so trim at the backtick before any suffix check.
- **A reflection test that selects zero types passes silently.** When adding one, verify the selector actually matches something before trusting the green. In `ApplicationLayerTests`, `SelectImplementations` and `SelectValidators` assert `ShouldNotBeEmpty()` before returning the selection. The two rules for domain event handlers use `SelectConcreteTypes`, which doesn't assert it, because no event has a handler today.
- **`TestResult` exists in both `NetArchTest.Rules` and `Xunit` (v3).** Every file that calls `GetResult()` declares `using TestResult = NetArchTest.Rules.TestResult;`; a new test file needs the same line, or the build fails with CS0104.
- **`ImplementInterface` only sees interfaces a type declares itself.** A type that gets the interface from its base class is not selected: `ImplementInterface(typeof(IDomainEvent))` selects zero events, because they inherit `IDomainEvent` from `DomainEvent`. Domain events are selected with reflection (`typeof(IDomainEvent).IsAssignableFrom(t)`) in `GetDomainEventTypes`, which asserts `ShouldNotBeEmpty()`. `Inherit(typeof(BaseEntity))` does walk the base chain and works.
- `Domain_Should_NotHaveDependencyOn_*` only checks the other Coinly assemblies. It cannot express "Domain has no third-party dependencies"; if that rule is ever wanted, use `Assembly.GetReferencedAssemblies()`. Domain has no `PackageReference` today, so only `System.*` assemblies would show up.

## Handler and validator names

`Handler_Should_BeNamedAfterItsRequest` and `Validator_Should_BeNamedAfterItsRequest` read the request type from the generic argument (`ICommandHandler<TCommand>`, `AbstractValidator<T>`) and expect its name without the `Command`/`Query` suffix plus `Handler` or `Validator` (`CreateWalletCommand` → `CreateWalletHandler`, `CreateWalletValidator`). The failure message lists each misnamed type with the name it should have. The behaviors in `Abstractions/Behaviors` implement the handler interfaces too, so the naming test excludes that namespace; they still count for `sealed` and visibility.

## Scope

`InfrastructureLayerTests` builds the EF model, without a connection, and checks that each entity in `ConcurrencyProtectedEntities` has the `xmin` token. See `concurrency.md`.

The selectors see `BaseEntity` subclasses, `IDomainEvent` implementations, public static `*Errors` classes, `IValueObject` implementations, `ICommand*`/`IQuery*` implementations, `AbstractValidator<>` subclasses, `IDomainEventHandler<>` implementations and `IBaseEndpoint` implementations. `BaseEntity` subclasses include the ones that inherit it through the abstract `RecurringAmount`, which is not selected itself. Child entities (`WalletHistory`, `AmountVersion`) and models are not checked.

Value objects are selected by the marker they declare, not by inference, and `Records_Should_ImplementValueObject` is the completeness net that catches a record missing it. These tests use plain reflection with Shouldly instead of NetArchTest rules. When a new kind of record legitimately belongs in Domain without being a value object, exclude it in that test with a comment.

Value objects need a private constructor and a `public static Create` returning `Result<T>`, with two exceptions listed at the top of `DomainLayerTests`: `Money` (`PositionalValueObjects`) is a positional record built with `new`, so it skips both checks, and `Currency` (`CatalogValueObjects`) is a closed catalog resolved through `FromCode`, so it skips the `Create` check. A new exception goes in one of those arrays with its reason.

Domain events go in the `Events/` folder and namespace of their aggregate, as in `Users`; no test enforces it. Moving an event to another namespace changes the `$type` stored in `outbox_messages`, so pending rows of that event can no longer be deserialized.

`*Errors` classes expose `static readonly BaseError` fields whose code starts with `{Aggregate}.` (`WalletErrors.NotFound` → `Wallet.NotFound`). A parameterized error is a `public static` method returning `BaseError` (`TransactionErrors.InvalidPaymentDate(DateOnly)`); its code isn't checked, because the method would have to be invoked.
