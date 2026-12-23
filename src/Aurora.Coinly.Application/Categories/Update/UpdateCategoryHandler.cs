namespace Aurora.Coinly.Application.Categories.Update;

internal sealed class UpdateCategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UpdateCategoryCommand>
{
    public async Task<Result> Handle(
        UpdateCategoryCommand command,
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

        // Check that no other category of the same type has the name
        List<string> names = await dbContext
            .Categories
            .Where(x => x.UserId == userContext.UserId && x.Type == category.Type && x.Id != category.Id)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);

        // Category stores the name trimmed, so compare it the same way
        string name = command.Name.Trim();
        if (names.Exists(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Fail(CategoryErrors.NameAlreadyExists);
        }

        Result<Icon> icon = Icon.Create(command.Icon);
        if (!icon.IsSuccessful)
        {
            return Result.Fail(icon.Error);
        }

        Result<Color> color = Color.Create(command.Color);
        if (!color.IsSuccessful)
        {
            return Result.Fail(color.Error);
        }

        // Update category
        var result = category.Update(
            command.Name,
            icon.Value,
            color.Value,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
