namespace Aurora.Coinly.Application.AnnualGoals.Discard;

internal sealed class DiscardAnnualGoalHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<DiscardAnnualGoalCommand>
{
    public async Task<Result> Handle(
        DiscardAnnualGoalCommand command,
        CancellationToken cancellationToken)
    {
        // Get goal
        AnnualGoal? goal = await dbContext
            .AnnualGoals
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (goal is null)
        {
            return Result.Fail(AnnualGoalErrors.NotFound);
        }

        // Discard goal
        Result result = goal.Discard(dateTimeService.Today);

        if (!result.IsSuccessful)
        {
            return result;
        }

        // Really deleted: it never counted in a past month
        dbContext.AnnualGoals.Remove(goal);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
