# Command slice

A command is a state change. Every command slice lives in its own folder:

```
src/Aurora.Coinly.Application/{Feature}/{UseCase}/
├── {Verb}{Entity}Command.cs
├── {Verb}{Entity}Handler.cs
└── {Verb}{Entity}Validator.cs
```

| Interface | Handler returns | Use for |
|---|---|---|
| `ICommand` | `Result` | Update, Delete, state changes |
| `ICommand<T>` | `Result<T>` | Create — returns the new `Guid` |

## Command returning a value

```csharp
// src/Aurora.Coinly.Application/{Feature}/Create/Create{Entity}Command.cs
namespace Aurora.Coinly.Application.{Feature}.Create;

public sealed record Create{Entity}Command(
    string Name,
    string CurrencyCode,
    decimal Amount,
    string Color,
    string? Notes) : ICommand<Guid>;
```

```csharp
// src/Aurora.Coinly.Application/{Feature}/Create/Create{Entity}Validator.cs
namespace Aurora.Coinly.Application.{Feature}.Create;

internal sealed class Create{Entity}Validator : AbstractValidator<Create{Entity}Command>
{
    public Create{Entity}Validator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength({Entity}.MaxNameLength);

        // NotEmpty + a code in Currency.All
        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        // >= 0 and numeric(9, 2)
        RuleFor(x => x.Amount).MustBeNonNegativeAmount();

        // NotEmpty + MaximumLength(Color.MaxLength)
        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength({Entity}.MaxNotesLength);
    }
}
```

```csharp
// src/Aurora.Coinly.Application/{Feature}/Create/Create{Entity}Handler.cs
namespace Aurora.Coinly.Application.{Feature}.Create;

internal sealed class Create{Entity}Handler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<Create{Entity}Command, Guid>
{
    public async Task<Result<Guid>> Handle(
        Create{Entity}Command command,
        CancellationToken cancellationToken)
    {
        // Value object factories return Result<T>: check before using them
        Result<Color> color = Color.Create(command.Color);
        if (!color.IsSuccessful)
        {
            return Result.Fail<Guid>(color.Error);
        }

        // Create {entity}
        var {entity} = {Entity}.Create(
            userContext.UserId,
            command.Name,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            color.Value,
            command.Notes,
            dateTimeService.UtcNow);

        dbContext.{Entities}.Add({entity});

        await dbContext.SaveChangesAsync(cancellationToken);

        return {entity}.Id;
    }
}
```

When `{Entity}.Create` enforces invariants it returns `Result<{Entity}>` (as `Transaction.Create` does); unwrap it:

```csharp
Result<{Entity}> result = {Entity}.Create(...);

if (!result.IsSuccessful)
{
    return Result.Fail<Guid>(result.Error);
}

dbContext.{Entities}.Add(result.Value);
```

## Command without a return value

```csharp
// src/Aurora.Coinly.Application/{Feature}/Update/Update{Entity}Command.cs
namespace Aurora.Coinly.Application.{Feature}.Update;

public sealed record Update{Entity}Command(
    Guid Id,
    string Name,
    string Color,
    string? Notes) : ICommand;
```

```csharp
// src/Aurora.Coinly.Application/{Feature}/Update/Update{Entity}Handler.cs
namespace Aurora.Coinly.Application.{Feature}.Update;

internal sealed class Update{Entity}Handler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<Update{Entity}Command>
{
    public async Task<Result> Handle(
        Update{Entity}Command command,
        CancellationToken cancellationToken)
    {
        // Get {entity} — always scoped to the current user
        {Entity}? {entity} = await dbContext
            .{Entities}
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if ({entity} is null)
        {
            return Result.Fail({Entity}Errors.NotFound);
        }

        Result<Color> color = Color.Create(command.Color);
        if (!color.IsSuccessful)
        {
            return Result.Fail(color.Error);
        }

        // Update {entity}
        var result = {entity}.Update(
            command.Name,
            color.Value,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        // The entity is tracked: SaveChangesAsync is enough, no dbContext.{Entities}.Update(...)
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

## Tracking rules

- **Don't call `Update()` on an entity you loaded from the context.** It is already tracked; `SaveChangesAsync` detects the changes. `Update()` only adds risk: it marks every entity in the graph `Modified` when its key is set.
- **A new child appended to a tracked aggregate needs no explicit `Add`.** Guid keys are `ValueGenerated.Never` (set in `ApplicationDbContext.OnModelCreating`), so EF tracks a new child found through a navigation as `Added`. The child must assign its own `Id`. See `.claude/rules/ef-core-queries.md`.
- **An entity you attach to a navigation property must be tracked.** If it is going to be assigned to a navigation, load it *without* `AsNoTracking()`.

## Loading a related aggregate

```csharp
Wallet? wallet = await dbContext
    .Wallets
    .SingleOrDefaultAsync(x => x.Id == command.WalletId && x.UserId == userContext.UserId, cancellationToken);

if (wallet is null)
{
    return Result.Fail(WalletErrors.NotFound);
}
```

## Validation rules reference

```csharp
// Strings — the length is a constant on the entity, shared with its EF configuration
RuleFor(x => x.Name)
    .NotEmpty()
    .MaximumLength({Entity}.MaxNameLength);

// Currency codes
RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

// Money amounts — MoneyRuleExtensions matches the numeric(9, 2) column
RuleFor(x => x.Amount).MustBePositiveAmount();      // > 0: transactions, transfers, assignments
RuleFor(x => x.Balance).MustBeNonNegativeAmount();   // >= 0: opening balances

// Months and years: from 5 years ago to 5 years from now (PeriodRuleExtensions)
RuleFor(x => x.StartMonth).MustBeNearbyMonth(dateTimeService);

// Guids
RuleFor(x => x.WalletId)
    .NotEmpty();

// Email
RuleFor(x => x.Email)
    .NotEmpty()
    .MaximumLength(Email.MaxLength)
    .EmailAddress();

// Conditional
RuleFor(x => x.StatementCutoffDay)
    .NotNull()
    .When(x => x.Type is PaymentMethodType.Credit);

// Custom
RuleFor(x => x.EndDate)
    .Must((command, endDate) => endDate >= command.StartDate)
    .WithMessage("'{PropertyName}' must be on or after the start date.");
```

To surface a domain error code from a validator rule, use `.WithBaseError({Entity}Errors.X)` (`Application/Abstractions/Validations/RuleBuilderOptionsExtensions.cs`) instead of repeating its code and message.

Dates relative to today must be evaluated per call, not captured at validator construction:

```csharp
// ❌ WRONG — captures the value when the validator is built
.GreaterThanOrEqualTo(dateTimeService.Today)

// ✅ CORRECT — the lambda overload re-evaluates on every validation
.GreaterThanOrEqualTo(_ => dateTimeService.Today)
```

## Anti-patterns

```csharp
// ❌ WRONG: throwing for a business failure
if (wallet is null)
    throw new AuroraCoinlyException(...);

// ✅ CORRECT: return a Result
if (wallet is null)
{
    return Result.Fail(WalletErrors.NotFound);
}

// ❌ WRONG: loading without the owner filter
Wallet? wallet = await dbContext.Wallets.SingleOrDefaultAsync(x => x.Id == command.Id, cancellationToken);

// ✅ CORRECT
Wallet? wallet = await dbContext.Wallets
    .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

// ❌ WRONG: business rule evaluated in the handler
if (source.Balance.Amount < command.Amount && !source.AllowNegative)
    return Result.Fail(WalletErrors.InsufficientFunds);

// ✅ CORRECT: the aggregate decides
var result = source.TransferTo(destination, amount, command.TransferredOn, dateTimeService.UtcNow);
if (!result.IsSuccessful)
{
    return Result.Fail(result.Error);
}

// ❌ WRONG: DateTime.UtcNow in a handler
wallet.Update(..., DateTime.UtcNow);

// ✅ CORRECT
wallet.Update(..., dateTimeService.UtcNow);
```
