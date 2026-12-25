namespace Aurora.Coinly.Application.Transactions.GetList;

public sealed record TransactionSummaryResponse(
    Guid TransactionId,
    string Description,
    DateOnly TransactionDate,
    DateOnly MaxPaymentDate,
    DateOnly? PaymentDate,
    DateOnly DisplayDate,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    DisplayDateType DisplayDateType,
    string Currency,
    decimal Amount,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionStatus Status,
    bool IsPaid,
    bool IsOverdue,
    TransactionSummaryCategoryResponse Category,
    TransactionSummaryPaymentMethodResponse? PaymentMethod,
    TransactionSummaryWalletResponse? Wallet,
    string? Notes);

public sealed record TransactionSummaryCategoryResponse(
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    string Icon,
    string Color);

public sealed record TransactionSummaryPaymentMethodResponse(
    Guid PaymentMethodId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    PaymentMethodType Type);

public sealed record TransactionSummaryWalletResponse(
    Guid WalletId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    string Icon,
    string Color);
