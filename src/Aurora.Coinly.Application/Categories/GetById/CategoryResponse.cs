namespace Aurora.Coinly.Application.Categories.GetById;

public sealed record CategoryResponse(
    Guid CategoryId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    string Icon,
    string Color,
    string? Notes,
    bool IsArchived,
    IReadOnlyCollection<SubcategoryResponse> Subcategories);

// Named apart from GetList's SubcategorySummaryResponse: Swagger uses the type name as the schema id.
public sealed record SubcategoryResponse(
    Guid SubcategoryId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    BudgetType? BudgetType,
    bool IsArchived);
