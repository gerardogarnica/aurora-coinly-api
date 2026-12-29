using Aurora.Coinly.Domain.Categories;

namespace Aurora.Coinly.Domain.Budgets;

// What a person expects to spend every month in a fixed or variable subcategory
public sealed class Budget : RecurringAmount
{
    public Guid SubcategoryId { get; private set; }
    public Subcategory Subcategory { get; private set; } = null!;

    // The current type of its subcategory. If it became occasional, the past months stay among the variable ones
    public BudgetType Type => Subcategory.BudgetType is BudgetType.Fixed ? BudgetType.Fixed : BudgetType.Variable;

    private Budget() { } // EF Core

    private Budget(
        Guid id,
        Guid userId,
        Subcategory subcategory,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateTime createdOnUtc) : base(id, userId, amount, startMonth, lastMonth, createdOnUtc)
    {
        SubcategoryId = subcategory.Id;
        Subcategory = subcategory;
    }

    public static Result<Budget> Create(
        Guid userId,
        Subcategory subcategory,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateOnly today,
        DateTime createdOnUtc)
    {
        var budget = new Budget(
            Guid.NewGuid(),
            userId,
            subcategory,
            amount,
            startMonth,
            lastMonth,
            createdOnUtc);

        BaseError? error = budget.ValidateCreation(today);

        return error is null ? budget : Result.Fail<Budget>(error);
    }

    protected override BaseError? ValidateTarget() =>
        Subcategory.ValidateAvailability() ??
        (Subcategory.BudgetType is BudgetType.Fixed or BudgetType.Variable ? null : BudgetErrors.TypeNotAllowed);
}
