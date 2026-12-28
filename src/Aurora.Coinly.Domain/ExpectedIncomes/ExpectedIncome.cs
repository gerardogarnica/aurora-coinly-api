namespace Aurora.Coinly.Domain.ExpectedIncomes;

// What a person expects to receive every month in one currency, adding up all its sources
public sealed class ExpectedIncome : RecurringAmount
{
    private ExpectedIncome() { } // EF Core

    private ExpectedIncome(
        Guid id,
        Guid userId,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateTime createdOnUtc) : base(id, userId, amount, startMonth, lastMonth, createdOnUtc)
    {
    }

    public static Result<ExpectedIncome> Create(
        Guid userId,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateOnly today,
        DateTime createdOnUtc)
    {
        var income = new ExpectedIncome(
            Guid.NewGuid(),
            userId,
            amount,
            startMonth,
            lastMonth,
            createdOnUtc);

        BaseError? error = income.ValidateCreation(today);

        return error is null ? income : Result.Fail<ExpectedIncome>(error);
    }

    // It isn't tied to anything that can be archived
    protected override BaseError? ValidateTarget() => null;
}
