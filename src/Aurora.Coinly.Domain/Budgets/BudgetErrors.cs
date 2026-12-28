namespace Aurora.Coinly.Domain.Budgets;

public static class BudgetErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "Budget.NotFound",
        "The budget with the specified identifier was not found");

    public static readonly BaseError BudgetAlreadyExists = BaseError.Conflict(
        "Budget.BudgetAlreadyExists",
        "The budget already exists for the specified category and year");

    public static readonly BaseError IsClosed = BaseError.Validation(
        "Budget.IsClosed",
        "The budget is closed");

    public static readonly BaseError PeriodNotFound = BaseError.NotFound(
        "Budget.PeriodNotFound",
        "The budget period with the specified identifier was not found");
}
