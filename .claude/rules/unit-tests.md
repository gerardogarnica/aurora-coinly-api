---
paths:
  - "test/Aurora.Coinly.Domain.UnitTests/**/*.cs"
  - "test/Aurora.Coinly.Application.UnitTests/**/*.cs"
---

# Unit test conventions

Two unit test projects, both xUnit **v3** + AwesomeAssertions 9 (the community fork of FluentAssertions under Apache 2.0; FluentAssertions 8 needs a paid license for commercial use):

- **`Aurora.Coinly.Domain.UnitTests`** asserts entity behavior, value objects and domain events. Pattern: `{Entity}Data.cs` builders + `{Entity}Tests.cs` facts, one folder per aggregate. Test classes inherit `BaseTest` for `AssertDomainEventWasPublished<T>`. No mocking library.
- **`Aurora.Coinly.Application.UnitTests`** asserts handlers, validators and Application helpers against a substituted `ICoinlyDbContext`. Adds NSubstitute. The folders mirror Application (`Abstractions/Authentication/CurrentUserExtensionsTests.cs` tests `Abstractions/Authentication/CurrentUserExtensions.cs`). Handlers and validators are `internal`; Application exposes them through `InternalsVisibleTo`.

The `unit-testing` skill covers only the Domain project so far.

## Running

`dotnet test` runs in Microsoft.Testing.Platform mode (`global.json`). Filter by class with `--filter-class "Aurora.Coinly.Domain.UnitTests.Wallets.WalletTests"` or by method with `--filter-method "*.Create_Should_SetProperties"`. A filter that matches no test exits with code 8. Build the solution first and pass `--no-build`, or `dotnet test` rebuilds the project and its dependencies.

## Dates

Domain methods take timestamps as parameters, so tests never need a clock. Existing builders pass `DateTime.UtcNow`/`DateTime.Now`; new fixtures and any test that asserts a date, a month or its boundaries (budgets, goals, summaries) use fixed constants on the data class. A test that depends on today's date passes or fails depending on when it runs.

In Application tests, substitute `IDateTimeService` and return a fixed `UtcNow`/`Today`; data classes expose fixed constants (`UserCommandData.UtcNow`).

## Application tests

- **Arrange the context with `Seed`:** `_dbContext.Seed(c => c.Users, user)` (`Abstractions/DbContextSeedExtensions.cs`) backs one `DbSet<T>` with an in-memory list through `MockDbSetHelper`, which supports EF's async operators (`SingleOrDefaultAsync`, `ToListAsync`, `AnyAsync`...). `AsNoTracking()` is a no-op on it.
- **Queries run as LINQ to Objects, not SQL.** String comparisons are case-sensitive, `Include` loads nothing that isn't already on the object, and `FromSql`, `ExecuteUpdateAsync`/`ExecuteDeleteAsync` and raw SQL are not supported. A handler whose correctness depends on SQL translation needs an integration test, not a unit test.
- **Writes are not tracked.** `Add`, `Update`, `Remove` and `SaveChangesAsync` are NSubstitute calls: assert them with `Received()`, or assert on the entity the handler changed. Nothing seeded changes because the handler saved.
- **Known limit of `MockDbSetHelper`:** it returns the same async enumerator on every call and doesn't set up synchronous enumeration. A handler that enumerates the same set twice, or calls `.ToList()`/`foreach` on it, gets an empty result the second time (or every time, for sync). Fix the helper before writing a test that needs it.
- Handlers that run parallel queries take `ICoinlyDbContextFactory`; substitute `CreateDbContextAsync` to return a seeded context per call.
- The current user comes from a substituted `IUserContext` (`_userContext.UserId.Returns(user.Id)`). Data classes per feature (`Users/UserCommandData.cs`) build entities through their `Create` factories with fixed values.

## Assertions

- `result.IsSuccessful` (not `IsSuccess`) and `result.Error.Should().Be({Entity}Errors.X)` — compare the `BaseError` instance, never its code string.
- `AssertDomainEventWasPublished<T>(entity)` returns the event; assert its payload. It expects exactly one event of that type: when a method raises several (`RevokeAllActiveTokens`), assert on `entity.DomainEvents.OfType<T>()` instead.
- A domain method that takes a port (`user.VerifyPassword(IPasswordHasher, ...)`) gets a hand-written fake inside the test class (`UserTests.FakePasswordHasher`) in Domain tests; Application tests use NSubstitute.
- Money: `Should().Be(new Money(...))` (record equality).

## Naming

- Domain: `{Method}_Should_{ExpectedBehavior}[_When{Condition}]`: `Create_Should_SetProperties`, `Archive_Should_Fail_WhenIsAlreadyArchived`.
- Application: one test class per handler or helper (`{Type}Tests`, `public sealed`), methods `Should_{ExpectedBehavior}_When_{Condition}`: `Should_ReturnUserNotFoundError_When_UserDoesNotExist`.

Arrange-Act-Assert with the three comments in both projects.
