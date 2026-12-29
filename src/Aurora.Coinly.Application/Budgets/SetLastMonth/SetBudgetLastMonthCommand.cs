namespace Aurora.Coinly.Application.Budgets.SetLastMonth;

public sealed record SetBudgetLastMonthCommand(
    Guid Id,
    DateOnly? LastMonth) : ICommand;
