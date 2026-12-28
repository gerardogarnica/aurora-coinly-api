namespace Aurora.Coinly.Domain.Shared;

// The amount that applies from a month until the next version
public sealed class AmountVersion
{
    public Guid Id { get; private set; }
    public DateOnly FromMonth { get; private set; }
    public Money Amount { get; private set; }

    private AmountVersion() { } // EF Core

    private AmountVersion(Guid id, DateOnly fromMonth, Money amount)
    {
        Id = id;
        FromMonth = fromMonth;
        Amount = amount;
    }

    internal static AmountVersion Create(DateOnly fromMonth, Money amount) => new(Guid.NewGuid(), fromMonth, amount);

    internal void Change(Money amount) => Amount = amount;
}
