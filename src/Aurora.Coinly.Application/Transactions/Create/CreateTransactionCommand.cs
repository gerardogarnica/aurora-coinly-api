namespace Aurora.Coinly.Application.Transactions.Create;

public sealed record CreateTransactionCommand(
    TransactionType? Type,
    Guid SubcategoryId,
    Guid? PaymentMethodId,
    Guid? WalletId,
    string Description,
    DateOnly TransactionDate,
    string CurrencyCode,
    decimal Amount,
    string? Notes) : ICommand<Guid>;
