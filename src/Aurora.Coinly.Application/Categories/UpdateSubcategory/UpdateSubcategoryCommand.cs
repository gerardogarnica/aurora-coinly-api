namespace Aurora.Coinly.Application.Categories.UpdateSubcategory;

public sealed record UpdateSubcategoryCommand(
    Guid CategoryId,
    Guid SubcategoryId,
    string Name,
    BudgetType? BudgetType) : ICommand;
