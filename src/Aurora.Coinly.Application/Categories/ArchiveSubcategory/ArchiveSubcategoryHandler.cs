namespace Aurora.Coinly.Application.Categories.ArchiveSubcategory;

internal sealed class ArchiveSubcategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ArchiveSubcategoryCommand>
{
    public async Task<Result> Handle(
        ArchiveSubcategoryCommand command,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .Include(x => x.Subcategories)
            .SingleOrDefaultAsync(x => x.Id == command.CategoryId && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Archive subcategory
        var result = category.ArchiveSubcategory(command.SubcategoryId, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        // It no longer admits budgets or goals: this month is the last one
        await dbContext.Budgets.EndAsync(
            x => x.UserId == userContext.UserId && x.SubcategoryId == command.SubcategoryId,
            dateTimeService.Today,
            dateTimeService.UtcNow,
            cancellationToken);

        await dbContext.AnnualGoals.EndAsync(
            x => x.UserId == userContext.UserId && x.SubcategoryId == command.SubcategoryId,
            dateTimeService.Today,
            dateTimeService.UtcNow,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
