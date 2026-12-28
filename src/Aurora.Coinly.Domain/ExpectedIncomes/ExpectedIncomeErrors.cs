namespace Aurora.Coinly.Domain.ExpectedIncomes;

public static class ExpectedIncomeErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "ExpectedIncome.NotFound",
        "The expected income with the specified identifier was not found");

    public static readonly BaseError AlreadyExists = BaseError.Conflict(
        "ExpectedIncome.AlreadyExists",
        "There is already an expected income in that currency in those months");
}
