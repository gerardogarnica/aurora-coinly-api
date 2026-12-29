---
paths:
  - "src/Aurora.Coinly.Application/**/*.cs"
  - "src/Aurora.Coinly.Infrastructure/Database/**/*.cs"
---

# EF Core queries, ownership and tracking

There is no repository pattern; handlers query `ICoinlyDbContext` directly with LINQ, so the shape of the query is the handler's responsibility. `ICoinlyDbContext` (scoped, one context per request) is the data-access boundary.

## Every query is scoped to the current user

Coinly is single-tenant per user: wallets, categories, methods, transactions, budgets, goals, contributions and expected incomes all carry `UserId`.

- Every handler that reads or mutates user data filters by `x.UserId == userContext.UserId` in the same predicate that selects the row: `SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, ...)`.
- No match → `{Entity}Errors.NotFound` (404). A row that exists but belongs to someone else is indistinguishable from one that doesn't exist; never return a "forbidden" error that would confirm it.
- An id that arrives in a command and points at *another* aggregate (`CategoryId`, `PaymentMethodId`, `WalletId` in a transaction) is loaded with the same filter before it's used, so a user can't attach another user's category.
- Domain event handlers run in the outbox job with no `IUserContext`: the user id comes from the event payload or from the entity it points to, and the command they dispatch never reads it from `IUserContext`.

## Several queries in one handler

`ICoinlyDbContext` is a single `DbContext` and is not thread-safe: starting two queries on it at once (`Task.WhenAll`) throws "A second operation was started on this context instance". Await them one after another, as `GetDashboardHandler` and `GetMonthlyPlanHandler` do. The dashboard used to run them in parallel, with one context each; it was removed because a few small queries of one person don't need several connections. `PerformanceBehavior` warns when a request goes over 500 ms.

## Query shape

- **Never `Include` or project more than one collection per query.** Sibling collections become same-level `LEFT JOIN`s and the row count is their *product*, not their sum. Split them into separate queries, or use `AsSplitQuery()` when several collections genuinely must load together.
- **Aggregate in SQL.** Totals and counts are computed inside the query (`GroupBy` + `Sum`, `Count(...)` inside a `Select`), never by loading entities and summing in memory. `Take`/`Skip` belong before `ToListAsync`, not after.
- **Lists that grow without bound are projected, not materialized.** Loading full entities and mapping them to the response in memory is the existing style and is fine for a user's own wallets, categories or methods. Transactions and wallet history grow with every operation: project only the columns the model needs, and filter by a date range.
- **Query handlers use `AsNoTracking()`.** Some older get-by-id handlers load tracked; that's wasted work but harmless. New ones don't.
- **Expression trees cannot contain `switch` expressions (CS8514)** or collection expressions (CS9175). Inside an `IQueryable` projection, use a ternary chain and `Array.Empty<T>()`.

## Spending and savings of a month

What was spent and what was set aside is never stored. Use the shared queries, so that two endpoints can't show different figures:

- `GetPurchases` (`Budgets/SpendingExtensions.cs`): the paid and pending expenses of a date range, by **purchase date**. The dashboard groups them by category, and `GetSpendingAsync` by subcategory.
- `GetSpendingAsync` (`Budgets/SpendingExtensions.cs`): those purchases, added up by subcategory and currency.
- `MonthlySpending.Allocate`: puts each sum in one place only: its budget, occasional spending, or unbudgeted. What was in force that month goes before the current type of the subcategory.
- `GetSavingsMovementsAsync` (`SavingsContributions/SavingsMovementExtensions.cs`): what came into each savings wallet from daily wallets and incomes, and what went back to daily wallets.
- `InForceIn(dateRange)` (`Abstractions/Data/RecurringAmountExtensions.cs`): the recurring amounts in force in a month or a year. Their `Amounts` are owned, so they load without `Include`.

## Raw SQL

Raw SQL is used in Infrastructure (`ProcessOutboxJob`) and is acceptable in handlers when LINQ can't express the query. Always schema-qualify (`coinly.`, via `ApplicationDbContext.DEFAULT_SCHEMA` in Infrastructure) and pass values as parameters (`NpgsqlParameter`, or the interpolated overloads `FromSql`/`ExecuteSql`, which parameterize). Never interpolate a value into a string passed to `FromSqlRaw`/`SqlQueryRaw`/`ExecuteSqlRaw`. Column names in raw SQL are snake_case.

## Tracking

- **Command handlers load the aggregate they mutate without `AsNoTracking()`**, mutate it through its domain methods and call `SaveChangesAsync`.
- **Don't call `dbContext.X.Update(entity)` on an entity loaded from the context.** It is already tracked, so `Update()` is redundant, and it marks every entity in the graph whose key is set as `Modified`. No handler calls it.
- **Guid keys are assigned by the domain, never by EF.** `ApplicationDbContext.OnModelCreating` sets every Guid primary key to `ValueGenerated.Never`, so a new child appended to a tracked aggregate (`user.IssueToken`, `wallet` history entries, the amounts of a budget) is tracked as `Added` and inserted on save, with no explicit `Add`. The flip side: every entity must assign its own key (`Guid.NewGuid()` in the constructor or factory, as `BaseEntity` subclasses, `WalletHistory`, `AmountVersion` and `UserToken` do). A new entity that leaves its key unset is inserted with `Guid.Empty`, and the second one fails with a primary key violation.
- **Optimistic concurrency uses PostgreSQL's `xmin`**, and a handler that saves an entity with that token catches `DbUpdateConcurrencyException`. See `concurrency.md`.
- **Any entity assigned to a navigation property on a tracked aggregate must itself be tracked.** Loading it with `AsNoTracking()` makes EF treat it as `Added` and try to insert it again (duplicate key). Entities read only for their `Id` can stay `AsNoTracking()`.

## Pagination

There is no shared pagination envelope yet: list endpoints return the whole filtered set, and `GetTransactions` is bounded by a date range. When a list needs paging, introduce it deliberately (a `spec`, a shared `PagedModel<T>` and its validator rules) rather than adding `Skip`/`Take` parameters ad hoc to one handler. Order by a unique tie-breaker (the entity `Id`) whenever paging, or pages overlap.
