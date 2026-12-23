namespace Aurora.Coinly.Application.Transactions.CreateExpense;

internal sealed class CreateExpenseTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateExpenseTransactionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateExpenseTransactionCommand request,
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

        if (subcategory.Type is not TransactionType.Expense)
        {
            return Result.Fail<Guid>(CategoryErrors.InvalidType);
        }

        // Get payment method
        PaymentMethod? method = await dbContext
            .PaymentMethods
            .SingleOrDefaultAsync(x => x.Id == request.PaymentMethodId && x.UserId == userContext.UserId, cancellationToken);

        if (method is null)
        {
            return Result.Fail<Guid>(PaymentMethodErrors.NotFound);
        }

        // Create transaction
        var result = Transaction.Create(
            userContext.UserId,
            request.Description,
            subcategory,
            request.TransactionDate,
            method.GetMaxPaymentDate(request.TransactionDate),
            new Money(request.Amount, Currency.FromCode(request.CurrencyCode)),
            method,
            request.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        var transaction = result.Value;

        // Pay transaction when requested from the command
        if (request.MakePayment)
        {
            if (request.WalletId is null)
            {
                return Result.Fail<Guid>(WalletErrors.NotFound);
            }

            Wallet? wallet = await dbContext
                .Wallets
                .Include(x => x.Methods)
                .SingleOrDefaultAsync(x => x.Id == request.WalletId.Value && x.UserId == userContext.UserId, cancellationToken);

            if (wallet is null)
            {
                return Result.Fail<Guid>(WalletErrors.NotFound);
            }

            result = transaction.Pay(wallet, request.TransactionDate, dateTimeService.UtcNow);
            if (!result.IsSuccessful)
            {
                return Result.Fail<Guid>(result.Error);
            }
        }

        dbContext.Transactions.Add(transaction);

        await dbContext.SaveChangesAsync(cancellationToken);

        return transaction.Id;
    }
}
