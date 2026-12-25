using Aurora.Coinly.Domain.Categories;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Domain.Budgets;

public class BudgetPeriod
{
    private readonly List<BudgetTransaction> _transactions = [];

    public Guid Id { get; private set; }
    public Guid BudgetId { get; private set; }
    public DateRange Period { get; private set; }
    public Money Limit { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public IReadOnlyCollection<BudgetTransaction> Transactions => _transactions.AsReadOnly();

    private BudgetPeriod()
    {
        Id = Guid.NewGuid();
    }

    internal static BudgetPeriod Create(
        Budget budget,
        DateRange period,
        Money limit,
        DateTime createdOnUtc)
    {
        return new BudgetPeriod
        {
            BudgetId = budget.Id,
            Period = period,
            Limit = limit,
            CreatedOnUtc = createdOnUtc
        };
    }

    internal void Update(Money limit, DateTime updatedOnUtc)
    {
        Limit = limit;
        UpdatedOnUtc = updatedOnUtc;
    }

    public bool IsExceeded()
    {
        return GetSpentAmount() > Limit;
    }

    public Money GetSpentAmount()
    {
        // The limit can change to other currency after the transactions were added
        return _transactions
            .Select(t => t.Amount)
            .Where(amount => amount.Currency == Limit.Currency)
            .Aggregate(Money.Zero(Limit.Currency), (acc, amount) => acc + amount);
    }

    internal void AssignTransaction(Transaction transaction) =>
        _transactions.Add(BudgetTransaction.Create(this, transaction));

    internal void RemoveTransaction(Guid transactionId) =>
        _transactions.RemoveAll(x => x.TransactionId == transactionId);
}