namespace Aurora.Coinly.Application.SavingsContributions.Discard;

internal sealed class DiscardSavingsContributionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<DiscardSavingsContributionCommand>
{
    public async Task<Result> Handle(
        DiscardSavingsContributionCommand command,
        CancellationToken cancellationToken)
    {
        // Get contribution
        SavingsContribution? contribution = await dbContext
            .SavingsContributions
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (contribution is null)
        {
            return Result.Fail(SavingsContributionErrors.NotFound);
        }

        // Discard contribution
        Result result = contribution.Discard(dateTimeService.Today);

        if (!result.IsSuccessful)
        {
            return result;
        }

        // Really deleted: it never counted in a past month
        dbContext.SavingsContributions.Remove(contribution);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
