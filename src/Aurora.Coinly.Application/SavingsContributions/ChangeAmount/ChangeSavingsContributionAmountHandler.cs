namespace Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

internal sealed class ChangeSavingsContributionAmountHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ChangeSavingsContributionAmountCommand>
{
    public async Task<Result> Handle(
        ChangeSavingsContributionAmountCommand command,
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

        // Change amount
        Result result = contribution.ChangeAmount(
            command.Amount,
            command.FromMonth,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
