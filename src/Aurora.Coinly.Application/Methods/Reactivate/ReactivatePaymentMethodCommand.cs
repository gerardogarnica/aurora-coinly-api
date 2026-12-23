namespace Aurora.Coinly.Application.Methods.Reactivate;

public sealed record ReactivatePaymentMethodCommand(Guid Id, Guid? WalletId) : ICommand;
