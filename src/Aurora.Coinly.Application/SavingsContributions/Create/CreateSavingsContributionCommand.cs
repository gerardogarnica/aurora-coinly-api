namespace Aurora.Coinly.Application.SavingsContributions.Create;

public sealed record CreateSavingsContributionCommand(
    Guid WalletId,
    decimal Amount,
    DateOnly StartMonth,
    DateOnly? LastMonth) : ICommand<Guid>;
