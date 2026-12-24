namespace Aurora.Coinly.Application.Transactions.CreateExpense;

internal sealed class CreateExpenseTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateExpenseTransactionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateExpenseTransactionCommand command,
        CancellationToken cancellationToken)
    {
        // Get subcategory
        Subcategory? subcategory = await dbContext
            .Subcategories
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == command.SubcategoryId && x.Category.UserId == userContext.UserId, cancellationToken);

        if (subcategory is null)
        {
            bool isCategory = await dbContext
                .Categories
                .AnyAsync(x => x.Id == command.SubcategoryId && x.UserId == userContext.UserId, cancellationToken);

            return Result.Fail<Guid>(isCategory ? CategoryErrors.SubcategoryRequired : CategoryErrors.SubcategoryNotFound);
        }

        if (subcategory.Type is not TransactionType.Expense)
        {
            return Result.Fail<Guid>(CategoryErrors.InvalidType);
        }

        // Get payment method
        PaymentMethod? method = await dbContext
            .PaymentMethods
            .Include(x => x.Wallet)
            .SingleOrDefaultAsync(x => x.Id == command.PaymentMethodId && x.UserId == userContext.UserId, cancellationToken);

        if (method is null)
        {
            return Result.Fail<Guid>(PaymentMethodErrors.NotFound);
        }

        // Create transaction
        Result<Transaction> result = Transaction.Create(
            userContext.UserId,
            command.Description,
            subcategory,
            command.TransactionDate,
            method.GetMaxPaymentDate(command.TransactionDate),
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            method,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        Transaction transaction = result.Value;

        // An immediate method pays the expense from its wallet; a credit one leaves it pending
        if (method.Type is PaymentMethodType.Immediate)
        {
            if (method.Wallet is null)
            {
                return Result.Fail<Guid>(PaymentMethodErrors.WalletRequired);
            }

            result = transaction.Pay(method.Wallet, command.TransactionDate, dateTimeService.UtcNow);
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
