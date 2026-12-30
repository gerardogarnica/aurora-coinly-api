namespace Aurora.Coinly.Application.Dashboard.Get;

public sealed record DashboardResponse(
    DateOnly Today,
    IReadOnlyCollection<DashboardCurrencyResponse> Currencies,
    IReadOnlyCollection<DashboardUpcomingResponse> Upcoming,
    IReadOnlyCollection<DashboardWalletResponse> Wallets);

// Balance is only the money in daily wallets. Remaining is what is left of it after paying everything owed on
// credit: negative when money is missing. Spent counts this month's purchases, paid or not
public sealed record DashboardCurrencyResponse(
    string Currency,
    decimal Balance,
    decimal Owed,
    decimal Remaining,
    decimal Saved,
    IReadOnlyCollection<DashboardDebtResponse> Debts,
    decimal Spent,
    IReadOnlyCollection<DashboardCategorySpendingResponse> Categories);

public sealed record DashboardDebtResponse(
    Guid PaymentMethodId,
    string Name,
    decimal Amount);

public sealed record DashboardCategorySpendingResponse(
    Guid CategoryId,
    string Name,
    string Icon,
    string Color,
    decimal Amount);

// Kind tells which one comes: the payment method of a credit payment, or the planned transaction
public sealed record DashboardUpcomingResponse(
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    DashboardUpcomingKind Kind,
    DateOnly Date,
    bool IsOverdue,
    IReadOnlyCollection<DashboardAmountResponse> Amounts,
    DashboardPaymentMethodResponse? PaymentMethod,
    DashboardPlannedResponse? Planned);

public enum DashboardUpcomingKind
{
    CreditPayment,
    Planned
}

public sealed record DashboardAmountResponse(
    string Currency,
    decimal Amount);

public sealed record DashboardPaymentMethodResponse(
    Guid PaymentMethodId,
    string Name);

public sealed record DashboardPlannedResponse(
    Guid TransactionId,
    string Description,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    DashboardPlannedCategoryResponse Category);

public sealed record DashboardPlannedCategoryResponse(
    Guid CategoryId,
    string Name,
    string Icon,
    string Color);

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
