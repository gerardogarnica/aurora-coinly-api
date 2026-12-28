namespace Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

public sealed record SetSavingsContributionLastMonthCommand(
    Guid Id,
    DateOnly? LastMonth) : ICommand;
