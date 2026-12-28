namespace Aurora.Coinly.Application.Budgets.GetById;

// Remaining is negative when more than the budget was spent
public sealed record BudgetResponse(
    Guid BudgetId,
    DateOnly Month,
    BudgetCategoryResponse Category,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    BudgetType BudgetType,
    string Currency,
    decimal Amount,
    decimal Spent,
    decimal Remaining,
    DateOnly StartMonth,
    DateOnly? LastMonth,
    IReadOnlyCollection<BudgetAmountResponse> Amounts,
    IReadOnlyCollection<BudgetPurchaseResponse> Purchases);

public sealed record BudgetCategoryResponse(
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    string Icon,
    string Color);

public sealed record BudgetAmountResponse(
    DateOnly FromMonth,
    decimal Amount);

public sealed record BudgetPurchaseResponse(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    decimal Amount,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionStatus Status);
