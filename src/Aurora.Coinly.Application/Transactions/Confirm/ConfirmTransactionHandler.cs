namespace Aurora.Coinly.Application.Transactions.Confirm;

internal sealed class ConfirmTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ConfirmTransactionCommand>
{
    public async Task<Result> Handle(
        ConfirmTransactionCommand command,
        CancellationToken cancellationToken)
    {
        // Get transaction, with the planned method and wallet
        Transaction? transaction = await dbContext
            .Transactions
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .Include(x => x.PaymentMethod)
            .ThenInclude(x => x!.Wallet)
            .Include(x => x.Wallet)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (transaction is null)
        {
            return Result.Fail(TransactionErrors.NotFound);
        }

        // Get the other payment method or wallet, if given
        Result<PaymentSource> source = await dbContext.GetPaymentSourceAsync(
            command.PaymentMethodId,
            command.WalletId,
            userContext.UserId,
            cancellationToken);

        if (!source.IsSuccessful)
        {
            return Result.Fail(source.Error);
        }

        // Confirm transaction
        Result<Transaction> result = transaction.Confirm(
            command.TransactionDate,
            command.Amount,
            source.Value.PaymentMethod,
            source.Value.Wallet,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
