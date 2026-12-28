using Aurora.Coinly.Domain.Categories;

namespace Aurora.Coinly.Domain.AnnualGoals;

// What a person expects to spend in a year in an occasional subcategory, and how much to set aside every month for it
public sealed class AnnualGoal : RecurringAmount
{
    private const int MonthsInYear = 12;

    public Guid SubcategoryId { get; private set; }
    public Subcategory Subcategory { get; private set; } = null!;

    // Already spent in the starting year when the goal was created. Later purchases don't change the contributions
    public Money SpentBefore { get; private set; } = null!;

    private AnnualGoal() { } // EF Core

    private AnnualGoal(
        Guid id,
        Guid userId,
        Subcategory subcategory,
        Money amount,
        DateOnly startMonth,
        Money spentBefore,
        DateTime createdOnUtc) : base(id, userId, amount, startMonth, null, createdOnUtc)
    {
        SubcategoryId = subcategory.Id;
        Subcategory = subcategory;
        SpentBefore = spentBefore;
    }

    // Nothing spent before counts for a goal that starts in a later year
    public static Result<AnnualGoal> Create(
        Guid userId,
        Subcategory subcategory,
        Money amount,
        DateOnly startMonth,
        Money spentBefore,
        DateOnly today,
        DateTime createdOnUtc)
    {
        var goal = new AnnualGoal(
            Guid.NewGuid(),
            userId,
            subcategory,
            amount,
            startMonth,
            spentBefore,
            createdOnUtc);

        BaseError? error = goal.ValidateCreation(today);

        return error is null ? goal : Result.Fail<AnnualGoal>(error);
    }

    // This month is the last one that asks for a contribution
    public Result End(DateOnly today, DateTime updatedOnUtc)
    {
        if (HasEnded(today))
        {
            return Result.Fail(RecurringAmountErrors.HasEnded);
        }

        return EndBy(today, updatedOnUtc)
            ? Result.Ok()
            : Result.Fail(AnnualGoalErrors.NotStarted);
    }

    // The goal in its last month of that year. Nothing when it isn't in force in any of them
    public Money? GetGoal(int year)
    {
        DateOnly lastMonth = LastMonth?.Year == year
            ? LastMonth.Value
            : new DateOnly(year, MonthsInYear, 1);

        return GetAmount(lastMonth);
    }

    // What is missing for the goal, split between the months left in the year. It is split again when the goal changes,
    // rounded down, and December takes the rest: the contributions of a whole year add up to the goal exactly
    public Money? GetContribution(DateOnly month)
    {
        DateOnly target = ToMonth(month);
        if (GetAmount(target) is null)
        {
            return null;
        }

        DateOnly firstMonth = StartMonth.Year == target.Year ? StartMonth : new DateOnly(target.Year, 1, 1);
        decimal covered = StartMonth.Year == target.Year ? SpentBefore.Amount : 0m;
        decimal? previousGoal = null;
        decimal share = 0m;
        decimal contribution = 0m;

        for (DateOnly current = firstMonth; current <= target; current = current.AddMonths(1))
        {
            decimal goal = GetAmount(current)!.Amount;
            decimal missing = Math.Max(goal - covered, 0m);

            if (goal != previousGoal)
            {
                int monthsLeft = MonthsInYear - current.Month + 1;
                share = Math.Round(missing / monthsLeft, Money.Scale, MidpointRounding.ToZero);
                previousGoal = goal;
            }

            contribution = current.Month == MonthsInYear ? missing : share;
            covered += contribution;
        }

        return new Money(contribution, Currency);
    }

    protected override BaseError? ValidateTarget() =>
        Subcategory.ValidateAvailability() ??
        (Subcategory.BudgetType is BudgetType.Occasional ? null : AnnualGoalErrors.TypeNotAllowed);
}
