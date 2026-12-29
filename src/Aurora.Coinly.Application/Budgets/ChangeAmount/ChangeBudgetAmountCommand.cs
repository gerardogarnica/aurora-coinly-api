namespace Aurora.Coinly.Application.Budgets.ChangeAmount;

public sealed record ChangeBudgetAmountCommand(
    Guid Id,
    decimal Amount,
    DateOnly FromMonth) : ICommand;
