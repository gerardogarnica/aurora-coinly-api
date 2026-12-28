namespace Aurora.Coinly.Application.SavingsContributions;

// What came into a savings wallet and what was taken out of it, both positive
internal sealed record SavingsMovement(
    Guid WalletId,
    SavingsPurpose? Purpose,
    Currency Currency,
    decimal Contributed,
    decimal Withdrawn);
