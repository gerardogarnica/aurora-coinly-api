namespace Aurora.Coinly.Application.Transactions.Confirm;

public sealed record ConfirmTransactionCommand(
    Guid Id,
    DateOnly TransactionDate,
    decimal Amount,
    Guid? PaymentMethodId,
    Guid? WalletId) : ICommand;
