namespace Aurora.Coinly.Application.ExpectedIncomes.GetList;

internal sealed class GetExpectedIncomeListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetExpectedIncomeListQuery, IReadOnlyCollection<ExpectedIncomeSummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<ExpectedIncomeSummaryResponse>>> Handle(
        GetExpectedIncomeListQuery query,
        CancellationToken cancellationToken)
    {
        var month = DateRange.OfMonth(query.Month);

        // Get the incomes in force that month
        List<ExpectedIncome> incomes = await dbContext
            .ExpectedIncomes
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        List<ExpectedIncomeSummaryResponse> response =
            [.. incomes
                .Select(x => MapIncome(x, month.Start))
                .OrderBy(x => x.Currency)];

        return response;
    }

    private static ExpectedIncomeSummaryResponse MapIncome(ExpectedIncome income, DateOnly month) => new(
        income.Id,
        income.Currency.Code,
        income.GetAmount(month)!.Amount,
        income.StartMonth,
        income.LastMonth,
        [.. income.Amounts
            .OrderBy(x => x.FromMonth)
            .Select(x => new ExpectedIncomeAmountResponse(x.FromMonth, x.Amount.Amount))]);
}
