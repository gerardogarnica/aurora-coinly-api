namespace Aurora.Coinly.Domain.Transactions.Events;

public sealed class TransactionRecategorizedEvent(Guid transactionId) : DomainEvent
{
    public Guid TransactionId { get; init; } = transactionId;
}
