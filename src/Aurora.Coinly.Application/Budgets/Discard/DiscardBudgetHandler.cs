namespace Aurora.Coinly.Application.Budgets.Discard;

internal sealed class DiscardBudgetHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<DiscardBudgetCommand>
{
    public async Task<Result> Handle(
        DiscardBudgetCommand command,
        CancellationToken cancellationToken)
    {
        // Get budget
        Budget? budget = await dbContext
            .Budgets
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (budget is null)
        {
            return Result.Fail(BudgetErrors.NotFound);
        }

        // Discard budget
        Result result = budget.Discard(dateTimeService.Today);

        if (!result.IsSuccessful)
        {
            return result;
        }

        // Really deleted: it never counted in a past month
        dbContext.Budgets.Remove(budget);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
