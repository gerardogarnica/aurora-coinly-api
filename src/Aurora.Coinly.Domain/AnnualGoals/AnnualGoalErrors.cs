namespace Aurora.Coinly.Domain.AnnualGoals;

public static class AnnualGoalErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "AnnualGoal.NotFound",
        "The annual goal with the specified identifier was not found");

    public static readonly BaseError AlreadyExists = BaseError.Conflict(
        "AnnualGoal.AlreadyExists",
        "The subcategory already has an annual goal in those months");

    public static readonly BaseError TypeNotAllowed = BaseError.Validation(
        "AnnualGoal.TypeNotAllowed",
        "Only an occasional expense subcategory can have an annual goal");

    public static readonly BaseError NotStarted = BaseError.Validation(
        "AnnualGoal.NotStarted",
        "The annual goal has not started yet, so it can only be deleted");
}
