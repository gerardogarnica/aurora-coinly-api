---
paths:
  - "src/Aurora.Coinly.Application/**/*Handler.cs"
  - "src/Aurora.Coinly.Infrastructure/Configurations/**/*.cs"
  - "src/Aurora.Coinly.Infrastructure/Database/**/*.cs"
---

# Concurrency

## `xmin` as concurrency token

- `HasXminConcurrencyToken()` (`Infrastructure/Database/ConcurrencyTokenExtensions.cs`) maps a shadow `uint Version` property to PostgreSQL's `xmin` system column with `IsRowVersion()`. It adds no column, but the snapshot changes, so it still needs a migration: EF generates `AddColumn` for `xmin`, and Npgsql skips it.
- `Wallet`, `Transaction`, `User` and `UserToken` call it. `InfrastructureLayerTests` (architecture tests) checks the four: add there any new one.
- When the row changed between the read and the write, `SaveChangesAsync` throws `DbUpdateConcurrencyException` and saves nothing.
- `xmin` only guards the rows EF updates. A method that changes children an invariant of the root depends on must also write the root, or two concurrent changes to the children never compete. Append-only children with no such invariant don't need it.
- Raw SQL that materializes an entity with the token must select `xmin` explicitly (`SELECT *, xmin FROM ...`): `SELECT *` doesn't return system columns. No handler does this today.

## The pipeline translates the conflict

`ConcurrencyBehavior` (`Application/Abstractions/Behaviors`) is the innermost decorator of every command handler. It turns `DbUpdateConcurrencyException` into `ConcurrencyErrors.ConcurrentUpdate` (409, `Concurrency.ConcurrentUpdate`), so a handler needs no `catch` and an entity gets protected just by calling `HasXminConcurrencyToken()`. An endpoint whose command updates or deletes one of these entities declares the 409.

EF throws the same exception when the row to update or delete no longer exists, with or without a token. So discarding the same budget, annual goal, savings contribution or expected income twice at once is also a 409, and those four discard endpoints declare it. Editing one of them while it is being discarded gives it too, but those endpoints don't declare it.

- **It never retries, and neither should the client on its own.** Two transfers sent by a double click would both succeed. The client reloads the data and the person decides.
- The whole row is guarded, so renaming a wallet while a payment uses it also conflicts. That is accepted.
- Of two identical simultaneous requests, the second gets the 409, or the domain error (`Transaction.IsVoided`, 400) if it read after the first one saved.
- A handler catches the exception itself only when the common answer would be wrong:

| Handler | Returns |
|---|---|
| `RefreshTokenHandler` | `AuthenticationErrors.InvalidRefreshToken` (401) |
| `ChangePasswordHandler` | `AuthenticationErrors.ConcurrentSessionChange` (409) |

Unique index violations (`23505`: `users.email`, `user_tokens.refresh_token_hash`) aren't mapped either and end in a 500. Check for the duplicate before saving and return the specific domain error; that leaves only the race.

## Known gap: the rest of the aggregates

`Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. None of them moves money. Creating two budgets for the same subcategory at once can leave both in the same months, because the overlap is only checked in memory: queries show both, and the spending goes to one of them. The person fixes it by deleting the other. Archiving a wallet while a payment method that uses it is created can leave that method active, because creating it doesn't write the wallet: it can't pay, and reactivating the wallet fixes it.

The token doesn't detect the same creation sent twice in a row (there is no idempotency key), nor an edit made from data read long ago (the client doesn't send a version).

`ICoinlyDbContext` exposes no transactions: a handler's unit of work is its single `SaveChangesAsync`, which is atomic. Don't split one operation over two saves.
