namespace Aurora.Coinly.Application.Budgets.GetById;

internal sealed class GetBudgetByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetBudgetByIdQuery, BudgetResponse>
{
    public async Task<Result<BudgetResponse>> Handle(
        GetBudgetByIdQuery query,
        CancellationToken cancellationToken)
    {
        var month = DateRange.OfMonth(query.Month);

        // Get budget
        Budget? budget = await dbContext
            .Budgets
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        // In a month without the budget there is nothing to show
        Money? amount = budget?.GetAmount(month.Start);

        if (budget is null || amount is null)
        {
            return Result.Fail<BudgetResponse>(BudgetErrors.NotFound);
        }

        // Get the purchases that add up to what was spent
        List<BudgetPurchaseResponse> purchases = await dbContext
            .GetPurchases(userContext.UserId, month)
            .Where(x => x.SubcategoryId == budget.SubcategoryId && x.Amount.Currency == budget.Currency)
            .OrderBy(x => x.TransactionDate)
            .ThenBy(x => x.CreatedOnUtc)
            .Select(x => new BudgetPurchaseResponse(
                x.Id,
                x.TransactionDate,
                x.Description,
                x.Amount.Amount,
                x.Status))
            .ToListAsync(cancellationToken);

        decimal spent = purchases.Sum(x => x.Amount);
        Category category = budget.Subcategory.Category;

        return new BudgetResponse(
            budget.Id,
            month.Start,
            new BudgetCategoryResponse(
                category.Id,
                category.Name,
                budget.SubcategoryId,
                budget.Subcategory.Name,
                category.Icon,
                category.Color),
            budget.Type,
            budget.Currency.Code,
            amount.Amount,
            spent,
            amount.Amount - spent,
            budget.StartMonth,
            budget.LastMonth,
            [.. budget.Amounts
                .OrderBy(x => x.FromMonth)
                .Select(x => new BudgetAmountResponse(x.FromMonth, x.Amount.Amount))],
            purchases);
    }
}
