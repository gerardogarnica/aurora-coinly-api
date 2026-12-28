using Aurora.Coinly.Application.Summary.RecalculateMonth;

namespace Aurora.Coinly.Application.Transactions.UndoPayment;

internal sealed class UpdateSummaryOnTransactionUnpaidEventHandler(
    ICommandHandler<RecalculateMonthlySummaryCommand> handler) : IDomainEventHandler<TransactionUnpaidEvent>
{
    public async Task Handle(
        TransactionUnpaidEvent notification,
        CancellationToken cancellationToken)
    {
        var command = new RecalculateMonthlySummaryCommand(notification.TransactionId, notification.PaymentDate);

        Result result = await handler.Handle(command, cancellationToken);

        if (!result.IsSuccessful)
        {
            throw new AuroraCoinlyException(nameof(RecalculateMonthlySummaryCommand), result.Error);
        }
    }
}
