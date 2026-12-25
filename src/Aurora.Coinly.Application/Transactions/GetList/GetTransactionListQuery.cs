namespace Aurora.Coinly.Application.Transactions.GetList;

public sealed record GetTransactionListQuery(
    DateOnly DateFrom,
    DateOnly DateTo,
    TransactionStatus? Status,
    Guid? CategoryId,
    Guid? SubcategoryId,
    Guid? PaymentMethodId,
    Guid? WalletId,
    TransactionType? Type,
    DisplayDateType DisplayDateType,
    DateOnly? Today) : IQuery<IReadOnlyCollection<TransactionSummaryResponse>>;
