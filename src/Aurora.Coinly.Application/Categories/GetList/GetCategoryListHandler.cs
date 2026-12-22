namespace Aurora.Coinly.Application.Categories.GetList;

internal sealed class GetCategoryListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetCategoryListQuery, IReadOnlyCollection<CategorySummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<CategorySummaryResponse>>> Handle(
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

        // Return category summaries
        return categories.Select(x => ToResponse(x, request.ShowArchived)).ToList();
    }

    // Archived subcategories appear only when archived rows are requested. A subcategory counts
    // as archived when it or its category is (Subcategory.IsAvailable).
    private static CategorySummaryResponse ToResponse(Category category, bool showArchived) => new(
        category.Id,
        category.Name,
        category.Type,
        category.Icon.Value,
        category.Color.Value,
        category.Notes,
        category.IsArchived,
        [.. category.Subcategories
            .Where(x => showArchived || !x.IsArchived)
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .Select(x => new SubcategorySummaryResponse(x.Id, x.Name, x.IsArchived || category.IsArchived))]);
}
