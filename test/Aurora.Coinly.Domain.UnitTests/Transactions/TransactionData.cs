using Aurora.Coinly.Domain.UnitTests.Categories;
using Aurora.Coinly.Domain.UnitTests.Methods;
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
    public static readonly DateOnly ExpectedDate = new(2026, 4, 1);
    public static readonly DateTime CreatedOnUtc = new(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    public static Transaction GetTransaction(Category category, PaymentMethod paymentMethod) =>
        GetTransaction(category.Subcategories.First(), paymentMethod);

    public static Transaction GetTransaction(Subcategory subcategory, PaymentMethod paymentMethod) =>
        CreateTransaction(subcategory, paymentMethod, null).Value;

    public static Transaction GetPaidTransaction(TransactionType type, Wallet wallet) =>
        GetPaidTransaction(CategoryData.GetCategory(type).Subcategories.First(), wallet);

    // An income, or a credit expense already paid, applied to the wallet
    public static Transaction GetPaidTransaction(
        Subcategory subcategory,
        Wallet wallet,
        DateOnly? paymentDate = null,
        Money? amount = null)
    {
        DateOnly date = paymentDate ?? TransactionDate;

        if (subcategory.Type is TransactionType.Income)
        {
            return CreateTransaction(subcategory, null, wallet, date, amount).Value;
        }

        Transaction transaction = CreateTransaction(
            subcategory,
            PaymentMethodData.GetPaymentMethod(),
            null,
            date,
            amount).Value;

        transaction.Pay(wallet, date, CreatedOnUtc);

        return transaction;
    }

    public static Transaction GetPaidExpense(Subcategory subcategory, DateOnly paymentDate, Money? amount = null) =>
        GetPaidTransaction(subcategory, WalletData.GetWallet(amount ?? Amount, false), paymentDate, amount);

    public static Result<Transaction> CreateTransaction(
        Subcategory subcategory,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        DateOnly? transactionDate = null,
        Money? amount = null) => Transaction.Create(
            UserData.GetUser().Id,
            subcategory.Type,
            Description,
            subcategory,
            transactionDate ?? TransactionDate,
            amount ?? Amount,
            paymentMethod,
            wallet,
            Notes,
            CreatedOnUtc);

    public static Result<Transaction> PlanTransaction(
        Subcategory subcategory,
        PaymentMethod? paymentMethod,
        Wallet? wallet) => Transaction.Plan(
            UserData.GetUser().Id,
            subcategory.Type,
            Description,
            subcategory,
            ExpectedDate,
            Amount,
            paymentMethod,
            wallet,
            Notes,
            CreatedOnUtc);
}
