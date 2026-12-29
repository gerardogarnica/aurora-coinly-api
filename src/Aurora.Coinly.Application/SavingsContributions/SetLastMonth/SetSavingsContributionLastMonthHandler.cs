namespace Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

internal sealed class SetSavingsContributionLastMonthHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<SetSavingsContributionLastMonthCommand>
{
    public async Task<Result> Handle(
        SetSavingsContributionLastMonthCommand command,
        CancellationToken cancellationToken)
    {
        // Get contribution
        SavingsContribution? contribution = await dbContext
            .SavingsContributions
            .Include(x => x.Wallet)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (contribution is null)
        {
            return Result.Fail(SavingsContributionErrors.NotFound);
        }

        // Making it longer can't reach the months of another contribution of the wallet
        List<SavingsContribution> otherContributions = await dbContext
            .SavingsContributions
            .AsNoTracking()
            .Where(x => x.WalletId == contribution.WalletId && x.UserId == userContext.UserId && x.Id != contribution.Id)
            .ToListAsync(cancellationToken);

        if (otherContributions.Exists(x => x.Overlaps(contribution.StartMonth, command.LastMonth)))
        {
            return Result.Fail(SavingsContributionErrors.AlreadyExists);
        }

        // Set last month
        Result result = contribution.SetLastMonth(command.LastMonth, dateTimeService.Today, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
