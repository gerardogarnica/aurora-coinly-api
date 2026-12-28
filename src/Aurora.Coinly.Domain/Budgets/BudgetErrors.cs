namespace Aurora.Coinly.Domain.Budgets;

public static class BudgetErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "Budget.NotFound",
        "The budget with the specified identifier was not found");

    public static readonly BaseError AlreadyExists = BaseError.Conflict(
        "Budget.AlreadyExists",
        "The subcategory already has a budget in those months");

    public static readonly BaseError TypeNotAllowed = BaseError.Validation(
        "Budget.TypeNotAllowed",
        "Only a fixed or variable expense subcategory can have a monthly budget");
}
