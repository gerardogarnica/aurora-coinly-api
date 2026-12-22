namespace Aurora.Coinly.Application.Categories.MoveSubcategory;

internal sealed class MoveSubcategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<MoveSubcategoryCommand>
{
    public async Task<Result> Handle(
        MoveSubcategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get source and target categories
        List<Category> categories = await dbContext
            .Categories
            .Include(x => x.Subcategories)
            .Where(x =>
                x.UserId == userContext.UserId &&
                (x.Id == request.CategoryId || x.Id == request.TargetCategoryId))
            .ToListAsync(cancellationToken);

        Category? source = categories.Find(x => x.Id == request.CategoryId);
        Category? target = categories.Find(x => x.Id == request.TargetCategoryId);

        if (source is null || target is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Move subcategory
        var result = source.MoveSubcategory(request.SubcategoryId, target, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
