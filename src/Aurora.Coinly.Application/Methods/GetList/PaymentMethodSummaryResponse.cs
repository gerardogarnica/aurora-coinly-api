namespace Aurora.Coinly.Application.Methods.GetList;

public sealed record PaymentMethodSummaryResponse(
    Guid PaymentMethodId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    PaymentMethodType Type,
    bool IsDefault,
    PaymentMethodWalletSummaryResponse? Wallet,
    int? StatementCutoffDay,
    int? SuggestedPaymentDay,
    bool IsArchived,
    string? Notes);

public sealed record PaymentMethodWalletSummaryResponse(
    Guid WalletId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    string Icon,
    string Color,
    string CurrencyCode);
