namespace Aurora.Coinly.Domain.Shared;

// An amount that repeats every month until it changes or ends. Months are stored as their first day,
// and every method accepts any day of the month
public abstract class RecurringAmount : BaseEntity
{
    // Not private: EF doesn't find a private field of a base class that isn't mapped
    private protected readonly List<AmountVersion> _amounts = [];

    public Guid UserId { get; private set; }
    public DateOnly StartMonth { get; private set; }
    public DateOnly? LastMonth { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public Currency Currency => _amounts[0].Amount.Currency;
    public IReadOnlyCollection<AmountVersion> Amounts => _amounts.AsReadOnly();

    protected RecurringAmount() : base(Guid.Empty) { } // EF Core

    protected RecurringAmount(
        Guid id,
        Guid userId,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateTime createdOnUtc) : base(id)
    {
        UserId = userId;
        StartMonth = ToMonth(startMonth);
        LastMonth = lastMonth is null ? null : ToMonth(lastMonth.Value);
        CreatedOnUtc = createdOnUtc;

        _amounts.Add(AmountVersion.Create(StartMonth, amount));
    }

    // Nothing when the month is before the starting one or after the last one
    public Money? GetAmount(DateOnly month)
    {
        DateOnly target = ToMonth(month);
        if (!Overlaps(target, target))
        {
            return null;
        }

        return _amounts
            .Where(x => x.FromMonth <= target)
            .MaxBy(x => x.FromMonth)!
            .Amount;
    }

    public bool Overlaps(DateOnly startMonth, DateOnly? lastMonth) =>
        StartMonth <= ToMonth(lastMonth ?? DateOnly.MaxValue) &&
        ToMonth(startMonth) <= (LastMonth ?? DateOnly.MaxValue);

    // What the amount is for (a subcategory, a wallet) may stop admitting it: archived, or with other type
    protected abstract BaseError? ValidateTarget();

    protected BaseError? ValidateCreation(DateOnly today)
    {
        BaseError? error = ValidateTarget();
        if (error is not null)
        {
            return error;
        }

        if (_amounts[0].Amount.Amount <= 0)
        {
            return RecurringAmountErrors.InvalidAmount;
        }

        if (StartMonth < GetCurrentMonth(today))
        {
            return RecurringAmountErrors.MonthInPast;
        }

        return LastMonth < StartMonth ? RecurringAmountErrors.LastMonthBeforeStart : null;
    }

    protected static DateOnly ToMonth(DateOnly date) => new(date.Year, date.Month, 1);

    // Today is in UTC: on the last night of the month it is already the next one, so yesterday counts too
    private static DateOnly GetCurrentMonth(DateOnly today) => ToMonth(today.AddDays(-1));
}
