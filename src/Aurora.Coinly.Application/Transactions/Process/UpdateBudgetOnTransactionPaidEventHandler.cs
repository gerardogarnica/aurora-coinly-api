using Aurora.Coinly.Application.Budgets.ReassignTransaction;

namespace Aurora.Coinly.Application.Transactions.Process;

internal sealed class UpdateBudgetOnTransactionPaidEventHandler(
    ICommandHandler<ReassignTransactionBudgetCommand> handler) : IDomainEventHandler<TransactionPaidEvent>
{
    public async Task Handle(
        TransactionPaidEvent notification,
        CancellationToken cancellationToken)
    {
        var command = new ReassignTransactionBudgetCommand(notification.TransactionId);

        Result result = await handler.Handle(command, cancellationToken);

        if (!result.IsSuccessful)
        {
            throw new AuroraCoinlyException(nameof(ReassignTransactionBudgetCommand), result.Error);
        }
    }
}
