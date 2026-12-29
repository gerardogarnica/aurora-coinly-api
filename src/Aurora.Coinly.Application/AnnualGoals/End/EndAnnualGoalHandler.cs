namespace Aurora.Coinly.Application.AnnualGoals.End;

internal sealed class EndAnnualGoalHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<EndAnnualGoalCommand>
{
    public async Task<Result> Handle(
        EndAnnualGoalCommand command,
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

        // End goal
        Result result = goal.End(dateTimeService.Today, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
