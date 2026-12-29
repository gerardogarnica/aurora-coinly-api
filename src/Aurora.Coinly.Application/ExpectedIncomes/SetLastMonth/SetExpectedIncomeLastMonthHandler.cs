namespace Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

internal sealed class SetExpectedIncomeLastMonthHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<SetExpectedIncomeLastMonthCommand>
{
    public async Task<Result> Handle(
        SetExpectedIncomeLastMonthCommand command,
        CancellationToken cancellationToken)
    {
        // Get income
        ExpectedIncome? income = await dbContext
            .ExpectedIncomes
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (income is null)
        {
            return Result.Fail(ExpectedIncomeErrors.NotFound);
        }

        // Making it longer can't reach the months of another income in the same currency
        List<ExpectedIncome> otherIncomes = await dbContext
            .ExpectedIncomes
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId && x.Id != income.Id)
            .ToListAsync(cancellationToken);

        if (otherIncomes.Exists(x => x.Currency == income.Currency && x.Overlaps(income.StartMonth, command.LastMonth)))
        {
            return Result.Fail(ExpectedIncomeErrors.AlreadyExists);
        }

        // Set last month
        Result result = income.SetLastMonth(command.LastMonth, dateTimeService.Today, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
