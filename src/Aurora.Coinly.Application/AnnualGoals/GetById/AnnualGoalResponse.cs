namespace Aurora.Coinly.Application.AnnualGoals.GetById;

// Remaining is negative when more than the goal was spent
public sealed record AnnualGoalResponse(
    Guid AnnualGoalId,
    int Year,
    AnnualGoalCategoryResponse Category,
    string Currency,
    decimal Goal,
    decimal Spent,
    decimal Remaining,
    DateOnly StartMonth,
    DateOnly? LastMonth,
    IReadOnlyCollection<AnnualGoalContributionResponse> Contributions,
    IReadOnlyCollection<AnnualGoalAmountResponse> Amounts,
    IReadOnlyCollection<AnnualGoalPurchaseResponse> Purchases);

public sealed record AnnualGoalCategoryResponse(
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    string Icon,
    string Color);

public sealed record AnnualGoalContributionResponse(
    DateOnly Month,
    decimal Amount);

public sealed record AnnualGoalAmountResponse(
    DateOnly FromMonth,
    decimal Amount);

public sealed record AnnualGoalPurchaseResponse(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    decimal Amount,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionStatus Status);
