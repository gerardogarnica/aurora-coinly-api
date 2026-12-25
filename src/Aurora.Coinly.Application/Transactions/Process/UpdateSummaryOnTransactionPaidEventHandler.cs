using Aurora.Coinly.Application.Summary.RecalculateMonth;

namespace Aurora.Coinly.Application.Transactions.Process;

internal sealed class UpdateSummaryOnTransactionPaidEventHandler(
    ICommandHandler<RecalculateMonthlySummaryCommand> handler) : IDomainEventHandler<TransactionPaidEvent>
{
    public async Task Handle(
        TransactionPaidEvent notification,
        CancellationToken cancellationToken)
    {
        var command = new RecalculateMonthlySummaryCommand(notification.TransactionId, null);

        Result result = await handler.Handle(command, cancellationToken);

        if (!result.IsSuccessful)
        {
            throw new AuroraCoinlyException(nameof(RecalculateMonthlySummaryCommand), result.Error);
        }
    }
}
