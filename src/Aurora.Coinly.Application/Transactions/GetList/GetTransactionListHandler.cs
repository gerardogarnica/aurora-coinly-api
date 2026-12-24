namespace Aurora.Coinly.Application.Transactions.GetList;

internal sealed class GetTransactionListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetTransactionListQuery, IReadOnlyCollection<TransactionModel>>
{
    public async Task<Result<IReadOnlyCollection<TransactionModel>>> Handle(
        GetTransactionListQuery request,
        CancellationToken cancellationToken)
    {
        // Get transactions
        Result<DateRange> dateRangeResult = DateRange.Create(request.DateFrom, request.DateTo);
        if (!dateRangeResult.IsSuccessful)
        {
            return Result.Fail<IReadOnlyCollection<TransactionModel>>(dateRangeResult.Error);
        }

        DateRange dateRange = dateRangeResult.Value;

        var query = dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .AsQueryable();

        query = request.DisplayDateType == DisplayDateType.TransactionDate
            ? query.Where(x => x.TransactionDate >= dateRange.Start && x.TransactionDate <= dateRange.End)
            : query.Where(x => x.PaymentDate >= dateRange.Start && x.PaymentDate <= dateRange.End);

        if (request.Status is not null)
        {
            query = query.Where(x => x.Status == request.Status);
        }

        if (request.CategoryId is not null)
        {
            query = query.Where(x => x.Subcategory.CategoryId == request.CategoryId.Value);
        }

        if (request.SubcategoryId is not null)
        {
            query = query.Where(x => x.SubcategoryId == request.SubcategoryId.Value);
        }

        if (request.PaymentMethodId is not null)
        {
            query = query.Where(x => x.PaymentMethodId == request.PaymentMethodId.Value);
        }

        // Project to transaction models
        List<TransactionModel> transactions = await query
            .OrderBy(x => x.TransactionDate)
            .ThenBy(x => x.CreatedOnUtc)
            .Select(x => new TransactionModel(
                x.Id,
                x.Description,
                x.TransactionDate,
                x.MaxPaymentDate,
                x.PaymentDate,
                request.DisplayDateType == DisplayDateType.TransactionDate ? x.TransactionDate : x.PaymentDate ?? x.TransactionDate,
                request.DisplayDateType,
                x.Amount.Currency.Code,
                x.Amount.Amount,
                x.Subcategory.Category.Type,
                x.Status,
                x.IsPaid,
                new TransactionCategoryModel(
                    x.Subcategory.Category.Id,
                    x.Subcategory.Category.Name,
                    x.Subcategory.Id,
                    x.Subcategory.Name,
                    x.Subcategory.Category.Type,
                    x.Subcategory.Category.Icon.Value,
                    x.Subcategory.Category.Color.Value),
                x.PaymentMethod == null
                    ? null
                    : new TransactionPaymentMethodModel(
                        x.PaymentMethod.Id,
                        x.PaymentMethod.Name,
                        x.PaymentMethod.Type),
                x.Wallet == null
                    ? null
                    : new TransactionWalletModel(
                        x.Wallet.Id,
                        x.Wallet.Name,
                        x.Wallet.Type,
                        x.Wallet.Icon.Value,
                        x.Wallet.Color.Value),
                x.Notes,
                x.IsRecurring,
                x.InstallmentNumber))
            .ToListAsync(cancellationToken);

        // Return transaction models
        return transactions;
    }
}
