namespace Aurora.Coinly.Application.Categories.UpdateSubcategory;

public sealed record UpdateSubcategoryCommand(
    Guid CategoryId,
    Guid SubcategoryId,
    string Name) : ICommand;
