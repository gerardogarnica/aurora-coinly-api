using Aurora.Coinly.Application.Budgets.ReassignTransaction;

namespace Aurora.Coinly.Application.Transactions.UndoPayment;

internal sealed class UpdateBudgetOnTransactionUnpaidEventHandler(
    ICommandHandler<ReassignTransactionBudgetCommand> handler) : IDomainEventHandler<TransactionUnpaidEvent>
{
    public async Task Handle(
        TransactionUnpaidEvent notification,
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
