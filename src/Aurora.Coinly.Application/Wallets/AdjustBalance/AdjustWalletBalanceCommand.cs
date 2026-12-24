namespace Aurora.Coinly.Application.Wallets.AdjustBalance;

public sealed record AdjustWalletBalanceCommand(
    Guid Id,
    decimal Balance,
    DateOnly AdjustedOn,
    string? Notes) : ICommand;
