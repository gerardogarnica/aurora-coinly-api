namespace Aurora.Coinly.Application.Categories.ReactivateSubcategory;

public sealed record ReactivateSubcategoryCommand(
    Guid CategoryId,
    Guid SubcategoryId) : ICommand;
