using Aurora.Coinly.Application.Transactions;

namespace Aurora.Coinly.Application.Budgets.Create;

internal sealed class CreateBudgetHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateBudgetCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateBudgetCommand command,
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

        // Create budget
        Result<Budget> result = Budget.Create(
            userContext.UserId,
            subcategoryResult.Value,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            command.StartMonth,
            command.LastMonth,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        // Check that the subcategory has no other budget in those months, whatever its currency
        List<Budget> budgets = await dbContext
            .Budgets
            .AsNoTracking()
            .Where(x => x.SubcategoryId == command.SubcategoryId && x.UserId == userContext.UserId)
            .ToListAsync(cancellationToken);

        if (budgets.Exists(x => x.Overlaps(command.StartMonth, command.LastMonth)))
        {
            return Result.Fail<Guid>(BudgetErrors.AlreadyExists);
        }

        dbContext.Budgets.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
