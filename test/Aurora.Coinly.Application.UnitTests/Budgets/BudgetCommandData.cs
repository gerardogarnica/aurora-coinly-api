using Aurora.Coinly.Application.UnitTests.Categories;

namespace Aurora.Coinly.Application.UnitTests.Budgets;

internal static class BudgetCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);

    public static DateOnly Month(int month, int year = 2026) => new(year, month, 1);

    public static Subcategory GetSubcategory(
        Guid userId,
        BudgetType budgetType = BudgetType.Variable,
        string name = "Supermercado",
        string categoryName = "Víveres") =>
        CategoryCommandData.GetExpenseCategory(userId, categoryName, budgetType, name).Subcategories.Single();

    // Created in its own first month, so it can start before today
    public static Budget GetBudget(
        Subcategory subcategory,
        decimal amount = 400m,
        DateOnly? startMonth = null,
        DateOnly? lastMonth = null,
        string currencyCode = "USD")
    {
        DateOnly start = startMonth ?? Month(3);

        return Budget.Create(
            subcategory.Category.UserId,
            subcategory,
            new Money(amount, Currency.FromCode(currencyCode)),
            start,
            lastMonth,
            start,
            UtcNow).Value;
    }
}
