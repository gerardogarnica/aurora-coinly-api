namespace Aurora.Coinly.Application.SavingsContributions.GetList;

public sealed record GetSavingsContributionListQuery(DateOnly Month) : IQuery<MonthlyContributionsResponse>;
