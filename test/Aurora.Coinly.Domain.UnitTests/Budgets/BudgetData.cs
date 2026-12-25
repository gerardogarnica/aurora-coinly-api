using Aurora.Coinly.Domain.UnitTests.Users;

namespace Aurora.Coinly.Domain.UnitTests.Budgets;

internal static class BudgetData
{
    public const int Year = 2026;
    public const BudgetFrequency Frequency = BudgetFrequency.Monthly;
    public static readonly Money AmountLimit = new(10.0m, Currency.Usd);

    public static Budget GetBudget(Category category) => GetBudget(category, AmountLimit);

    public static Budget GetBudget(Category category, Money limit) => Budget.Create(
        UserData.GetUser().Id,
        category,
        Year,
        Frequency,
        limit,
        DateTime.UtcNow,
        new BudgetPeriodService());
}