namespace Aurora.Coinly.Application.Categories.Create;

internal sealed class CreateCategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateCategoryCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        // Check that no category of the same type has the name
        List<string> names = await dbContext
            .Categories
            .Where(x => x.UserId == userContext.UserId && x.Type == command.Type)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);

        // Category stores the name trimmed, so compare it the same way
        string name = command.Name.Trim();
        if (names.Exists(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Fail<Guid>(CategoryErrors.NameAlreadyExists);
        }

        Result<Icon> icon = Icon.Create(command.Icon);
        if (!icon.IsSuccessful)
        {
            return Result.Fail<Guid>(icon.Error);
        }

        Result<Color> color = Color.Create(command.Color);
        if (!color.IsSuccessful)
        {
            return Result.Fail<Guid>(color.Error);
        }

        // Create category
        Result<Category> result = Category.Create(
            userContext.UserId,
            command.Name,
            command.Type,
            icon.Value,
            color.Value,
            command.Notes,
            [.. command.Subcategories.Select(x => (x.Name, x.BudgetType))],
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        dbContext.Categories.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
