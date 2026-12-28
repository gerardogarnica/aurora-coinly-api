namespace Aurora.Coinly.Application.Transactions.GetById;

public sealed record TransactionResponse(
    Guid TransactionId,
    string Description,
    DateOnly TransactionDate,
    DateOnly MaxPaymentDate,
    DateOnly? PaymentDate,
    string Currency,
    decimal Amount,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionStatus Status,
    bool IsPaid,
    bool IsOverdue,
    TransactionCategoryResponse Category,
    TransactionPaymentMethodResponse? PaymentMethod,
    TransactionWalletResponse? Wallet,
    string? Notes);

public sealed record TransactionCategoryResponse(
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    string Icon,
    string Color);

public sealed record TransactionPaymentMethodResponse(
    Guid PaymentMethodId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    PaymentMethodType Type);

public sealed record TransactionWalletResponse(
    Guid WalletId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    string Icon,
    string Color);
