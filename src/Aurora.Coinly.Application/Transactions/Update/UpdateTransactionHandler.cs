namespace Aurora.Coinly.Application.Transactions.Update;

internal sealed class UpdateTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UpdateTransactionCommand>
{
    public async Task<Result> Handle(
        UpdateTransactionCommand command,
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

        // Get subcategory
        Result<Subcategory> subcategory = await dbContext.GetSubcategoryAsync(
            command.SubcategoryId,
            userContext.UserId,
            cancellationToken);

        if (!subcategory.IsSuccessful)
        {
            return Result.Fail(subcategory.Error);
        }

        // Get payment method and wallet
        Result<PaymentSource> source = await dbContext.GetPaymentSourceAsync(
            command.PaymentMethodId,
            command.WalletId,
            userContext.UserId,
            cancellationToken);

        if (!source.IsSuccessful)
        {
            return Result.Fail(source.Error);
        }

        // Update transaction
        Result<Transaction> result = transaction.Update(
            command.Description,
            subcategory.Value,
            command.TransactionDate,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            source.Value.PaymentMethod,
            source.Value.Wallet,
            command.Notes,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
