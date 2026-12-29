namespace Aurora.Coinly.Application.Budgets.SetLastMonth;

internal sealed class SetBudgetLastMonthHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<SetBudgetLastMonthCommand>
{
    public async Task<Result> Handle(
        SetBudgetLastMonthCommand command,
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

        // Making it longer can't reach the months of another budget of the subcategory
        List<Budget> otherBudgets = await dbContext
            .Budgets
            .AsNoTracking()
            .Where(x => x.SubcategoryId == budget.SubcategoryId && x.UserId == userContext.UserId && x.Id != budget.Id)
            .ToListAsync(cancellationToken);

        if (otherBudgets.Exists(x => x.Overlaps(budget.StartMonth, command.LastMonth)))
        {
            return Result.Fail(BudgetErrors.AlreadyExists);
        }

        // Set last month
        Result result = budget.SetLastMonth(command.LastMonth, dateTimeService.Today, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
