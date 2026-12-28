namespace Aurora.Coinly.Application.Budgets.GetList;

public sealed record MonthlyBudgetsResponse(
    DateOnly Month,
    IReadOnlyCollection<CategoryBudgetsResponse> Categories,
    IReadOnlyCollection<UnbudgetedSpendingResponse> Unbudgeted);

public sealed record CategoryBudgetsResponse(
    Guid CategoryId,
    string Name,
    string Icon,
    string Color,
    IReadOnlyCollection<BudgetSummaryResponse> Budgets,
    IReadOnlyCollection<BudgetTotalResponse> Totals);

// Remaining is negative when more than the budget was spent
public sealed record BudgetSummaryResponse(
    Guid BudgetId,
    Guid SubcategoryId,
    string SubcategoryName,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    BudgetType BudgetType,
    string Currency,
    decimal Amount,
    decimal Spent,
    decimal Remaining,
    DateOnly StartMonth,
    DateOnly? LastMonth);

public sealed record BudgetTotalResponse(
    string Currency,
    decimal Amount,
    decimal Spent,
    decimal Remaining);

public sealed record UnbudgetedSpendingResponse(
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    string Currency,
    decimal Amount);
