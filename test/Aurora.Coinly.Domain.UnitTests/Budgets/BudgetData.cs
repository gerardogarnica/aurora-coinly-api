using Aurora.Coinly.Domain.UnitTests.Categories;

namespace Aurora.Coinly.Domain.UnitTests.Budgets;

internal static class BudgetData
{
    public const decimal Amount = 400m;
    public static readonly DateOnly StartMonth = new(2026, 3, 1);
    public static readonly DateOnly Today = new(2026, 3, 15);
    public static readonly DateTime CreatedOnUtc = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 5, 10, 12, 0, 0, DateTimeKind.Utc);

    public static DateOnly Month(int month, int year = 2026) => new(year, month, 1);

    // 400 USD every month from March 2026
    public static Budget GetBudget(DateOnly? startMonth = null, DateOnly? lastMonth = null) =>
        CreateBudget(startMonth: startMonth, lastMonth: lastMonth).Value;

    public static Result<Budget> CreateBudget(
        Subcategory? subcategory = null,
        decimal amount = Amount,
        DateOnly? startMonth = null,
        DateOnly? lastMonth = null,
        DateOnly? today = null)
    {
        Subcategory target = subcategory ?? CategoryData.GetSubcategory(BudgetType.Variable);

        return Budget.Create(
            target.Category.UserId,
            target,
            new Money(amount, Currency.Usd),
            startMonth ?? StartMonth,
            lastMonth,
            today ?? Today,
            CreatedOnUtc);
    }
}
