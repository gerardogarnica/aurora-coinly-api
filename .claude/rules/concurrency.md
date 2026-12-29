---
paths:
  - "src/Aurora.Coinly.Application/**/*Handler.cs"
  - "src/Aurora.Coinly.Infrastructure/Configurations/**/*.cs"
  - "src/Aurora.Coinly.Infrastructure/Database/**/*.cs"
---

# Concurrency

## `xmin` as concurrency token

- `HasXminConcurrencyToken()` (`Infrastructure/Database/ConcurrencyTokenExtensions.cs`) maps a shadow `uint Version` property to PostgreSQL's `xmin` system column with `IsRowVersion()`. It adds no column: only the model snapshot changes.
- Only `User` and `UserToken` call it today.
- When the row changed between the read and the write, `SaveChangesAsync` throws `DbUpdateConcurrencyException` and saves nothing.
- `xmin` only guards the rows EF updates. A method that changes children an invariant of the root depends on must also write the root, or two concurrent changes to the children never compete. Append-only children with no such invariant don't need it.
- Raw SQL that materializes an entity with the token must select `xmin` explicitly (`SELECT *, xmin FROM ...`): `SELECT *` doesn't return system columns. No handler does this today.

## The handler translates the conflict

No shared behavior maps persistence exceptions, so an entity that gets the token needs a `catch (DbUpdateConcurrencyException)` in **every** handler that saves it, including the ones the outbox job runs. A missing one surfaces as a 500.

| Handler | Returns |
|---|---|
| `RefreshTokenHandler` | `AuthenticationErrors.InvalidRefreshToken` (401) |
| `ChangePasswordHandler` | `AuthenticationErrors.ConcurrentSessionChange` (409) |
| `UpdateUserHandler` | `UserErrors.ConcurrentUpdate` (409) |

The default answer is a `BaseError.Conflict` from the aggregate's `{Entity}Errors` asking the client to retry. Return something else only when a 409 would be wrong, as in Refresh.

A third aggregate with the token is the moment to replace the `catch` blocks with a command behavior instead of copying them. That changes the pipeline, so it goes through `spec`.

Unique index violations (`23505`: `users.email`, `user_tokens.refresh_token_hash`) aren't mapped either and end in a 500. Check for the duplicate before saving and return the specific domain error; that leaves only the race.

## Known gap: the rest of the aggregates

`Wallet`, `Transaction`, `Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`, `MonthlySummary`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. It matters most in `Wallet`, whose balance is read, changed in memory and written back. Two simultaneous operations on the same wallet (two transfers, two payments) can lose one update, leaving a balance its `WalletHistory` doesn't explain. In `Transaction`, voiding or undoing the same payment twice at once can put the money back twice. Keep it in mind when adding an operation that moves money, and don't describe the balance as safe under concurrency. Creating two budgets for the same subcategory at once can leave both in the same months, because the overlap is only checked in memory: queries show both, and the spending goes to one of them. The person fixes it by deleting the other.

`ICoinlyDbContext` exposes no transactions: a handler's unit of work is its single `SaveChangesAsync`, which is atomic. Don't split one operation over two saves.
