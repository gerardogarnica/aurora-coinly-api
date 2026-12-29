namespace Aurora.Coinly.Application.ExpectedIncomes.Create;

internal sealed class CreateExpectedIncomeHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateExpectedIncomeCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateExpectedIncomeCommand command,
        CancellationToken cancellationToken)
    {
        // Create income
        Result<ExpectedIncome> result = ExpectedIncome.Create(
            userContext.UserId,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            command.StartMonth,
            command.LastMonth,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        ExpectedIncome income = result.Value;

        // Check that there is no other income in that currency in those months
        List<ExpectedIncome> incomes = await dbContext
            .ExpectedIncomes
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .ToListAsync(cancellationToken);

        if (incomes.Exists(x => x.Currency == income.Currency && x.Overlaps(command.StartMonth, command.LastMonth)))
        {
            return Result.Fail<Guid>(ExpectedIncomeErrors.AlreadyExists);
        }

        dbContext.ExpectedIncomes.Add(income);

        await dbContext.SaveChangesAsync(cancellationToken);

        return income.Id;
    }
}
