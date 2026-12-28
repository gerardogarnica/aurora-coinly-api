# Aggregate root and child entity

## Aggregate root

```csharp
// src/Aurora.Coinly.Domain/{Aggregate}/{Entity}.cs
namespace Aurora.Coinly.Domain.{Aggregate};

public sealed class {Entity} : BaseEntity
{
    // ═══════════════════════════════════════════════════════════════
    // CONSTANTS (string lengths, reused by the EF configuration and the validators)
    // ═══════════════════════════════════════════════════════════════
    public const int MaxNameLength = 100;
    public const int MaxNotesLength = 1000;

    // ═══════════════════════════════════════════════════════════════
    // PRIVATE COLLECTIONS (encapsulated)
    // ═══════════════════════════════════════════════════════════════
    private readonly List<{ChildEntity}> _{childEntities} = [];

    // ═══════════════════════════════════════════════════════════════
    // PROPERTIES (private setters)
    // ═══════════════════════════════════════════════════════════════
    // NOTE: `Id` is inherited from BaseEntity — do NOT redeclare it here.
    public Guid UserId { get; private set; }
    public string Name { get; private set; }
    public Money TargetAmount { get; private set; }
    public Color Color { get; private set; }
    public string? Notes { get; private set; }
    public bool IsArchived { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public DateTime? ArchivedOnUtc { get; private set; }
    public IReadOnlyCollection<{ChildEntity}> {ChildEntities} => _{childEntities}.AsReadOnly();

    // ═══════════════════════════════════════════════════════════════
    // CONSTRUCTORS
    // ═══════════════════════════════════════════════════════════════
    // Only for EF Core: assigns nothing (CS8618 is off in .editorconfig).
    private {Entity}() : base(Guid.Empty) { } // EF Core

    // Only for Create: receives the id and the initial state, already validated.
    private {Entity}(
        Guid id,
        Guid userId,
        string name,
        Money targetAmount,
        Color color,
        string? notes,
        DateTime createdOnUtc) : base(id)
    {
        UserId = userId;
        Name = name;
        TargetAmount = targetAmount;
        Color = color;
        Notes = notes;
        IsArchived = false;
        CreatedOnUtc = createdOnUtc;
    }

    // ═══════════════════════════════════════════════════════════════
    // FACTORY METHOD (validates, then calls the constructor)
    // ═══════════════════════════════════════════════════════════════
    public static Result<{Entity}> Create(
        Guid userId,
        string name,
        Money targetAmount,
        Color color,
        string? notes,
        DateTime createdOnUtc)
    {
        BaseError? nameError = ValidateName(name);
        if (nameError is not null)
        {
            return Result.Fail<{Entity}>(nameError);
        }

        if (targetAmount.Amount <= 0)
        {
            return Result.Fail<{Entity}>({Entity}Errors.InvalidAmount);
        }

        var {entity} = new {Entity}(
            Guid.NewGuid(),
            userId,
            name.Trim(),
            targetAmount,
            color,
            notes,
            createdOnUtc);

        // AddDomainEvent is a protected INSTANCE method — call it on the new instance,
        // never bare inside this static method (that does not compile).
        {entity}.AddDomainEvent(new {Entity}CreatedEvent({entity}.Id, userId));

        return {entity};   // implicit conversion to Result<{Entity}>
    }

    // ═══════════════════════════════════════════════════════════════
    // DOMAIN METHODS (return Result, never throw)
    // ═══════════════════════════════════════════════════════════════
    public Result<{Entity}> Update(
        string name,
        Color color,
        string? notes,
        DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<{Entity}>({Entity}Errors.IsArchived);
        }

        BaseError? nameError = ValidateName(name);
        if (nameError is not null)
        {
            return Result.Fail<{Entity}>(nameError);
        }

        Name = name.Trim();
        Color = color;
        Notes = notes;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<{Entity}> Archive(DateTime archivedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<{Entity}>({Entity}Errors.IsArchived);
        }

        IsArchived = true;
        ArchivedOnUtc = archivedOnUtc;

        return this;
    }

    public Result<{Entity}> Reactivate(DateTime updatedOnUtc)
    {
        if (!IsArchived)
        {
            return Result.Fail<{Entity}>({Entity}Errors.IsNotArchived);
        }

        IsArchived = false;
        ArchivedOnUtc = null;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    // ═══════════════════════════════════════════════════════════════
    // CHILD ENTITY MANAGEMENT (the root owns its children)
    // ═══════════════════════════════════════════════════════════════
    public Result<{Entity}> Add{ChildEntity}(Money amount, DateOnly date, DateTime createdOnUtc)
    {
        // Invariants that need the aggregate's state are checked HERE, in the root
        if (IsArchived)
        {
            return Result.Fail<{Entity}>({Entity}Errors.IsArchived);
        }

        if (amount.Currency != TargetAmount.Currency)
        {
            return Result.Fail<{Entity}>({Entity}Errors.CurrenciesNotMatch);
        }

        _{childEntities}.Add({ChildEntity}.Create(Id, amount, date, createdOnUtc));
        UpdatedOnUtc = createdOnUtc;

        return this;
    }

    private static BaseError? ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return {Entity}Errors.NameRequired;
        }

        return name.Trim().Length > MaxNameLength ? {Entity}Errors.NameTooLong : null;
    }
}
```

### What the entity validates

- `Create` and every method that changes a validated field check the invariants the entity owns (required text, maximum lengths, positive amounts), trim text before storing it, and return `{Entity}Errors` (`NameRequired`, `NameTooLong`). They do it even when a validator checks the same input: the entity is the invariant, and the validator only reports every field error to the client at once. Rules the entity doesn't own, such as a minimum length, stay in the validator, which measures the trimmed text too: `MustBeValidName(maxLength)` (`Application/Abstractions/Validations/NameRuleExtensions.cs`) checks required, the minimum of 3 and the maximum without leading or trailing spaces.
- A rule that needs other rows (a name unique per user and type) stays in the handler, which compares the value the entity will store (`command.Name.Trim()`), as `CreateCategoryHandler` does.
- `Create` returns `Result<{Entity}>` when it can fail, and the entity only when it can't.

### Existing entities

`User`, `UserToken`, `Category`, `Subcategory`, `PaymentMethod`, `Wallet`, `WalletHistory`, `Transaction` and the aggregates that inherit `RecurringAmount` (`Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`) follow this shape. `MonthlySummary` still builds through the parameterless constructor with an object initializer. Move one to this shape when you change its factory, not in an unrelated change.

## Child entity

A child entity does **not** inherit `BaseEntity` — it raises no domain events of its own and is never loaded independently of its root. Its factory is `internal`, so only the aggregate root can create it.

It declares its own `Id` and **assigns it with `Guid.NewGuid()`** in its constructor or factory, as `WalletHistory`, `AmountVersion` and `UserToken` do. EF never generates keys here (`ValueGenerated.Never` on every Guid key, in `ApplicationDbContext.OnModelCreating`), so a child left with `Guid.Empty` breaks the second insert. In exchange, a child appended to a tracked root is tracked as `Added` and inserted without an explicit `dbContext.X.Add(child)`.

```csharp
// src/Aurora.Coinly.Domain/{Aggregate}/{ChildEntity}.cs
namespace Aurora.Coinly.Domain.{Aggregate};

public sealed class {ChildEntity}
{
    public Guid Id { get; private set; }
    public Guid {Entity}Id { get; private set; }
    public Money Amount { get; private set; }
    public DateOnly Date { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }

    private {ChildEntity}() { } // EF Core

    private {ChildEntity}(
        Guid id,
        Guid {entity}Id,
        Money amount,
        DateOnly date,
        DateTime createdOnUtc)
    {
        Id = id;
        {Entity}Id = {entity}Id;
        Amount = amount;
        Date = date;
        CreatedOnUtc = createdOnUtc;
    }

    // Takes the parent's Guid, not the parent object, unless the child reads the parent's
    // state (Subcategory receives its Category to derive Type and IsAvailable).
    internal static {ChildEntity} Create(
        Guid {entity}Id,
        Money amount,
        DateOnly date,
        DateTime createdOnUtc) => new(
            Guid.NewGuid(),
            {entity}Id,
            amount,
            date,
            createdOnUtc);
}
```

A child whose input can be invalid returns `Result<{ChildEntity}>` from `Create` and validates there, as `Subcategory.Create` does with its name. Checks that need the siblings (a name unique within the parent) stay in the root. `Subcategory` and `UserToken` are the reference children.

## Anti-patterns

```csharp
// ❌ WRONG: Public setters
public string Name { get; set; }

// ✅ CORRECT: Private setters
public string Name { get; private set; }

// ❌ WRONG: Redeclaring the identifier on an aggregate root
public sealed class Wallet : BaseEntity
{
    public Guid WalletId { get; private set; }
}

// ❌ WRONG: Public constructor with all parameters
public Wallet(Guid userId, string name, Money initialBalance, ...)

// ✅ CORRECT: Private constructor + static factory
public static Result<Wallet> Create(Guid userId, string name, Money initialBalance, ...)

// ❌ WRONG: Throwing for an expected business failure
if (IsArchived) throw new InvalidOperationException("Wallet is archived");

// ✅ CORRECT: Return Result
if (IsArchived)
{
    return Result.Fail<Wallet>(WalletErrors.IsArchived);
}

// ❌ WRONG: Building through the EF Core constructor with an object initializer
var wallet = new Wallet { UserId = userId, Name = name };

// ✅ CORRECT: The parameterized private constructor, with the id from the factory
var wallet = new Wallet(Guid.NewGuid(), userId, name.Trim(), ...);

// ❌ WRONG: Calling the instance method bare inside a static factory — does not compile
public static Wallet Create(...)
{
    var wallet = new Wallet(Guid.NewGuid(), ...);
    AddDomainEvent(new WalletCreatedEvent(wallet.Id));
    return wallet;
}

// ✅ CORRECT: Call it on the instance
wallet.AddDomainEvent(new WalletCreatedEvent(wallet.Id));

// ❌ WRONG: Reading the clock inside the entity
UpdatedOnUtc = DateTime.UtcNow;

// ✅ CORRECT: The timestamp is a parameter
public Result<Wallet> Update(..., DateTime updatedOnUtc)

// ❌ WRONG: Exposing internal collections
public List<WalletHistory> Operations { get; set; } = [];

// ✅ CORRECT: Encapsulated collections
private readonly List<WalletHistory> _operations = [];
public IReadOnlyCollection<WalletHistory> Operations => _operations.AsReadOnly();
```
