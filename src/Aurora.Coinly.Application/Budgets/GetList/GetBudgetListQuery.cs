namespace Aurora.Coinly.Application.Budgets.GetList;

public sealed record GetBudgetListQuery(DateOnly Month) : IQuery<MonthlyBudgetsResponse>;
