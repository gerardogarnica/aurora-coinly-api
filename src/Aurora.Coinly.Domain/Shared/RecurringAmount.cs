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

    // Later changes stay as they were. What it is for must be loaded: see ValidateTarget
    public Result ChangeAmount(decimal amount, DateOnly fromMonth, DateOnly today, DateTime updatedOnUtc)
    {
        DateOnly month = ToMonth(fromMonth);

        BaseError? error = ValidateEditable(today) ?? ValidateAmountChange(amount, month, today);
        if (error is not null)
        {
            return Result.Fail(error);
        }

        var newAmount = new Money(amount, Currency);
        AmountVersion? version = _amounts.Find(x => x.FromMonth == month);

        if (version is null)
        {
            _amounts.Add(AmountVersion.Create(month, newAmount));
        }
        else
        {
            version.Change(newAmount);
        }

        UpdatedOnUtc = updatedOnUtc;

        return Result.Ok();
    }

    // Without a last month it repeats with no end. What it is for must be loaded: see ValidateTarget
    public Result SetLastMonth(DateOnly? lastMonth, DateOnly today, DateTime updatedOnUtc)
    {
        DateOnly? month = lastMonth is null ? null : ToMonth(lastMonth.Value);

        BaseError? error = ValidateEditable(today) ?? ValidateLastMonth(month, today);
        if (error is not null)
        {
            return Result.Fail(error);
        }

        ApplyLastMonth(month, updatedOnUtc);

        return Result.Ok();
    }

    // Ends it because what it is for no longer admits it. False when no month is left: whoever calls removes it
    public bool EndBy(DateOnly lastMonth, DateTime updatedOnUtc)
    {
        DateOnly month = ToMonth(lastMonth);
        if (StartMonth > month)
        {
            return false;
        }

        if (LastMonth is null || LastMonth > month)
        {
            ApplyLastMonth(month, updatedOnUtc);
        }

        return true;
    }

    // Only says whether it can be removed: it must not have counted in a past month
    public Result Discard(DateOnly today) => StartMonth < GetCurrentMonth(today)
        ? Result.Fail(RecurringAmountErrors.AlreadyStarted)
        : Result.Ok();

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

    protected bool HasEnded(DateOnly today) => LastMonth < GetCurrentMonth(today);

    protected static DateOnly ToMonth(DateOnly date) => new(date.Year, date.Month, 1);

    private BaseError? ValidateEditable(DateOnly today) =>
        HasEnded(today) ? RecurringAmountErrors.HasEnded : ValidateTarget();

    private BaseError? ValidateAmountChange(decimal amount, DateOnly month, DateOnly today)
    {
        if (amount <= 0)
        {
            return RecurringAmountErrors.InvalidAmount;
        }

        if (month < GetCurrentMonth(today))
        {
            return RecurringAmountErrors.MonthInPast;
        }

        return Overlaps(month, month) ? null : RecurringAmountErrors.MonthOutOfRange;
    }

    // The previous month is allowed: it means that the current one no longer counts
    private BaseError? ValidateLastMonth(DateOnly? month, DateOnly today)
    {
        if (month < StartMonth)
        {
            return RecurringAmountErrors.LastMonthBeforeStart;
        }

        return month < GetCurrentMonth(today).AddMonths(-1) ? RecurringAmountErrors.MonthInPast : null;
    }

    private void ApplyLastMonth(DateOnly? month, DateTime updatedOnUtc)
    {
        LastMonth = month;
        UpdatedOnUtc = updatedOnUtc;

        _amounts.RemoveAll(x => x.FromMonth > month);
    }

    // Today is in UTC: on the last night of the month it is already the next one, so yesterday counts too
    private static DateOnly GetCurrentMonth(DateOnly today) => ToMonth(today.AddDays(-1));
}
