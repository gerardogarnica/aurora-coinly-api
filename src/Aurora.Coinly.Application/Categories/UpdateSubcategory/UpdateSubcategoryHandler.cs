namespace Aurora.Coinly.Application.Categories.UpdateSubcategory;

internal sealed class UpdateSubcategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UpdateSubcategoryCommand>
{
    public async Task<Result> Handle(
        UpdateSubcategoryCommand command,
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

        BudgetType? previousBudgetType = category
            .Subcategories
            .SingleOrDefault(x => x.Id == command.SubcategoryId)?
            .BudgetType;

        // Update subcategory
        var result = category.UpdateSubcategory(
            command.SubcategoryId,
            command.Name,
            command.BudgetType,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        // Its monthly budget ends in the previous month, so a goal can start in this one
        if (command.BudgetType is BudgetType.Occasional && previousBudgetType is not BudgetType.Occasional)
        {
            await dbContext.Budgets.EndAsync(
                x => x.UserId == userContext.UserId && x.SubcategoryId == command.SubcategoryId,
                dateTimeService.Today.AddMonths(-1),
                dateTimeService.UtcNow,
                cancellationToken);
        }

        // And the other way around
        if (command.BudgetType is not BudgetType.Occasional && previousBudgetType is BudgetType.Occasional)
        {
            await dbContext.AnnualGoals.EndAsync(
                x => x.UserId == userContext.UserId && x.SubcategoryId == command.SubcategoryId,
                dateTimeService.Today.AddMonths(-1),
                dateTimeService.UtcNow,
                cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
