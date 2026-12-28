namespace Aurora.Coinly.Application.Transactions.Update;

public sealed record UpdateTransactionCommand(
    Guid Id,
    Guid SubcategoryId,
    Guid? PaymentMethodId,
    Guid? WalletId,
    string Description,
    DateOnly TransactionDate,
    string CurrencyCode,
    decimal Amount,
    string? Notes) : ICommand;
