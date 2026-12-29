namespace Aurora.Coinly.Application.Budgets.GetById;

public sealed record GetBudgetByIdQuery(Guid Id, DateOnly Month) : IQuery<BudgetResponse>;
