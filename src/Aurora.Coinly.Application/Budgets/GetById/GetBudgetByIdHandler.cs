namespace Aurora.Coinly.Application.Budgets.GetById;

internal sealed class GetBudgetByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetBudgetByIdQuery, BudgetModel>
{
    public async Task<Result<BudgetModel>> Handle(
        GetBudgetByIdQuery query,
        CancellationToken cancellationToken)
    {
        // Get budget
        Budget? budget = await dbContext
            .Budgets
            .Include(x => x.Category)
            .Include(x => x.Periods)
            .ThenInclude(x => x.Transactions)
            .AsSplitQuery()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        if (budget is null)
        {
            return Result.Fail<BudgetModel>(BudgetErrors.NotFound);
        }

        // Get the current descriptions: a transaction can be renamed after it was added
        List<Guid> transactionIds = [.. budget.Periods.SelectMany(x => x.Transactions).Select(x => x.TransactionId)];

        Dictionary<Guid, string> descriptions = await dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId && transactionIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Description })
            .ToDictionaryAsync(x => x.Id, x => x.Description, cancellationToken);

        // Return budget model
        return budget.ToModel(descriptions);
    }
}
