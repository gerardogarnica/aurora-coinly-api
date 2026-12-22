namespace Aurora.Coinly.Application.Categories.GetList;

internal sealed class GetCategoryListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetCategoryListQuery, IReadOnlyCollection<CategoryModel>>
{
    public async Task<Result<IReadOnlyCollection<CategoryModel>>> Handle(
        GetCategoryListQuery request,
        CancellationToken cancellationToken)
    {
        // Get categories
        var query = dbContext
            .Categories
            .Include(x => x.Subcategories)
            .Where(x => x.UserId == userContext.UserId)
            .AsNoTracking()
            .AsQueryable();

        if (!request.ShowArchived)
        {
            query = query.Where(x => !x.IsArchived);
        }

        List<Category> categories = await query.OrderBy(x => x.Name).ToListAsync(cancellationToken);

        // Return category models
        return categories.Select(x => x.ToModel()).ToList();
    }
}
