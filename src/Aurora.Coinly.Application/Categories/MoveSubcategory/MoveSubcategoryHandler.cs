namespace Aurora.Coinly.Application.Categories.MoveSubcategory;

internal sealed class MoveSubcategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<MoveSubcategoryCommand>
{
    public async Task<Result> Handle(
        MoveSubcategoryCommand command,
        CancellationToken cancellationToken)
    {
        // Get source and target categories
        List<Category> categories = await dbContext
            .Categories
            .Include(x => x.Subcategories)
            .Where(x =>
                x.UserId == userContext.UserId &&
                (x.Id == command.CategoryId || x.Id == command.TargetCategoryId))
            .ToListAsync(cancellationToken);

        Category? source = categories.Find(x => x.Id == command.CategoryId);
        Category? target = categories.Find(x => x.Id == command.TargetCategoryId);

        if (source is null || target is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Move subcategory
        var result = source.MoveSubcategory(command.SubcategoryId, target, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
