using Aurora.Coinly.Application.Budgets;

namespace Aurora.Coinly.Application.AnnualGoals.GetById;

internal sealed class GetAnnualGoalByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetAnnualGoalByIdQuery, AnnualGoalResponse>
{
    public async Task<Result<AnnualGoalResponse>> Handle(
        GetAnnualGoalByIdQuery query,
        CancellationToken cancellationToken)
    {
        // Get goal
        AnnualGoal? goal = await dbContext
            .AnnualGoals
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        // In a year without the goal there is nothing to show
        Money? amount = goal?.GetGoal(query.Year);

        if (goal is null || amount is null)
        {
            return Result.Fail<AnnualGoalResponse>(AnnualGoalErrors.NotFound);
        }

        // Get the purchases that add up to what was spent
        List<AnnualGoalPurchaseResponse> purchases = await dbContext
            .GetPurchases(userContext.UserId, goal.GetSpendingRange(query.Year))
            .Where(x => x.SubcategoryId == goal.SubcategoryId && x.Amount.Currency == goal.Currency)
            .OrderBy(x => x.TransactionDate)
            .ThenBy(x => x.CreatedOnUtc)
            .Select(x => new AnnualGoalPurchaseResponse(
                x.Id,
                x.TransactionDate,
                x.Description,
                x.Amount.Amount,
                x.Status))
            .ToListAsync(cancellationToken);

        decimal spent = purchases.Sum(x => x.Amount);
        Category category = goal.Subcategory.Category;

        return new AnnualGoalResponse(
            goal.Id,
            query.Year,
            new AnnualGoalCategoryResponse(
                category.Id,
                category.Name,
                goal.SubcategoryId,
                goal.Subcategory.Name,
                category.Icon,
                category.Color),
            goal.Currency.Code,
            amount.Amount,
            spent,
            amount.Amount - spent,
            goal.StartMonth,
            goal.LastMonth,
            [.. goal.GetContributions(query.Year).Select(x => new AnnualGoalContributionResponse(x.Month, x.Amount))],
            [.. goal.Amounts
                .OrderBy(x => x.FromMonth)
                .Select(x => new AnnualGoalAmountResponse(x.FromMonth, x.Amount.Amount))],
            purchases);
    }
}
