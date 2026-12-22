namespace Aurora.Coinly.Application.Categories;

public sealed record CategoryModel(
    Guid CategoryId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    string Icon,
    string Color,
    string? Notes,
    bool IsArchived,
    IReadOnlyCollection<SubcategoryModel> Subcategories);

public sealed record SubcategoryModel(
    Guid SubcategoryId,
    string Name,
    bool IsArchived);

internal static class CategoryModelExtensions
{
    internal static CategoryModel ToModel(this Category category, bool includeArchived = true) => new(
        category.Id,
        category.Name,
        category.Type,
        category.Icon,
        category.Color,
        category.Notes,
        category.IsArchived,
        [.. category.Subcategories
            .Where(x => includeArchived || !x.IsArchived)
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .Select(x => new SubcategoryModel(x.Id, x.Name, x.IsArchived || category.IsArchived))]);
}
