namespace Aurora.Coinly.Application.Transactions.UndoPayment;

internal sealed class UndoTransactionPaymentHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UndoTransactionPaymentCommand>
{
    public async Task<Result> Handle(
        UndoTransactionPaymentCommand command,
        CancellationToken cancellationToken)
    {
        // Get transaction
        Transaction? transaction = await dbContext
            .Transactions
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .Include(x => x.PaymentMethod)
            .Include(x => x.Wallet)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (transaction is null)
        {
            return Result.Fail(TransactionErrors.NotFound);
        }

        // Undo payment
        Result<Transaction> result = transaction.UndoPayment(command.UndoneOn, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
