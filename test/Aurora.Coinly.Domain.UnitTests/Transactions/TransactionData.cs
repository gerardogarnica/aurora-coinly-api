using Aurora.Coinly.Domain.UnitTests.Categories;
using Aurora.Coinly.Domain.UnitTests.Users;
using Aurora.Coinly.Domain.UnitTests.Wallets;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Transactions;

internal static class TransactionData
{
    public const string Description = "Description of the transaction";
    public static readonly Money Amount = new(10.0m, Currency.Usd);
    public const string? Notes = "Notes of the category";
    public static readonly DateOnly TransactionDate = new(2026, 3, 10);
    public static readonly DateTime CreatedOnUtc = new(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    public static Transaction GetTransaction(Category category, PaymentMethod paymentMethod) =>
        GetTransaction(category.Subcategories.First(), paymentMethod);

    public static Transaction GetTransaction(Subcategory subcategory, PaymentMethod paymentMethod) =>
        CreateTransaction(subcategory, paymentMethod, DateOnly.FromDateTime(DateTime.UtcNow)).Value;

    // A paid transaction with TransactionDate as its payment date, already applied to the wallet
    public static Transaction GetPaidTransaction(TransactionType type, Wallet wallet)
    {
        Transaction transaction = CreateTransaction(
            CategoryData.GetCategory(type).Subcategories.First(),
            null,
            TransactionDate).Value;

        transaction.Pay(wallet, TransactionDate, CreatedOnUtc);

        return transaction;
    }

    public static Transaction GetPaidExpense(Subcategory subcategory, DateOnly paymentDate, Money? amount = null)
    {
        Money paidAmount = amount ?? Amount;
        Transaction transaction = CreateTransaction(subcategory, null, paymentDate, paidAmount).Value;

        transaction.Pay(WalletData.GetWallet(paidAmount, false), paymentDate, CreatedOnUtc);

        return transaction;
    }

    public static Result<Transaction> CreateTransaction(
        Subcategory subcategory,
        PaymentMethod? paymentMethod,
        DateOnly transactionDate,
        Money? amount = null) => Transaction.Create(
            UserData.GetUser().Id,
            Description,
            subcategory,
            transactionDate,
            transactionDate,
            amount ?? Amount,
            paymentMethod,
            Notes,
            DateTime.UtcNow);
}
