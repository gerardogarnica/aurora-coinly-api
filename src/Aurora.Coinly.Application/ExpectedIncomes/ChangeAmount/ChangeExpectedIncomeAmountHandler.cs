namespace Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

internal sealed class ChangeExpectedIncomeAmountHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ChangeExpectedIncomeAmountCommand>
{
    public async Task<Result> Handle(
        ChangeExpectedIncomeAmountCommand command,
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

        // Change amount
        Result result = income.ChangeAmount(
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
