namespace Aurora.Coinly.Application.ExpectedIncomes.Discard;

internal sealed class DiscardExpectedIncomeHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<DiscardExpectedIncomeCommand>
{
    public async Task<Result> Handle(
        DiscardExpectedIncomeCommand command,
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

        // Discard income
        Result result = income.Discard(dateTimeService.Today);

        if (!result.IsSuccessful)
        {
            return result;
        }

        // Really deleted: it never counted in a past month
        dbContext.ExpectedIncomes.Remove(income);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
