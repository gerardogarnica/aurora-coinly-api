namespace Aurora.Coinly.Application.Budgets;

// What was spent in a subcategory in one month and currency, with the budget type it has today
internal sealed record SubcategorySpending(
    Guid SubcategoryId,
    BudgetType? BudgetType,
    Currency Currency,
    int Month,
    decimal Amount);
