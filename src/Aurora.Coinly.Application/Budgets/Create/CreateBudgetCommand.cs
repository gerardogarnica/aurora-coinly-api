namespace Aurora.Coinly.Application.Budgets.Create;

public sealed record CreateBudgetCommand(
    Guid SubcategoryId,
    string CurrencyCode,
    decimal Amount,
    DateOnly StartMonth,
    DateOnly? LastMonth) : ICommand<Guid>;
