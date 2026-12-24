namespace Aurora.Coinly.Application.Methods.GetById;

public sealed record PaymentMethodResponse(
    Guid PaymentMethodId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    PaymentMethodType Type,
    bool IsDefault,
    PaymentMethodWalletResponse? Wallet,
    int? StatementCutoffDay,
    int? SuggestedPaymentDay,
    bool IsArchived,
    string? Notes);

public sealed record PaymentMethodWalletResponse(
    Guid WalletId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    string Icon,
    string Color,
    string CurrencyCode);
