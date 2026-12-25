namespace Aurora.Coinly.Domain.Transactions.Events;

public sealed class TransactionPaidEvent(Guid transactionId) : DomainEvent
{
    public Guid TransactionId { get; init; } = transactionId;
}
