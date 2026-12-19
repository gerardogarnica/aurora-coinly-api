---
paths:
  - "test/Aurora.Coinly.ArchitectureTests/**/*.cs"
  - "Directory.Packages.props"
---

# Architecture test conventions

Stack: xUnit **v3** + NetArchTest.Rules 1.3.2 + Shouldly (**not** FluentAssertions — that stays in the unit test project). One file per layer: `DomainLayerTests`, `ApplicationLayerTests`, `ApiLayerTests`, plus `LayerDependencyTests` for the inter-assembly rules. The project references only `Aurora.Coinly.Api`; `BaseTest` exposes the four assemblies.

What they enforce is listed in `CLAUDE.md` ("Conventions enforced by architecture tests"). When a convention changes, change the test in the same commit.

## NetArchTest pitfalls

- **`.Or()` starts a new predicate sequence.** A later `.And()` applies only to the *last* sequence, so `.ImplementInterface(A).Or().ImplementInterface(B).And().AreNotAbstract()` leaves branch A unfiltered. Write one test per interface instead of chaining with `.Or()`: `ApplicationLayerTests` runs each rule as a `[Theory]` over `Requests` (`ICommand`, `ICommand<>`, `IQuery<>`) and `Handlers` (`ICommandHandler<>`, `ICommandHandler<,>`, `IQueryHandler<,>`). `ICommand<T>` doesn't extend `ICommand`, so both need an entry.
- **Never use `.BeImmutable()` on records.** `init` accessors compile to non-readonly backing fields, so every record is reported as mutable. Detect a record by the synthesized `<Clone>$` method instead.
- **`Type.Name` carries the generic arity** (``Result`1``), so trim at the backtick before any suffix check.
- **A reflection test that selects zero types passes silently.** When adding one, verify the selector actually matches something before trusting the green. In `ApplicationLayerTests`, `SelectImplementations` and `SelectValidators` assert `ShouldNotBeEmpty()` before returning the selection.
- **`TestResult` exists in both `NetArchTest.Rules` and `Xunit` (v3).** The `.csproj` adds a global alias (`<Using Include="NetArchTest.Rules.TestResult" Alias="TestResult" />`) so `TestResult result = ...GetResult()` keeps meaning the NetArchTest type. Don't remove it.
- `Domain_Should_NotHaveDependencyOn_*` only checks the other Coinly assemblies. It cannot express "Domain has no third-party dependencies"; if that rule is ever wanted, use `Assembly.GetReferencedAssemblies()`. Domain has no `PackageReference` today, so only `System.*` assemblies would show up.

## Handler and validator names

`Handler_Should_BeNamedAfterItsRequest` and `Validator_Should_BeNamedAfterItsRequest` read the request type from the generic argument (`ICommandHandler<TCommand>`, `AbstractValidator<T>`) and expect its name without the `Command`/`Query` suffix plus `Handler` or `Validator` (`CreateWalletCommand` → `CreateWalletHandler`, `CreateWalletValidator`). The failure message lists each misnamed type with the name it should have. The behaviors in `Abstractions/Behaviors` implement the handler interfaces too, so the naming test excludes that namespace; they still count for `sealed` and visibility.

## Scope

The selectors see `BaseEntity` subclasses, `IValueObject` implementations, `ICommand*`/`IQuery*` implementations, `AbstractValidator<>` subclasses, `IDomainEventHandler<>` implementations and `IBaseEndpoint` implementations. Child entities (`WalletHistory`, `BudgetPeriod`, `BudgetTransaction`) and models are not checked.

Value objects are selected by the marker they declare, not by inference, and `Records_Should_ImplementValueObject` is the completeness net that catches a record missing it. These tests use plain reflection with Shouldly instead of NetArchTest rules. When a new kind of record legitimately belongs in Domain without being a value object, exclude it in that test with a comment, as `Money` is excluded from the public-constructor test.
