using Aurora.Coinly.Application.Budgets;
using Aurora.Coinly.Application.Transactions;

namespace Aurora.Coinly.Application.AnnualGoals.Create;

internal sealed class CreateAnnualGoalHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateAnnualGoalCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateAnnualGoalCommand command,
        CancellationToken cancellationToken)
    {
        // Get subcategory
        Result<Subcategory> subcategoryResult = await dbContext.GetSubcategoryAsync(
            command.SubcategoryId,
            userContext.UserId,
            cancellationToken);

        if (!subcategoryResult.IsSuccessful)
        {
            return Result.Fail<Guid>(subcategoryResult.Error);
        }

        // Create goal
        var currency = Currency.FromCode(command.CurrencyCode);

        Result<AnnualGoal> result = AnnualGoal.Create(
            userContext.UserId,
            subcategoryResult.Value,
            new Money(command.Amount, currency),
            command.StartMonth,
            await GetSpentBeforeAsync(command, currency, cancellationToken),
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        // Check that the subcategory has no other goal in those months, whatever its currency
        List<AnnualGoal> goals = await dbContext
            .AnnualGoals
            .AsNoTracking()
            .Where(x => x.SubcategoryId == command.SubcategoryId && x.UserId == userContext.UserId)
            .ToListAsync(cancellationToken);

        if (goals.Exists(x => x.Overlaps(command.StartMonth, null)))
        {
            return Result.Fail<Guid>(AnnualGoalErrors.AlreadyExists);
        }

        dbContext.AnnualGoals.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }

    // What was already spent in the starting year no longer has to be set aside
    private async Task<Money> GetSpentBeforeAsync(
        CreateAnnualGoalCommand command,
        Currency currency,
        CancellationToken cancellationToken)
    {
        if (command.StartMonth.Year > dateTimeService.Today.Year)
        {
            return Money.Zero(currency);
        }

        decimal spent = await dbContext
            .GetPurchases(userContext.UserId, DateRange.OfYear(command.StartMonth.Year))
            .Where(x => x.SubcategoryId == command.SubcategoryId && x.Amount.Currency == currency)
            .SumAsync(x => x.Amount.Amount, cancellationToken);

        return new Money(spent, currency);
    }
}
