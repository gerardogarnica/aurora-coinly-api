namespace Aurora.Coinly.Application.Categories.CreateSubcategory;

public sealed record CreateSubcategoryCommand(
    Guid CategoryId,
    string Name,
    BudgetType? BudgetType) : ICommand<Guid>;
