namespace Aurora.Coinly.Application.Categories.Reactivate;

internal sealed class ReactivateCategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ReactivateCategoryCommand>
{
    public async Task<Result> Handle(
        ReactivateCategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .SingleOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Reactivate category
        var result = category.Reactivate(dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
