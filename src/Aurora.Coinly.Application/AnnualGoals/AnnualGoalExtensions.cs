namespace Aurora.Coinly.Application.AnnualGoals;

internal static class AnnualGoalExtensions
{
    // What was spent in a year counts from January, even before the goal existed, until its last month
    internal static DateRange GetSpendingRange(this AnnualGoal goal, int year)
    {
        var range = DateRange.OfYear(year);

        return goal.LastMonth?.Year == year
            ? DateRange.Create(range.Start, DateRange.OfMonth(goal.LastMonth.Value).End).Value
            : range;
    }

    // One per month in force
    internal static IEnumerable<(DateOnly Month, decimal Amount)> GetContributions(this AnnualGoal goal, int year) =>
        Enumerable.Range(1, 12)
            .Select(x => new DateOnly(year, x, 1))
            .Select(x => (Month: x, Contribution: goal.GetContribution(x)))
            .Where(x => x.Contribution is not null)
            .Select(x => (x.Month, x.Contribution!.Amount));
}
