namespace Aurora.Coinly.Application.Categories.LoadCatalog;

internal sealed class LoadCategoryCatalogHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<LoadCategoryCatalogCommand>
{
    public async Task<Result> Handle(
        LoadCategoryCatalogCommand command,
        CancellationToken cancellationToken)
    {
        // The catalog only loads into an empty list: archived categories count too.
        // Two concurrent requests can both pass this check and load it twice: an accepted risk,
        // see section 10 of docs/features/2026-001-category-redesign/starter-catalog.design.md
        bool hasCategories = await dbContext
            .Categories
            .AnyAsync(x => x.UserId == userContext.UserId, cancellationToken);

        if (hasCategories)
        {
            return Result.Fail(CategoryErrors.CatalogRequiresNoCategories);
        }

        DateTime utcNow = dateTimeService.UtcNow;
        List<Category> categories = [];

        foreach (StarterCategoryCatalog.CatalogCategory entry in StarterCategoryCatalog.Categories)
        {
            Result<Icon> icon = Icon.Create(entry.Icon);
            if (!icon.IsSuccessful)
            {
                return Result.Fail(icon.Error);
            }

            Result<Color> color = Color.Create(entry.Color);
            if (!color.IsSuccessful)
            {
                return Result.Fail(color.Error);
            }

            Result<Category> category = Category.Create(
                userContext.UserId,
                entry.Name,
                entry.Type,
                icon.Value,
                color.Value,
                null,
                [.. entry.Subcategories.Select(x => (x.Name, x.BudgetType))],
                utcNow);

            if (!category.IsSuccessful)
            {
                return Result.Fail(category.Error);
            }

            categories.Add(category.Value);
        }

        dbContext.Categories.AddRange(categories);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
