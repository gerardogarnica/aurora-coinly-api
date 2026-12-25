namespace Aurora.Coinly.Application.Transactions.Plan;

// TransactionDate is the expected date
public sealed record PlanTransactionCommand(
    TransactionType? Type,
    Guid SubcategoryId,
    Guid? PaymentMethodId,
    Guid? WalletId,
    string Description,
    DateOnly TransactionDate,
    string CurrencyCode,
    decimal Amount,
    string? Notes) : ICommand<Guid>;
