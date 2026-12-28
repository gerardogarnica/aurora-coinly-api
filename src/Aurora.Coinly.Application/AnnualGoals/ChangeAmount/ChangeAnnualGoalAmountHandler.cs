namespace Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

internal sealed class ChangeAnnualGoalAmountHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ChangeAnnualGoalAmountCommand>
{
    public async Task<Result> Handle(
        ChangeAnnualGoalAmountCommand command,
        CancellationToken cancellationToken)
    {
        // Get goal
        AnnualGoal? goal = await dbContext
            .AnnualGoals
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (goal is null)
        {
            return Result.Fail(AnnualGoalErrors.NotFound);
        }

        // Change amount
        Result result = goal.ChangeAmount(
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
