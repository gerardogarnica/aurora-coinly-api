namespace Aurora.Coinly.Application.Transactions;

// Loads what a command points at by id. Everything is filtered by its owner, and tracked because it ends in a navigation
internal static class TransactionReferenceExtensions
{
    internal static async Task<Result<Subcategory>> GetSubcategoryAsync(
        this ICoinlyDbContext dbContext,
        Guid subcategoryId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        Subcategory? subcategory = await dbContext
            .Subcategories
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == subcategoryId && x.Category.UserId == userId, cancellationToken);

        if (subcategory is not null)
        {
            return subcategory;
        }

        bool isCategory = await dbContext
            .Categories
            .AnyAsync(x => x.Id == subcategoryId && x.UserId == userId, cancellationToken);

        return Result.Fail<Subcategory>(isCategory ? CategoryErrors.SubcategoryRequired : CategoryErrors.SubcategoryNotFound);
    }

    // An id that wasn't given is not an error here: the transaction decides which one it needs
    internal static async Task<Result<PaymentSource>> GetPaymentSourceAsync(
        this ICoinlyDbContext dbContext,
        Guid? paymentMethodId,
        Guid? walletId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        PaymentMethod? paymentMethod = paymentMethodId is null
            ? null
            : await dbContext
                .PaymentMethods
                .Include(x => x.Wallet)
                .SingleOrDefaultAsync(x => x.Id == paymentMethodId && x.UserId == userId, cancellationToken);

        if (paymentMethodId is not null && paymentMethod is null)
        {
            return Result.Fail<PaymentSource>(PaymentMethodErrors.NotFound);
        }

        Wallet? wallet = walletId is null
            ? null
            : await dbContext
                .Wallets
                .SingleOrDefaultAsync(x => x.Id == walletId && x.UserId == userId, cancellationToken);

        if (walletId is not null && wallet is null)
        {
            return Result.Fail<PaymentSource>(WalletErrors.NotFound);
        }

        return new PaymentSource(paymentMethod, wallet);
    }
}

internal sealed record PaymentSource(PaymentMethod? PaymentMethod, Wallet? Wallet);
