namespace Aurora.Coinly.Application.MonthlyPlan.Get;

// One amount of the plan: what was planned, what happened, or both. The response adds them up by currency and part
internal sealed record PlanEntry(
    PlanPart Part,
    Currency Currency,
    decimal? Planned,
    decimal Actual);

internal enum PlanPart
{
    Income,
    FixedExpenses,
    VariableExpenses,
    OccasionalContributions,
    Savings,
    UnbudgetedSpending,
    OccasionalSpending
}
