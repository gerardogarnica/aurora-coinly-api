namespace Aurora.Coinly.Application.Categories.MoveSubcategory;

public sealed record MoveSubcategoryCommand(
    Guid CategoryId,
    Guid SubcategoryId,
    Guid TargetCategoryId) : ICommand;
