# Query slice

A query is a read with no state change. Every query slice lives in its own folder, **together with the response record it returns**: each use case owns its response, and no model is shared between a feature's queries.

```
src/Aurora.Coinly.Application/{Feature}/
├── GetById/
│   ├── Get{Entity}ByIdQuery.cs
│   ├── Get{Entity}ByIdHandler.cs
│   └── {Entity}Response.cs              ← the detail, with its nested records
└── GetList/
    ├── Get{Entity}ListQuery.cs
    ├── Get{Entity}ListHandler.cs
    └── {Entity}SummaryResponse.cs       ← one item of the list, with its nested records
```

`Users/GetUserById` (`UserProfileResponse`), and `GetById` and `GetList` of Categories, Methods and Wallets (`CategoryResponse`, `CategorySummaryResponse`) follow this shape. Transactions, Budgets, Summary and Dashboard still return a `{Entity}Model` shared one level up, with a `ToModel()` extension: move a feature to per-use-case responses when you change its queries, not in an unrelated change. A record nested in an older model keeps the `Model` suffix of its folder (`BudgetCategoryModel`, `TransactionCategoryModel`).

**Queries are validated like commands.** `ValidationBehavior.QueryHandler<,>` decorates `IQueryHandler<,>` (`Application/DependencyInjection.cs`), so a `{UseCase}Validator` runs before the handler and a failure returns a `ValidationError` (400). Write one only when the query has input rules beyond route constraints and model binding (`GetWalletHistoryValidator`: `DateTo >= DateFrom`). A handler that builds a value object still checks the factory's `Result` (`DateRange.Create`).

| Shape | Returns | Record |
|---|---|---|
| Get by Id | `Result<{Entity}Response>` | `GetById/{Entity}Response.cs` |
| Get all / filtered | `Result<IReadOnlyCollection<{Entity}SummaryResponse>>` | `GetList/{Entity}SummaryResponse.cs` |
| Any other read | `Result<{Something}Response>` named after what it returns | in the use case folder |

## The response

```csharp
// src/Aurora.Coinly.Application/{Feature}/GetById/{Entity}Response.cs
namespace Aurora.Coinly.Application.{Feature}.GetById;

public sealed record {Entity}Response(
    Guid {Entity}Id,
    string Name,
    string CurrencyCode,
    decimal Amount,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    {Entity}Type Type,
    string Color,
    bool IsArchived,
    string? Notes,
    IReadOnlyCollection<{ChildEntity}Response> {ChildEntities});

public sealed record {ChildEntity}Response(
    Guid {ChildEntity}Id,
    decimal Amount);
```

- Responses flatten value objects (`Money` → `CurrencyCode` + `Amount`, `Color` and `Icon` → their string `Value`) so the JSON contract doesn't depend on the domain types.
- **Every response record has a unique name across Application**, nested ones included: Swagger uses the type name as the schema id (there is no `CustomSchemaIds`), so two `SubcategoryResponse` records in different namespaces break the document. The list's nested records take the `Summary` prefix too (`SubcategorySummaryResponse` next to `SubcategoryResponse`).
- The list and the detail may carry the same fields; they are still two records, so each can change without touching the other.

## Get by Id

```csharp
// src/Aurora.Coinly.Application/{Feature}/GetById/Get{Entity}ByIdQuery.cs
namespace Aurora.Coinly.Application.{Feature}.GetById;

public sealed record Get{Entity}ByIdQuery(Guid Id) : IQuery<{Entity}Response>;
```

```csharp
// src/Aurora.Coinly.Application/{Feature}/GetById/Get{Entity}ByIdHandler.cs
namespace Aurora.Coinly.Application.{Feature}.GetById;

internal sealed class Get{Entity}ByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<Get{Entity}ByIdQuery, {Entity}Response>
{
    public async Task<Result<{Entity}Response>> Handle(
        Get{Entity}ByIdQuery query,
        CancellationToken cancellationToken)
    {
        // Get {entity}
        {Entity}? {entity} = await dbContext
            .{Entities}
            .Include(x => x.{ChildEntities})
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        if ({entity} is null)
        {
            return Result.Fail<{Entity}Response>({Entity}Errors.NotFound);
        }

        // Return {entity} response
        return new {Entity}Response(
            {entity}.Id,
            {entity}.Name,
            {entity}.Amount.Currency.Code,
            {entity}.Amount.Amount,
            {entity}.Type,
            {entity}.Color.Value,
            {entity}.IsArchived,
            {entity}.Notes,
            [.. {entity}.{ChildEntities}.Select(x => new {ChildEntity}Response(x.Id, x.Amount.Amount))]);
    }
}
```

The handler maps to its response itself: inline, or in a `private static ToResponse(...)` method of the handler when the list needs it per item. There is no shared `ToModel()` extension.

## Get all, with a filter

```csharp
// src/Aurora.Coinly.Application/{Feature}/GetList/Get{Entity}ListQuery.cs
namespace Aurora.Coinly.Application.{Feature}.GetList;

public sealed record Get{Entity}ListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<{Entity}SummaryResponse>>;
```

```csharp
// src/Aurora.Coinly.Application/{Feature}/GetList/Get{Entity}ListHandler.cs
namespace Aurora.Coinly.Application.{Feature}.GetList;

internal sealed class Get{Entity}ListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<Get{Entity}ListQuery, IReadOnlyCollection<{Entity}SummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<{Entity}SummaryResponse>>> Handle(
        Get{Entity}ListQuery query,
        CancellationToken cancellationToken)
    {
        // Get {entities}
        IQueryable<{Entity}> {entities}Query = dbContext
            .{Entities}
            .Where(x => x.UserId == userContext.UserId)
            .AsNoTracking();

        if (!query.ShowArchived)
        {
            {entities}Query = {entities}Query.Where(x => !x.IsArchived);
        }

        List<{Entity}> {entities} = await {entities}Query
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        // Return {entity} summaries
        return {entities}.Select(ToResponse).ToList();
    }

    private static {Entity}SummaryResponse ToResponse({Entity} {entity}) => new(
        {entity}.Id,
        {entity}.Name,
        {entity}.Amount.Currency.Code,
        {entity}.Amount.Amount,
        {entity}.Type,
        {entity}.Color.Value,
        {entity}.IsArchived,
        {entity}.Notes);
}
```

## Another feature's entity inside a response

When a response includes an entity of another feature (the category of a budget or a transaction), it declares its own nested record with only the fields it shows (`BudgetCategoryModel`, `TransactionCategoryModel`), never the other feature's response. Each query then loads only what its record needs: `GetBudgetByIdHandler` includes the category, not its subcategories.

## Materialize-then-map vs. projection

The existing slices load entities and map them to their response in memory. That is fine for a user's own wallets, categories or methods (tens of rows). For anything that grows without bound (transactions, wallet history, dashboard aggregates) project in the database instead, so only the needed columns travel and counts/sums run in SQL:

```csharp
var expenses = await dbContext
    .Transactions
    .AsNoTracking()
    .Where(x => x.UserId == userContext.UserId && x.Status == TransactionStatus.Paid)
    .GroupBy(x => x.SubcategoryId)
    .Select(g => new { SubcategoryId = g.Key, Amount = g.Sum(x => x.Amount.Amount) })
    .ToListAsync(cancellationToken);
```

See `.claude/rules/ef-core-queries.md` for query shape rules.

## Rules

- Queries are `public sealed record`s implementing `IQuery<TResponse>`; one handler each, `internal sealed`, named `{UseCase}Handler` (`GetWalletByIdQuery` → `GetWalletByIdHandler`).
- **Return a response record of the use case, never domain entities.** The record is `public sealed` and lives in the use case folder.
- **Always filter by `userContext.UserId`.**
- `AsNoTracking()` — nothing in a query is meant to be saved.
- Always thread `CancellationToken`.
- No `Result.Ok(...)` needed: `Result<T>` converts implicitly from `T`.

## Anti-patterns

```csharp
// ❌ WRONG: exposing the domain model
public sealed record Get{Entity}ByIdQuery(Guid Id) : IQuery<{Entity}>;

// ✅ CORRECT: the use case's response
public sealed record Get{Entity}ByIdQuery(Guid Id) : IQuery<{Entity}Response>;

// ❌ WRONG: a new model shared by the feature's queries, or reusing another use case's response
public sealed record Get{Entity}ListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<{Entity}Response>>;

// ✅ CORRECT: the list owns its summary
public sealed record Get{Entity}ListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<{Entity}SummaryResponse>>;

// ❌ WRONG: string interpolation into SQL
string sql = $"SELECT * FROM coinly.wallets WHERE name = '{query.Name}'";

// ✅ CORRECT: LINQ, or parameters with raw SQL
```
