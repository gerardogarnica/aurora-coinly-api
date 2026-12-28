namespace Aurora.Coinly.Application.Transactions.GetById;

internal sealed class GetTransactionByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : IQueryHandler<GetTransactionByIdQuery, TransactionResponse>
{
    public async Task<Result<TransactionResponse>> Handle(
        GetTransactionByIdQuery query,
        CancellationToken cancellationToken)
    {
        DateOnly today = query.Today ?? dateTimeService.Today;

        // Get transaction
        TransactionResponse? transaction = await dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.Id == query.Id && x.UserId == userContext.UserId)
            .Select(x => new TransactionResponse(
                x.Id,
                x.Description,
                x.TransactionDate,
                x.MaxPaymentDate,
                x.PaymentDate,
                x.Amount.Currency.Code,
                x.Amount.Amount,
                x.Subcategory.Category.Type,
                x.Status,
                x.Status == TransactionStatus.Paid,
                (x.Status == TransactionStatus.Pending && x.MaxPaymentDate < today) ||
                (x.Status == TransactionStatus.Planned && x.TransactionDate < today),
                new TransactionCategoryResponse(
                    x.Subcategory.Category.Id,
                    x.Subcategory.Category.Name,
                    x.Subcategory.Id,
                    x.Subcategory.Name,
                    x.Subcategory.Category.Type,
                    x.Subcategory.Category.Icon.Value,
                    x.Subcategory.Category.Color.Value),
                x.PaymentMethod == null
                    ? null
                    : new TransactionPaymentMethodResponse(
                        x.PaymentMethod.Id,
                        x.PaymentMethod.Name,
                        x.PaymentMethod.Type),
                x.Wallet == null
                    ? null
                    : new TransactionWalletResponse(
                        x.Wallet.Id,
                        x.Wallet.Name,
                        x.Wallet.Type,
                        x.Wallet.Icon.Value,
                        x.Wallet.Color.Value),
                x.Notes))
            .SingleOrDefaultAsync(cancellationToken);

        if (transaction is null)
        {
            return Result.Fail<TransactionResponse>(TransactionErrors.NotFound);
        }

        return transaction;
    }
}
