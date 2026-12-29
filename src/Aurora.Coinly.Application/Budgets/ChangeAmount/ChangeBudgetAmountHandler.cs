namespace Aurora.Coinly.Application.Budgets.ChangeAmount;

internal sealed class ChangeBudgetAmountHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ChangeBudgetAmountCommand>
{
    public async Task<Result> Handle(
        ChangeBudgetAmountCommand command,
        CancellationToken cancellationToken)
    {
        // Get budget
        Budget? budget = await dbContext
            .Budgets
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (budget is null)
        {
            return Result.Fail(BudgetErrors.NotFound);
        }

        // Change amount
        Result result = budget.ChangeAmount(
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
