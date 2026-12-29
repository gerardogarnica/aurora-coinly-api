namespace Aurora.Coinly.Application.Dashboard.Get;

public sealed record DashboardResponse(
    DateOnly Today,
    IReadOnlyCollection<DashboardCurrencyResponse> Currencies,
    IReadOnlyCollection<DashboardWalletResponse> Wallets);

// Balance is only the money in daily wallets. Remaining is what is left of it after paying everything owed on
// credit: negative when money is missing
public sealed record DashboardCurrencyResponse(
    string Currency,
    decimal Balance,
    decimal Owed,
    decimal Remaining,
    decimal Saved,
    IReadOnlyCollection<DashboardDebtResponse> Debts);

public sealed record DashboardDebtResponse(
    Guid PaymentMethodId,
    string Name,
    decimal Amount);

public sealed record DashboardWalletResponse(
    Guid WalletId,
    string Name,
    string CurrencyCode,
    decimal Balance,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    SavingsPurpose? Purpose,
    string Icon,
    string Color);
