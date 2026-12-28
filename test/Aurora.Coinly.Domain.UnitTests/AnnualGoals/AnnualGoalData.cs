using Aurora.Coinly.Domain.UnitTests.Categories;

namespace Aurora.Coinly.Domain.UnitTests.AnnualGoals;

internal static class AnnualGoalData
{
    public static readonly DateTime CreatedOnUtc = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 7, 10, 12, 0, 0, DateTimeKind.Utc);

    public static DateOnly Month(int month, int year = 2026) => new(year, month, 1);

    // Created in its own first month, unless the test needs other day
    public static AnnualGoal GetGoal(decimal amount = 1200m, DateOnly? startMonth = null, decimal spentBefore = 0m) =>
        CreateGoal(amount: amount, startMonth: startMonth, spentBefore: spentBefore).Value;

    public static Result<AnnualGoal> CreateGoal(
        Subcategory? subcategory = null,
        decimal amount = 1200m,
        DateOnly? startMonth = null,
        decimal spentBefore = 0m,
        DateOnly? today = null)
    {
        Subcategory target = subcategory ?? CategoryData.GetSubcategory(BudgetType.Occasional);
        DateOnly start = startMonth ?? Month(1);

        return AnnualGoal.Create(
            target.Category.UserId,
            target,
            new Money(amount, Currency.Usd),
            start,
            new Money(spentBefore, Currency.Usd),
            today ?? start,
            CreatedOnUtc);
    }
}
