namespace Aurora.Coinly.Application.Categories.Create;

internal sealed class CreateCategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateCategoryCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateCategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Check that no category of the same type has the name
        List<string> names = await dbContext
            .Categories
            .Where(x => x.UserId == userContext.UserId && x.Type == request.Type)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);

        // Category stores the name trimmed, so compare it the same way
        string name = request.Name.Trim();
        if (names.Exists(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Fail<Guid>(CategoryErrors.NameAlreadyExists);
        }

        Result<Icon> icon = Icon.Create(request.Icon);
        if (!icon.IsSuccessful)
        {
            return Result.Fail<Guid>(icon.Error);
        }

        Result<Color> color = Color.Create(request.Color);
        if (!color.IsSuccessful)
        {
            return Result.Fail<Guid>(color.Error);
        }

        // Create category
        Result<Category> result = Category.Create(
            userContext.UserId,
            request.Name,
            request.Type,
            icon.Value,
            color.Value,
            request.Notes,
            request.Subcategories,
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
