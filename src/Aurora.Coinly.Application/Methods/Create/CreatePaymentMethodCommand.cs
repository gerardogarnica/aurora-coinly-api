namespace Aurora.Coinly.Application.Methods.Create;

public sealed record CreatePaymentMethodCommand(
    string Name,
    bool IsDefault,
    PaymentMethodType? Type,
    Guid? WalletId,
    int? StatementCutoffDay,
    int? SuggestedPaymentDay,
    string? Notes) : ICommand<Guid>;
