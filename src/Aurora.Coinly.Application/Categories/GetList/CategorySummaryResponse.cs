namespace Aurora.Coinly.Application.Categories.GetList;

public sealed record CategorySummaryResponse(
    Guid CategoryId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    string Icon,
    string Color,
    string? Notes,
    bool IsArchived,
    IReadOnlyCollection<SubcategorySummaryResponse> Subcategories);

// Named apart from GetById's SubcategoryResponse: Swagger uses the type name as the schema id.
public sealed record SubcategorySummaryResponse(
    Guid SubcategoryId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    BudgetType? BudgetType,
    bool IsArchived);
