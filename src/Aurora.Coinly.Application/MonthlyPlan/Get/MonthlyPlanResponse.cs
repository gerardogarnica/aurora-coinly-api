namespace Aurora.Coinly.Application.MonthlyPlan.Get;

public sealed record MonthlyPlanResponse(
    DateOnly Month,
    IReadOnlyCollection<CurrencyPlanResponse> Currencies);

// Available is the expected income minus the four planned parts: negative when money is missing, and empty
// without an expected income. Unbudgeted and occasional spending are shown, but they don't reduce it
public sealed record CurrencyPlanResponse(
    string Currency,
    PlannedIncomeResponse Income,
    PlannedPartResponse FixedExpenses,
    PlannedPartResponse VariableExpenses,
    PlannedPartResponse OccasionalContributions,
    PlannedPartResponse Savings,
    decimal UnbudgetedSpending,
    decimal OccasionalSpending,
    decimal? Available);

public sealed record PlannedIncomeResponse(
    decimal? Planned,
    decimal Actual);

public sealed record PlannedPartResponse(
    decimal Planned,
    decimal Actual);
