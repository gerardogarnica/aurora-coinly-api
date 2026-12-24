namespace Aurora.Coinly.Application.Wallets.GetList;

public sealed record WalletSummaryResponse(
    Guid WalletId,
    string Name,
    string CurrencyCode,
    decimal Balance,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    SavingsPurpose? Purpose,
    bool AllowNegative,
    string Icon,
    string Color,
    bool CanArchive,
    bool IsArchived,
    string? Notes,
    DateOnly OpenedOn,
    DateOnly LastOperationOn);
