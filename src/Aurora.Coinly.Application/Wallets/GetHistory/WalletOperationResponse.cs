namespace Aurora.Coinly.Application.Wallets.GetHistory;

public sealed record WalletOperationResponse(
    Guid OperationId,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletHistoryType Type,
    string Description,
    DateOnly Date,
    decimal Amount,
    Guid? TransactionId,
    WalletOperationCounterpartResponse? CounterpartWallet);

public sealed record WalletOperationCounterpartResponse(
    Guid WalletId,
    string Name);
