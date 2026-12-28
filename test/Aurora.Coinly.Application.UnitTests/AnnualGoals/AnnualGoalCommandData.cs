using Aurora.Coinly.Application.UnitTests.Budgets;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals;

internal static class AnnualGoalCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);

    public static DateOnly Month(int month, int year = 2026) => new(year, month, 1);

    public static Subcategory GetSubcategory(Guid userId, BudgetType budgetType = BudgetType.Occasional) =>
        BudgetCommandData.GetSubcategory(userId, budgetType, "Viajes", "Ocio");

    // Created in its own first month, so it can start before today
    public static AnnualGoal GetAnnualGoal(
        Subcategory subcategory,
        decimal amount = 1200m,
        DateOnly? startMonth = null,
        decimal spentBefore = 0m,
        string currencyCode = "USD")
    {
        DateOnly start = startMonth ?? Month(1);
        var currency = Currency.FromCode(currencyCode);

        return AnnualGoal.Create(
            subcategory.Category.UserId,
            subcategory,
            new Money(amount, currency),
            start,
            new Money(spentBefore, currency),
            start,
            UtcNow).Value;
    }
}
