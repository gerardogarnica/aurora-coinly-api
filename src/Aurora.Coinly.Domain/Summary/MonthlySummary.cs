namespace Aurora.Coinly.Domain.Summary;

public sealed class MonthlySummary : BaseEntity
{
    public Guid UserId { get; private set; }
    public int Year { get; private set; }
    public int Month { get; private set; }
    public string CurrencyCode { get; private set; }
    public decimal TotalIncome { get; private set; }
    public decimal TotalExpense { get; private set; }
    public decimal Balance => TotalIncome - TotalExpense;

    private MonthlySummary() : base(Guid.NewGuid()) { }

    public static IList<MonthlySummary> Create(
        Guid userId,
        int year,
        string currencyCode)
    {
        List<MonthlySummary> summaries = [];

        for (int month = 1; month <= 12; month++)
        {
            MonthlySummary summary = new()
            {
                UserId = userId,
                Year = year,
                Month = month,
                CurrencyCode = currencyCode,
                TotalIncome = decimal.Zero,
                TotalExpense = decimal.Zero
            };

            summaries.Add(summary);
        }

        return summaries;
    }

    // The totals are always the sum of what was paid that month, never a running count
    public void SetTotals(decimal totalIncome, decimal totalExpense)
    {
        TotalIncome = totalIncome;
        TotalExpense = totalExpense;
    }
}
