namespace Aurora.Coinly.Application.SavingsContributions.GetList;

internal sealed class GetSavingsContributionListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetSavingsContributionListQuery, MonthlyContributionsResponse>
{
    public async Task<Result<MonthlyContributionsResponse>> Handle(
        GetSavingsContributionListQuery query,
        CancellationToken cancellationToken)
    {
        var month = DateRange.OfMonth(query.Month);

        // Get the contributions in force that month
        List<SavingsContribution> contributions = await dbContext
            .SavingsContributions
            .AsNoTracking()
            .Include(x => x.Wallet)
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        // Get what came into the savings wallets and what was taken out
        List<SavingsMovement> movements = await dbContext.GetSavingsMovementsAsync(
            userContext.UserId,
            month,
            cancellationToken);

        List<SavingsContributionSummaryResponse> summaries =
            [.. contributions
                .Select(x => MapContribution(x, month.Start, movements.Find(m => m.WalletId == x.WalletId)))
                .OrderBy(x => x.Wallet.Name)];

        return new MonthlyContributionsResponse(month.Start, summaries, GetTotals(summaries));
    }

    private static SavingsContributionSummaryResponse MapContribution(
        SavingsContribution contribution,
        DateOnly month,
        SavingsMovement? movement)
    {
        decimal amount = contribution.GetAmount(month)!.Amount;
        decimal contributed = movement?.Contributed ?? 0m;

        return new SavingsContributionSummaryResponse(
            contribution.Id,
            new SavingsContributionWalletResponse(
                contribution.WalletId,
                contribution.Wallet.Name,
                contribution.Wallet.Purpose,
                contribution.Wallet.Icon.Value,
                contribution.Wallet.Color),
            contribution.Currency.Code,
            amount,
            contributed,
            amount - contributed,
            movement?.Withdrawn ?? 0m,
            contribution.StartMonth,
            contribution.LastMonth,
            [.. contribution.Amounts
                .OrderBy(x => x.FromMonth)
                .Select(x => new SavingsContributionAmountResponse(x.FromMonth, x.Amount.Amount))]);
    }

    private static List<SavingsContributionTotalResponse> GetTotals(
        List<SavingsContributionSummaryResponse> contributions) =>
        [.. contributions
            .GroupBy(x => x.Currency)
            .Select(x => new SavingsContributionTotalResponse(
                x.Key,
                x.Sum(c => c.Amount),
                x.Sum(c => c.Contributed),
                x.Sum(c => c.Remaining),
                x.Sum(c => c.Withdrawn)))
            .OrderBy(x => x.Currency)];
}
