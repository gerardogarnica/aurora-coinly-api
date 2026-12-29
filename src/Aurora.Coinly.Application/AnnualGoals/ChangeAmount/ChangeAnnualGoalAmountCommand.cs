namespace Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

public sealed record ChangeAnnualGoalAmountCommand(
    Guid Id,
    decimal Amount,
    DateOnly FromMonth) : ICommand;
