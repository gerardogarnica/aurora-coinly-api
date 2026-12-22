namespace Aurora.Coinly.Application.Transactions.CreateIncome;

internal sealed class CreateIncomeTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateIncomeTransactionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateIncomeTransactionCommand request,
        CancellationToken cancellationToken)
    {
        // Get subcategory
        Subcategory? subcategory = await dbContext
            .Subcategories
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == request.SubcategoryId && x.Category.UserId == userContext.UserId, cancellationToken);

        if (subcategory is null)
        {
            bool isCategory = await dbContext
                .Categories
                .AnyAsync(x => x.Id == request.SubcategoryId && x.UserId == userContext.UserId, cancellationToken);

            return Result.Fail<Guid>(isCategory ? CategoryErrors.SubcategoryRequired : CategoryErrors.SubcategoryNotFound);
        }

        if (subcategory.Type is not TransactionType.Income)
        {
            return Result.Fail<Guid>(CategoryErrors.InvalidType);
        }

        // Create transaction
        var result = Transaction.Create(
            userContext.UserId,
            request.Description,
            subcategory,
            request.TransactionDate,
            request.TransactionDate,
            new Money(request.Amount, Currency.FromCode(request.CurrencyCode)),
            null,
            request.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        var transaction = result.Value;

        // Pay transaction
        Wallet? wallet = await dbContext
            .Wallets
            .Include(x => x.Methods)
            .SingleOrDefaultAsync(x => x.Id == request.WalletId && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail<Guid>(WalletErrors.NotFound);
        }

        result = transaction.Pay(wallet, request.TransactionDate, dateTimeService.UtcNow);
        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        dbContext.Transactions.Add(transaction);

        await dbContext.SaveChangesAsync(cancellationToken);

        return transaction.Id;
    }
}
