namespace Aurora.Coinly.Application.Categories.Create;

public sealed record CreateCategoryCommand(
    string Name,
    TransactionType Type,
    string Icon,
    string Color,
    string? Notes,
    IReadOnlyCollection<string> Subcategories) : ICommand<Guid>;
