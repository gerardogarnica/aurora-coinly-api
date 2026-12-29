using Aurora.Coinly.Application.Budgets;

namespace Aurora.Coinly.Application.AnnualGoals.GetList;

internal sealed class GetAnnualGoalListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetAnnualGoalListQuery, IReadOnlyCollection<AnnualGoalSummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<AnnualGoalSummaryResponse>>> Handle(
        GetAnnualGoalListQuery query,
        CancellationToken cancellationToken)
    {
        var year = DateRange.OfYear(query.Year);

        // Get the goals in force in some month of the year
        List<AnnualGoal> goals = await dbContext
            .AnnualGoals
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(year)
            .ToListAsync(cancellationToken);

        // Get what was spent
        List<SubcategorySpending> spending = await dbContext.GetSpendingAsync(
            userContext.UserId,
            year,
            cancellationToken);

        List<AnnualGoalSummaryResponse> response =
            [.. goals
                .Select(x => MapGoal(x, query.Year, spending))
                .OrderBy(x => x.CategoryName)
                .ThenBy(x => x.SubcategoryName)
                .ThenBy(x => x.StartMonth)];

        return response;
    }

    private static AnnualGoalSummaryResponse MapGoal(
        AnnualGoal goal,
        int year,
        List<SubcategorySpending> spending)
    {
        decimal amount = goal.GetGoal(year)!.Amount;
        int lastMonth = goal.GetSpendingRange(year).End.Month;

        decimal spent = spending
            .Where(x => x.SubcategoryId == goal.SubcategoryId && x.Currency == goal.Currency && x.Month <= lastMonth)
            .Sum(x => x.Amount);

        return new AnnualGoalSummaryResponse(
            goal.Id,
            goal.Subcategory.CategoryId,
            goal.Subcategory.Category.Name,
            goal.SubcategoryId,
            goal.Subcategory.Name,
            goal.Currency.Code,
            amount,
            spent,
            amount - spent,
            goal.StartMonth,
            goal.LastMonth,
            [.. goal.GetContributions(year).Select(x => new AnnualGoalSummaryContributionResponse(x.Month, x.Amount))]);
    }
}
