namespace Aurora.Coinly.Application.Categories.UpdateSubcategory;

internal sealed class UpdateSubcategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UpdateSubcategoryCommand>
{
    public async Task<Result> Handle(
        UpdateSubcategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .Include(x => x.Subcategories)
            .SingleOrDefaultAsync(x => x.Id == request.CategoryId && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Rename subcategory
        var result = category.RenameSubcategory(request.SubcategoryId, request.Name, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
