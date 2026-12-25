using System.Collections.ObjectModel;

namespace Aurora.Coinly.Application.Budgets.GetList;

internal sealed class GetBudgetListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetBudgetListQuery, IReadOnlyCollection<BudgetModel>>
{
    public async Task<Result<IReadOnlyCollection<BudgetModel>>> Handle(
        GetBudgetListQuery query,
        CancellationToken cancellationToken)
    {
        // Get budgets
        List<Budget> budgets = await dbContext
            .Budgets
            .Include(x => x.Category)
            .Include(x => x.Periods)
            .AsSplitQuery()
            .Where(x => x.UserId == userContext.UserId && x.Year == query.Year)
            .AsNoTracking()
            .AsQueryable()
            .OrderBy(x => x.Category.Name)
            .ToListAsync(cancellationToken);

        // Return budget models. Their transactions aren't loaded, so there are no descriptions to show
        return budgets.Select(x => x.ToModel(ReadOnlyDictionary<Guid, string>.Empty)).ToList();
    }
}
