namespace Aurora.Coinly.Application.Budgets;

// Splits what was spent in a month so that everything counts in exactly one place. The budget list and
// the monthly plan share it, so they can't show different amounts
internal sealed class MonthlySpending
{
    private readonly Dictionary<Guid, decimal> _amountsByBudget = [];
    private readonly List<SubcategorySpending> _unbudgeted = [];
    private readonly List<SubcategorySpending> _occasional = [];

    private MonthlySpending() { }

    internal IReadOnlyCollection<SubcategorySpending> Unbudgeted => _unbudgeted.AsReadOnly();

    internal IReadOnlyCollection<SubcategorySpending> Occasional => _occasional.AsReadOnly();

    internal decimal GetSpent(Budget budget) => _amountsByBudget.GetValueOrDefault(budget.Id);

    // The budgets and goals are the ones in force that month. They go before the current type of the subcategory,
    // so changing it doesn't move what was spent in past months
    internal static MonthlySpending Allocate(
        IReadOnlyCollection<Budget> budgets,
        IReadOnlyCollection<Guid> subcategoriesWithGoal,
        IEnumerable<SubcategorySpending> spending)
    {
        ILookup<Guid, Budget> budgetsBySubcategory = budgets.ToLookup(x => x.SubcategoryId);
        var result = new MonthlySpending();

        foreach (SubcategorySpending spent in spending)
        {
            // Normally one, but two simultaneous creations can leave a duplicate that has to be seen to be deleted
            IEnumerable<Budget> candidates = budgetsBySubcategory[spent.SubcategoryId];
            Budget? budget = candidates.FirstOrDefault(x => x.Currency == spent.Currency);

            if (budget is not null)
            {
                result._amountsByBudget[budget.Id] = result.GetSpent(budget) + spent.Amount;
            }
            else if (!candidates.Any() &&
                (subcategoriesWithGoal.Contains(spent.SubcategoryId) || spent.BudgetType is BudgetType.Occasional))
            {
                result._occasional.Add(spent);
            }
            else
            {
                result._unbudgeted.Add(spent);
            }
        }

        return result;
    }
}
