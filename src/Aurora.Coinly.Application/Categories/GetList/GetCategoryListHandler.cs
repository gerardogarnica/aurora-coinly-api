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

        if (request.Type is not null)
        {
            query = query.Where(x => x.Type == request.Type.Value);
        }

        List<Category> categories = await query.OrderBy(x => x.Name).ToListAsync(cancellationToken);

        // Return category models
        return categories.Select(x => x.ToModel(request.ShowArchived)).ToList();
    }
}
