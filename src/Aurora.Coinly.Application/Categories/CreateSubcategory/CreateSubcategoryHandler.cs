namespace Aurora.Coinly.Application.Categories.CreateSubcategory;

internal sealed class CreateSubcategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateSubcategoryCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateSubcategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .Include(x => x.Subcategories)
            .SingleOrDefaultAsync(x => x.Id == request.CategoryId && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail<Guid>(CategoryErrors.NotFound);
        }

        // Add subcategory
        Result<Subcategory> result = category.AddSubcategory(request.Name, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        dbContext.Subcategories.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
