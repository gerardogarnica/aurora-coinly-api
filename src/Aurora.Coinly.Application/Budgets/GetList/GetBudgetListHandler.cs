namespace Aurora.Coinly.Application.Budgets.GetList;

internal sealed class GetBudgetListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetBudgetListQuery, MonthlyBudgetsResponse>
{
    public async Task<Result<MonthlyBudgetsResponse>> Handle(
        GetBudgetListQuery query,
        CancellationToken cancellationToken)
    {
        var month = DateRange.OfMonth(query.Month);

        // Get the budgets in force that month
        List<Budget> budgets = await dbContext
            .Budgets
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        List<Guid> subcategoriesWithGoal = await dbContext
            .AnnualGoals
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .Select(x => x.SubcategoryId)
            .ToListAsync(cancellationToken);

        // Get what was spent
        List<SubcategorySpending> spending = await dbContext.GetSpendingAsync(
            userContext.UserId,
            month,
            cancellationToken);

        var monthlySpending = MonthlySpending.Allocate(budgets, subcategoriesWithGoal, spending);

        return new MonthlyBudgetsResponse(
            month.Start,
            GetCategories(budgets, monthlySpending, month.Start),
            await GetUnbudgetedAsync(monthlySpending.Unbudgeted, cancellationToken));
    }

    private static List<CategoryBudgetsResponse> GetCategories(
        List<Budget> budgets,
        MonthlySpending monthlySpending,
        DateOnly month) =>
        [.. budgets
            .GroupBy(x => x.Subcategory.CategoryId)
            .Select(group =>
            {
                Category category = group.First().Subcategory.Category;
                List<BudgetSummaryResponse> summaries =
                    [.. group
                        .Select(x => MapBudget(x, month, monthlySpending.GetSpent(x)))
                        .OrderBy(x => x.SubcategoryName)];

                return new CategoryBudgetsResponse(
                    category.Id,
                    category.Name,
                    category.Icon,
                    category.Color,
                    summaries,
                    GetTotals(summaries));
            })
            .OrderBy(x => x.Name)];

    private static BudgetSummaryResponse MapBudget(Budget budget, DateOnly month, decimal spent)
    {
        decimal amount = budget.GetAmount(month)!.Amount;

        return new BudgetSummaryResponse(
            budget.Id,
            budget.SubcategoryId,
            budget.Subcategory.Name,
            budget.Type,
            budget.Currency.Code,
            amount,
            spent,
            amount - spent,
            budget.StartMonth,
            budget.LastMonth);
    }

    private static List<BudgetTotalResponse> GetTotals(List<BudgetSummaryResponse> budgets) =>
        [.. budgets
            .GroupBy(x => x.Currency)
            .Select(x => new BudgetTotalResponse(
                x.Key,
                x.Sum(b => b.Amount),
                x.Sum(b => b.Spent),
                x.Sum(b => b.Remaining)))
            .OrderBy(x => x.Currency)];

    private async Task<List<UnbudgetedSpendingResponse>> GetUnbudgetedAsync(
        IReadOnlyCollection<SubcategorySpending> unbudgeted,
        CancellationToken cancellationToken)
    {
        if (unbudgeted.Count == 0)
        {
            return [];
        }

        List<Guid> subcategoryIds = [.. unbudgeted.Select(x => x.SubcategoryId).Distinct()];

        Dictionary<Guid, Subcategory> subcategories = await dbContext
            .Subcategories
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x => x.Category.UserId == userContext.UserId && subcategoryIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        return
            [.. unbudgeted
                .Select(x => (Spending: x, Subcategory: subcategories[x.SubcategoryId]))
                .Select(x => new UnbudgetedSpendingResponse(
                    x.Subcategory.CategoryId,
                    x.Subcategory.Category.Name,
                    x.Subcategory.Id,
                    x.Subcategory.Name,
                    x.Spending.Currency.Code,
                    x.Spending.Amount))
                .OrderBy(x => x.CategoryName)
                .ThenBy(x => x.SubcategoryName)
                .ThenBy(x => x.Currency)];
    }
}
