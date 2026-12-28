namespace Aurora.Coinly.Application.Categories.Archive;

internal sealed class ArchiveCategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ArchiveCategoryCommand>
{
    public async Task<Result> Handle(
        ArchiveCategoryCommand command,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Archive category
        var result = category.Archive(dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        // Its subcategories no longer admit budgets or goals: this month is the last one
        await dbContext.Budgets.EndAsync(
            x => x.UserId == userContext.UserId && x.Subcategory.CategoryId == command.Id,
            dateTimeService.Today,
            dateTimeService.UtcNow,
            cancellationToken);

        await dbContext.AnnualGoals.EndAsync(
            x => x.UserId == userContext.UserId && x.Subcategory.CategoryId == command.Id,
            dateTimeService.Today,
            dateTimeService.UtcNow,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
