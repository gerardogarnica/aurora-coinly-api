namespace Aurora.Coinly.Application.Wallets.Update;

public sealed record UpdateWalletCommand(
    Guid Id,
    string Name,
    SavingsPurpose? Purpose,
    bool AllowNegative,
    string Icon,
    string Color,
    string? Notes) : ICommand;
