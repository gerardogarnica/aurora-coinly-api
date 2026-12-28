namespace Aurora.Coinly.Application.Transactions.Discard;

internal sealed class DiscardTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : ICommandHandler<DiscardTransactionCommand>
{
    public async Task<Result> Handle(
        DiscardTransactionCommand command,
        CancellationToken cancellationToken)
    {
        // Get transaction
        Transaction? transaction = await dbContext
            .Transactions
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (transaction is null)
        {
            return Result.Fail(TransactionErrors.NotFound);
        }

        // Discard transaction
        Result result = transaction.Discard();

        if (!result.IsSuccessful)
        {
            return result;
        }

        // The only real deletion in Coinly: it never happened, so there is nothing to keep
        dbContext.Transactions.Remove(transaction);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
