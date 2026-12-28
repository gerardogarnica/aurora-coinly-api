namespace Aurora.Coinly.Application.Transactions.Create;

internal sealed class CreateTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateTransactionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateTransactionCommand command,
        CancellationToken cancellationToken)
    {
        // Get subcategory
        Result<Subcategory> subcategory = await dbContext.GetSubcategoryAsync(
            command.SubcategoryId,
            userContext.UserId,
            cancellationToken);

        if (!subcategory.IsSuccessful)
        {
            return Result.Fail<Guid>(subcategory.Error);
        }

        // Get payment method and wallet
        Result<PaymentSource> source = await dbContext.GetPaymentSourceAsync(
            command.PaymentMethodId,
            command.WalletId,
            userContext.UserId,
            cancellationToken);

        if (!source.IsSuccessful)
        {
            return Result.Fail<Guid>(source.Error);
        }

        // Create transaction
        Result<Transaction> result = Transaction.Create(
            userContext.UserId,
            command.Type!.Value,
            command.Description,
            subcategory.Value,
            command.TransactionDate,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            source.Value.PaymentMethod,
            source.Value.Wallet,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        dbContext.Transactions.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
