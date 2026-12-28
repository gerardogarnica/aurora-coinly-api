namespace Aurora.Coinly.Application.AnnualGoals.GetList;

// Remaining is negative when more than the goal was spent
public sealed record AnnualGoalSummaryResponse(
    Guid AnnualGoalId,
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    string Currency,
    decimal Goal,
    decimal Spent,
    decimal Remaining,
    DateOnly StartMonth,
    DateOnly? LastMonth,
    IReadOnlyCollection<AnnualGoalSummaryContributionResponse> Contributions);

public sealed record AnnualGoalSummaryContributionResponse(
    DateOnly Month,
    decimal Amount);
