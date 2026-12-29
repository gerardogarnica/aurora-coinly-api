namespace Aurora.Coinly.Application.ExpectedIncomes.GetList;

public sealed record GetExpectedIncomeListQuery(DateOnly Month) : IQuery<IReadOnlyCollection<ExpectedIncomeSummaryResponse>>;
