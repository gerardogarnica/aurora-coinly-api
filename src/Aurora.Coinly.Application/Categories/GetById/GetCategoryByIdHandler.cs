namespace Aurora.Coinly.Application.Categories.GetById;

internal sealed class GetCategoryByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetCategoryByIdQuery, CategoryResponse>
{
    public async Task<Result<CategoryResponse>> Handle(
        GetCategoryByIdQuery query,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .Include(x => x.Subcategories)
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail<CategoryResponse>(CategoryErrors.NotFound);
        }

        // Return the category with every subcategory, archived ones included. A subcategory
        // counts as archived when it or its category is (Subcategory.IsAvailable).
        return new CategoryResponse(
            category.Id,
            category.Name,
            category.Type,
            category.Icon.Value,
            category.Color.Value,
            category.Notes,
            category.IsArchived,
            [.. category.Subcategories
                .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .Select(x => new SubcategoryResponse(
                    x.Id,
                    x.Name,
                    x.BudgetType,
                    x.IsArchived || category.IsArchived))]);
    }
}
