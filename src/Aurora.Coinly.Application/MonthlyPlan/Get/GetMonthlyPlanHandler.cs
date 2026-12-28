using Aurora.Coinly.Application.Budgets;
using Aurora.Coinly.Application.SavingsContributions;

namespace Aurora.Coinly.Application.MonthlyPlan.Get;

internal sealed class GetMonthlyPlanHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetMonthlyPlanQuery, MonthlyPlanResponse>
{
    public async Task<Result<MonthlyPlanResponse>> Handle(
        GetMonthlyPlanQuery query,
        CancellationToken cancellationToken)
    {
        var month = DateRange.OfMonth(query.Month);

        List<PlanEntry> entries =
        [
            .. await GetIncomeAsync(month, cancellationToken),
            .. await GetExpensesAsync(month, cancellationToken),
            .. await GetSavingsAsync(month, cancellationToken)
        ];

        return new MonthlyPlanResponse(
            month.Start,
            [.. entries
                .GroupBy(x => x.Currency.Code)
                .OrderBy(x => x.Key)
                .Select(x => MapCurrency(x.Key, x.ToLookup(entry => entry.Part)))]);
    }

    private async Task<IEnumerable<PlanEntry>> GetIncomeAsync(DateRange month, CancellationToken cancellationToken)
    {
        List<ExpectedIncome> expectedIncomes = await dbContext
            .ExpectedIncomes
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        // Every income recorded in the month, whatever wallet it went to
        List<PlanEntry> received = await dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId &&
                x.Status == TransactionStatus.Paid &&
                x.TransactionDate >= month.Start &&
                x.TransactionDate <= month.End &&
                x.Subcategory.Category.Type == TransactionType.Income)
            .GroupBy(x => x.Amount.Currency)
            .Select(g => new PlanEntry(PlanPart.Income, g.Key, null, g.Sum(x => x.Amount.Amount)))
            .ToListAsync(cancellationToken);

        return expectedIncomes
            .Select(x => new PlanEntry(PlanPart.Income, x.Currency, x.GetAmount(month.Start)!.Amount, 0m))
            .Concat(received);
    }

    private async Task<IEnumerable<PlanEntry>> GetExpensesAsync(DateRange month, CancellationToken cancellationToken)
    {
        List<Budget> budgets = await dbContext
            .Budgets
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        List<AnnualGoal> goals = await dbContext
            .AnnualGoals
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        List<SubcategorySpending> spending = await dbContext.GetSpendingAsync(
            userContext.UserId,
            month,
            cancellationToken);

        var monthlySpending = MonthlySpending.Allocate(budgets, [.. goals.Select(x => x.SubcategoryId)], spending);

        return
        [
            .. budgets.Select(x => new PlanEntry(
                x.Type is BudgetType.Fixed ? PlanPart.FixedExpenses : PlanPart.VariableExpenses,
                x.Currency,
                x.GetAmount(month.Start)!.Amount,
                monthlySpending.GetSpent(x))),
            .. goals.Select(x => new PlanEntry(
                PlanPart.OccasionalContributions,
                x.Currency,
                x.GetContribution(month.Start)!.Amount,
                0m)),
            .. monthlySpending.Unbudgeted.Select(x => new PlanEntry(PlanPart.UnbudgetedSpending, x.Currency, null, x.Amount)),
            .. monthlySpending.Occasional.Select(x => new PlanEntry(PlanPart.OccasionalSpending, x.Currency, null, x.Amount))
        ];
    }

    private async Task<IEnumerable<PlanEntry>> GetSavingsAsync(DateRange month, CancellationToken cancellationToken)
    {
        List<SavingsContribution> contributions = await dbContext
            .SavingsContributions
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        List<SavingsMovement> movements = await dbContext.GetSavingsMovementsAsync(
            userContext.UserId,
            month,
            cancellationToken);

        // A wallet with a contribution that month was for savings, even if it is for occasional expenses now
        var walletsWithContribution = contributions.Select(x => x.WalletId).ToHashSet();

        return contributions
            .Select(x => new PlanEntry(PlanPart.Savings, x.Currency, x.GetAmount(month.Start)!.Amount, 0m))
            .Concat(movements
                .Where(x => x.Contributed > 0)
                .Select(x => new PlanEntry(
                    x.Purpose is SavingsPurpose.OccasionalExpenses && !walletsWithContribution.Contains(x.WalletId)
                        ? PlanPart.OccasionalContributions
                        : PlanPart.Savings,
                    x.Currency,
                    null,
                    x.Contributed)));
    }

    private static CurrencyPlanResponse MapCurrency(string currency, ILookup<PlanPart, PlanEntry> entries)
    {
        decimal? expectedIncome = entries[PlanPart.Income]
            .Select(x => x.Planned)
            .FirstOrDefault(x => x is not null);

        PlannedPartResponse fixedExpenses = MapPart([.. entries[PlanPart.FixedExpenses]]);
        PlannedPartResponse variableExpenses = MapPart([.. entries[PlanPart.VariableExpenses]]);
        PlannedPartResponse occasionalContributions = MapPart([.. entries[PlanPart.OccasionalContributions]]);
        PlannedPartResponse savings = MapPart([.. entries[PlanPart.Savings]]);

        return new CurrencyPlanResponse(
            currency,
            new PlannedIncomeResponse(expectedIncome, entries[PlanPart.Income].Sum(x => x.Actual)),
            fixedExpenses,
            variableExpenses,
            occasionalContributions,
            savings,
            entries[PlanPart.UnbudgetedSpending].Sum(x => x.Actual),
            entries[PlanPart.OccasionalSpending].Sum(x => x.Actual),
            expectedIncome -
                fixedExpenses.Planned -
                variableExpenses.Planned -
                occasionalContributions.Planned -
                savings.Planned);
    }

    private static PlannedPartResponse MapPart(List<PlanEntry> entries) =>
        new(entries.Sum(x => x.Planned ?? 0m), entries.Sum(x => x.Actual));
}
