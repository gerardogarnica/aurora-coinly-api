namespace Aurora.Coinly.Application.Methods.Update;

public sealed record UpdatePaymentMethodCommand(
    Guid Id,
    string Name,
    Guid? WalletId,
    int? StatementCutoffDay,
    int? SuggestedPaymentDay,
    string? Notes) : ICommand;
