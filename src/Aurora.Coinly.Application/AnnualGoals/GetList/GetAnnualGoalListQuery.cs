namespace Aurora.Coinly.Application.AnnualGoals.GetList;

public sealed record GetAnnualGoalListQuery(int Year) : IQuery<IReadOnlyCollection<AnnualGoalSummaryResponse>>;
