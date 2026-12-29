namespace Aurora.Coinly.Application.Categories.Create;

public sealed record CreateCategoryCommand(
    string Name,
    TransactionType Type,
    string Icon,
    string Color,
    string? Notes,
    IReadOnlyCollection<NewSubcategory> Subcategories) : ICommand<Guid>;

public sealed record NewSubcategory(
    string Name,
    BudgetType? BudgetType);
