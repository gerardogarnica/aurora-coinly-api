namespace Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

public sealed record ChangeSavingsContributionAmountCommand(
    Guid Id,
    decimal Amount,
    DateOnly FromMonth) : ICommand;
