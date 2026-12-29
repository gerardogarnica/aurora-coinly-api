using Aurora.Coinly.Domain.UnitTests.Users;

namespace Aurora.Coinly.Domain.UnitTests.Categories;

internal static class CategoryData
{
    public const string Name = "Transporte";
    public static readonly Icon Icon = Icon.Create("car").Value;
    public static readonly Color Color = Color.Create("#000000").Value;
    public const string? Notes = "Notes of the category";
    public const string SubcategoryName = "Combustible";
    public const string SecondSubcategoryName = "Peajes";
    public static readonly DateTime CreatedOnUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);

    public static Category GetCategory(TransactionType type = TransactionType.Expense) =>
        GetCategoryWithSubcategories(type, SubcategoryName, SecondSubcategoryName);

    // Expense subcategories are variable, unless the test needs other budget type
    public static Category GetCategoryWithSubcategories(TransactionType type, params string[] subcategoryNames) =>
        CreateCategory(
            type,
            [.. subcategoryNames.Select(x => (x, type is TransactionType.Expense ? BudgetType.Variable : (BudgetType?)null))]).Value;

    public static Subcategory GetSubcategory(BudgetType budgetType) =>
        CreateCategory(TransactionType.Expense, (SubcategoryName, budgetType)).Value.Subcategories.Single();

    public static Result<Category> CreateCategory(
        TransactionType type,
        params (string Name, BudgetType? BudgetType)[] subcategories) => Category.Create(
            UserData.GetUser().Id,
            Name,
            type,
            Icon,
            Color,
            Notes,
            subcategories,
            CreatedOnUtc);
}
