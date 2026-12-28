namespace Aurora.Coinly.Domain.Transactions.Events;

// PaymentDate is the one the transaction had: the month it no longer counts in
public sealed class TransactionUnpaidEvent(Guid transactionId, DateOnly paymentDate) : DomainEvent
{
    public Guid TransactionId { get; init; } = transactionId;
    public DateOnly PaymentDate { get; init; } = paymentDate;
}
