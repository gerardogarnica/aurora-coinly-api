namespace Aurora.Coinly.Domain.Methods;

public sealed record BillingCycle : IValueObject
{
    public const int MinDay = 1;
    public const int MaxDay = 31;

    public int StatementCutoffDay { get; }
    public int SuggestedPaymentDay { get; }

    private BillingCycle(int statementCutoffDay, int suggestedPaymentDay)
    {
        StatementCutoffDay = statementCutoffDay;
        SuggestedPaymentDay = suggestedPaymentDay;
    }

    public static Result<BillingCycle> Create(int statementCutoffDay, int suggestedPaymentDay)
    {
        if (statementCutoffDay is < MinDay or > MaxDay)
        {
            return Result.Fail<BillingCycle>(BillingCycleErrors.InvalidStatementCutoffDay);
        }

        if (suggestedPaymentDay is < MinDay or > MaxDay)
        {
            return Result.Fail<BillingCycle>(BillingCycleErrors.InvalidSuggestedPaymentDay);
        }

        return new BillingCycle(statementCutoffDay, suggestedPaymentDay);
    }

    public DateOnly GetMaxPaymentDate(DateOnly transactionDate)
    {
        int monthsToPayment = 0;

        // From the cutoff day on, the transaction belongs to the next statement
        if (transactionDate.Day >= ClampToMonth(StatementCutoffDay, transactionDate))
        {
            monthsToPayment++;
        }

        // The statement is paid the month after it closes
        if (StatementCutoffDay > SuggestedPaymentDay)
        {
            monthsToPayment++;
        }

        DateOnly paymentMonth = new DateOnly(transactionDate.Year, transactionDate.Month, 1).AddMonths(monthsToPayment);

        return new DateOnly(
            paymentMonth.Year,
            paymentMonth.Month,
            ClampToMonth(SuggestedPaymentDay, paymentMonth));
    }

    // A day that the month doesn't have becomes its last day
    private static int ClampToMonth(int day, DateOnly month) =>
        Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month));
}
