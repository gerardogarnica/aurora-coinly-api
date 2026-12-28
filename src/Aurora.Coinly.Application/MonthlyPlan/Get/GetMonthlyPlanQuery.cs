namespace Aurora.Coinly.Application.MonthlyPlan.Get;

public sealed record GetMonthlyPlanQuery(DateOnly Month) : IQuery<MonthlyPlanResponse>;
