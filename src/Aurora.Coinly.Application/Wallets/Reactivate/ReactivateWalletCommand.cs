namespace Aurora.Coinly.Application.Wallets.Reactivate;

public sealed record ReactivateWalletCommand(Guid Id) : ICommand;
