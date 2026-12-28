---
paths:
  - "src/Aurora.Coinly.Domain/**/*.cs"
  - "src/Aurora.Coinly.Infrastructure/Configurations/**/*.cs"
---

# Domain model conventions

## Enums live in their owning aggregate folder

Place enum types in `src/Aurora.Coinly.Domain/{Aggregate}/` next to the entity that owns them (`WalletType`, `SavingsPurpose`, `WalletHistoryType`, `TransactionStatus`, `BudgetType`, `PaymentMethodType`), never in `Shared/`. `Shared/` is only for what several aggregates use: value objects (`Money`, `Currency`, `Color`, `Icon`, `DateRange`) and `RecurringAmount` with its `AmountVersion`.

Enums are persisted as strings (`HasConversion<string>().HasMaxLength(40)`), so renaming a member is a data migration, and reordering is free. Adding a member needs no migration.

## Value objects

- A value object is a `sealed record` that implements the marker `IValueObject`, with a private constructor (or a positional record, like `Money`) and a static factory. The architecture tests enforce all three, and fail for any public record in Domain (outside `Abstractions`, other than events) that lacks the marker.
- A factory that validates returns `Result<T>` and never throws: `Color.Create`, `DateRange.Create`, `Email.Create` and `Password.Create` fail with errors from `ColorErrors`, `DateRangeErrors`, `EmailErrors` and `PasswordErrors`. Handlers check `IsSuccessful` and return the error, even when a validator already covers the input: the factory is the invariant, and not every command or query has a validator. Domain code that builds a value from input it controls (`DateRange.OfMonth`, `MonthlySummary`) reads `.Value` directly. Validation lives in the factory, not the private constructor, because EF Core materializes owned types through that constructor. `Login` maps a malformed email, an unknown user, an inactive user and a wrong password all to `AuthenticationErrors.InvalidCredentials` (401), and runs `IPasswordHasher.VerifyDummy` when there's no hash to check, so neither the response nor its timing reveals which one failed.
- `IValueObject` is an empty marker, read by the architecture tests and by the outbox's `ValueObjectContractResolver`. Domain references no NuGet package (no Json.NET), so value objects carry no serializer attributes: the resolver lets Json.NET rebuild a value object that travels inside an outbox event (such as `Money` and its `Currency`) through its private constructor. No event raised today carries one. Keep that constructor's parameter names matching the properties (`code` → `Code`), since Json.NET binds them by name. See `domain-events-outbox.md`.
- `Color` is free text up to `Color.MaxLength` (20): no hex check, no case change. The frontend decides what it means. It converts implicitly to `string`, which the in-memory mappings (a handler building its response, the older `ToModel()` extensions) use; `IQueryable` projections keep `x.Color.Value`, because EF Core translates the property access but not a user-defined conversion operator: in a `Where` it throws "could not be translated", and in a tracked `Select` it fails for projecting the owned entity without its owner. The same applies to `Email`.
- `Email` (`Domain/Users/`) is stored trimmed and lowercased, up to `Email.MaxLength` (255), so the unique index on `users.email` is case-insensitive in practice. Look a user up with the value `Email.Create` returns (`x.Email.Value == email.Value`), never with the raw request string. `Value` is get-only (no `init`), so a `with` expression can't produce an unnormalized copy; EF Core and Json.NET set it through the private constructor. Like `Color`, it converts implicitly to `string` for in-memory mappings and claims.
- EF Core maps every persisted value object with `OwnsOne`, except `Currency`, which is stored as its 3-letter code with `HasConversion(c => c.Code, code => Currency.FromCode(code))` inside each `Money` owned type.

## Money

- Every amount is a `Money`, never a bare `decimal` on an entity. `MonthlySummary` (`TotalIncome`, `TotalExpense`) is the existing exception; don't copy it. The precision lives in `Money.Precision` and `Money.Scale` (9, 2): EF maps amounts with `.HasMoneyColumnType()` (`numeric(9, 2)`) and validators use `MustBePositiveAmount()` (> 0) or `MustBeNonNegativeAmount()` (>= 0) from `MoneyRuleExtensions`.
- `Money` operators throw `InvalidOperationException` when currencies differ. Aggregates check first and return a `Result` (`WalletErrors.CurrenciesNotMatch`), so the exception means a bug.
- The dashboard aggregates in a fixed `USD` (`GetDashboardSummaryHandler.CurrencyCode`). Multi-currency is on the roadmap; until then, a feature that sums across wallets must either filter by currency or say in its spec why it doesn't need to.

## Archiving

Nothing is deleted, with two exceptions: a planned transaction, which is discarded because it never happened (`DiscardTransactionHandler`), and a recurring amount that didn't count in any past month (see below). Categories, payment methods and wallets are archived (`IsArchived`, `ArchivedOnUtc`, `Archive`/`Reactivate`): `Archive` and every other mutator fail with `{Entity}Errors.IsArchived` on an archived entity, and `Reactivate` fails with `{Entity}Errors.IsNotArchived` on an active one. Lists hide archived rows unless the query asks for them (`ShowArchived`). A transaction registered by mistake is voided (`TransactionStatus.Voided`), and that can't be undone.

Subcategories are archived too (`ArchiveSubcategory`/`ReactivateSubcategory`). A subcategory is unavailable when it or its category is archived (`Subcategory.IsAvailable`): archiving a category writes nothing to its subcategories, so reactivating it brings back exactly the ones not archived on their own. Transactions keep pointing to archived subcategories, and editing one can keep the subcategory it had; choosing an archived one is refused.

Archiving a payment method removes the default mark, and reactivating doesn't restore it. An archived method can't be edited, set as default or used in a new expense, but the pending expenses that point to it can still be paid.

A wallet can only be archived with a zero balance and while no active method uses it, so `ArchiveWalletHandler`, and any query that calls `Wallet.CanBeArchived()`, must load `Wallet.Methods`. Reactivating a wallet doesn't reactivate its methods.

## Budget types

- `BudgetType` (`Fixed`, `Variable`, `Occasional`) belongs to the subcategory. It is required in an expense category (`CategoryErrors.BudgetTypeRequired`) and refused in an income one (`BudgetTypeNotAllowed`). It is edited with the name, in `Category.UpdateSubcategory`; moving, archiving and reactivating keep it.
- A fixed or variable subcategory has a `Budget`, and an occasional one an `AnnualGoal`. No history of types is kept: in a past month, `Budget.Type` shows the current one, or `Variable` if it is occasional now.

## Recurring amounts

`Budget`, `AnnualGoal`, `SavingsContribution` and `ExpectedIncome` inherit `RecurringAmount`: an amount set once that repeats every month, from `StartMonth` until `LastMonth` if there is one. What they share is written and tested there, once.

- Each change adds an `AmountVersion` with the month it is in force from. `GetAmount(month)` returns the latest one that isn't after that month, so past months never change. Later changes already scheduled are kept.
- Months are stored as their first day, and every method accepts any day of the month.
- A month in the past is refused (`RecurringAmountErrors.MonthInPast`). The current month for what a person enters is yesterday's, in UTC, because the last evening of a month in America is already the next one in UTC.
- Each aggregate says what it can be tied to in `ValidateTarget()`, which runs in `Create` and in every change: load the subcategory with its category, or the wallet, before calling them.
- Two of them can't share a month (`Overlaps`): the handler loads the others of the same subcategory or wallet, or in the same currency for the income, and returns `{Entity}Errors.AlreadyExists` (409).
- Archiving a subcategory, a category or a wallet ends them this month; changing a subcategory to or from occasional, or a wallet to occasional expenses, in the previous one. It is the same save, through `RecurringAmountExtensions.EndAsync`, which removes the ones left with no month.
- `Discard` only allows deleting what starts this month or later. The rest is ended.
- `_amounts` is `private protected`, not `private`: `RecurringAmount` isn't mapped, and EF doesn't find a private field of an unmapped base class.
- `AnnualGoal.GetContribution` divides what is left of the goal between the months left in the year, rounded down to the cent; December takes the difference. `SpentBefore` is stored on creation and only counts in the starting year, so later purchases don't change the contributions.

## Payment method types

- `PaymentMethodType` says when the money leaves, and it can't change after creation. An `Immediate` method requires a `Daily`, non-archived wallet and has no billing cycle; a `Credit` one requires a `BillingCycle` and has no wallet. `PaymentMethod` checks these combinations; the validators only check formats and ranges.
- `Transaction.Create` pays an `Immediate` expense from the method's wallet at once, and leaves a `Credit` one pending. The client doesn't say whether an expense is paid.
- `BillingCycle.GetMaxPaymentDate` calculates the max payment date of a credit expense: both days move to the last day of a shorter month, and a purchase on the cutoff day belongs to the next period.

## Transactions

- An expense takes a payment method and never a wallet; an income takes a wallet and never a method. The client sends the type, and it must match the subcategory's.
- The status decides what is possible. `Create` registers what already happened, `Plan` what is expected, and `Confirm` applies to a planned one the same rules as `Create`:

| Status | Moved money | Possible |
|---|---|---|
| `Planned` | No | `Update` (everything), `Confirm`, `Discard` |
| `Pending` (only credit expenses) | No | `Update` (everything, but only credit methods), `Pay`, `Void` |
| `Paid` | Yes | `Update` (description, notes and subcategory), `Void`, and `UndoPayment` if it is a credit expense |
| `Voided` | It went back | Nothing |

- Every method checks everything before it changes anything, so a refused operation leaves the transaction and the wallet as they were.
- A method, wallet or subcategory archived later doesn't block `Update`: only choosing another archived one does.
- `Void` and `UndoPayment` put the money back with `Wallet.Revert`, which adds an operation instead of deleting the original. It fails if the wallet is archived, or if taking back an income leaves it below zero when it doesn't allow it.
- `MaxPaymentDate` of a planned transaction is its expected date; the real one is calculated when it is confirmed.

## Wallets

- `WalletType` says what the money is for, and it can't change after creation. A `Daily` wallet pays expenses and may allow a negative balance; it has no purpose. A `Savings` one requires a `SavingsPurpose`, never goes below zero and can't pay (`WalletErrors.SavingsCannotPay`), but it receives income and transfers.
- A wallet holds a single `Balance`. Every change goes through a `Wallet` method that also appends a `WalletHistory` operation with a **signed** amount, so the sum of the history is always the balance. Never change the balance without its history entry.
- Setting money aside is a transfer to a savings wallet: `TransferTo` changes both wallets and gives each one an operation that points to the other (`CounterpartWalletId`). There is no `Transfer` entity; a wrong transfer is corrected with the opposite one.
- `AdjustBalance` sets the real balance and records the difference. Neither transfers nor adjustments create transactions or events, so they don't count as income or expense.

## Users, passwords and tokens

- `Password` holds the **hash**, never the plain password: `Password.Create(hash)` only checks the hash length (`MinHashLength`–`MaxHashLength`, 8–500). The handler hashes first with `IPasswordHasher` (PBKDF2-SHA256, 600,000 iterations, in `Infrastructure/Authentication/PasswordHasher.cs`; the iteration count is stored inside each hash, so raising it later doesn't break existing hashes) and verifies through `user.VerifyPassword(hasher, plainPassword)`. Rules on the plain password live in the validators: `MustBeStrongPassword` (`Application/Abstractions/Validations/PasswordRuleExtensions.cs`, 8–128 characters with upper, lower, digit and symbol) for a new password; login and the current password in ChangePassword only check `NotEmpty` and `MaxPasswordLength`, so passwords set under older rules still work while an oversized input never reaches PBKDF2.
- A user owns its sessions: `UserToken` is a child entity (no `BaseEntity`, key `UserTokenId`) created only through `user.IssueToken(...)`. It stores the access token's `jti` and the SHA-256 hex of the refresh token (`ITokenProvider.HashRefreshToken`), never the raw tokens, so a refresh token is looked up by its hash.
- Refresh rotates the token: it revokes the presented one and issues a new one, and a revoked or expired token is rejected with `AuthenticationErrors.InvalidRefreshToken` (401). `ChangePassword` revokes every active token (`RevokeAllActiveTokens`). Revoking only stops the refresh token: an access token already issued stays valid until it expires, because nothing checks its `jti` per request.
- Roles are owned by each user (`OwnsMany`, table `user_roles(user_id, name)`). `Role.Member`, `Role.Administrator` and `Role.All` are references only; a user gets its own instance (`Role.Member.Copy()` in `User.Create`, and `Role.FromName` returns a copy), because EF can't let one owned instance belong to two users. Compare roles by `Name`, never by reference, as `IsAdministrator` does. Every new user is a `Member`; there is no method to assign other roles and no role-based authorization.
- `IsActive` starts `true`; Login, Refresh and ChangePassword refuse an inactive user. Nothing deactivates a user yet.
- There is no registration endpoint: users can't be created through the API.

## Domain events

`sealed class` inheriting `DomainEvent`, suffix `Event`, one file per event in `{Aggregate}/Events/` (namespace `Aurora.Coinly.Domain.{Aggregate}.Events`), as `Transactions` and `Users` do. Carry ids and simple values (`Guid`, `DateOnly`, `bool`, `Money`), never entities. Moving or renaming one breaks its pending outbox messages. See `domain-events-outbox.md`.
