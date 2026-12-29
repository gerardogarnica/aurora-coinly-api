namespace Aurora.Coinly.Application.SavingsContributions.GetList;

public sealed record MonthlyContributionsResponse(
    DateOnly Month,
    IReadOnlyCollection<SavingsContributionSummaryResponse> Contributions,
    IReadOnlyCollection<SavingsContributionTotalResponse> Totals);

// Remaining is negative when more than expected was contributed. What was withdrawn doesn't reduce what was contributed
public sealed record SavingsContributionSummaryResponse(
    Guid SavingsContributionId,
    SavingsContributionWalletResponse Wallet,
    string Currency,
    decimal Amount,
    decimal Contributed,
    decimal Remaining,
    decimal Withdrawn,
    DateOnly StartMonth,
    DateOnly? LastMonth,
    IReadOnlyCollection<SavingsContributionAmountResponse> Amounts);

public sealed record SavingsContributionWalletResponse(
    Guid WalletId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    SavingsPurpose? Purpose,
    string Icon,
    string Color);

public sealed record SavingsContributionAmountResponse(
    DateOnly FromMonth,
    decimal Amount);

public sealed record SavingsContributionTotalResponse(
    string Currency,
    decimal Amount,
    decimal Contributed,
    decimal Remaining,
    decimal Withdrawn);
