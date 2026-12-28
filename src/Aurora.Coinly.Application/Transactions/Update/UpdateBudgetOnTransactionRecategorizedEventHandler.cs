using Aurora.Coinly.Application.Budgets.ReassignTransaction;

namespace Aurora.Coinly.Application.Transactions.Update;

internal sealed class UpdateBudgetOnTransactionRecategorizedEventHandler(
    ICommandHandler<ReassignTransactionBudgetCommand> handler) : IDomainEventHandler<TransactionRecategorizedEvent>
{
    public async Task Handle(
        TransactionRecategorizedEvent notification,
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
