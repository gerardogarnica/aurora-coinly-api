using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions;

internal static class TransactionCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);
    public const string Description = "Movement";

    public static Wallet GetWallet(Guid userId, string currencyCode = "USD", decimal initialBalance = 1000m) =>
        PaymentMethodCommandData.GetWallet(userId, initialBalance, currencyCode);

    public static Subcategory GetSubcategory(Guid userId, TransactionType type = TransactionType.Expense) =>
        CategoryCommandData.GetCategory(userId, "Transporte", type, "Combustible").Subcategories.First();

    // A credit expense, still pending
    public static Transaction GetPendingExpense(
        Subcategory subcategory,
        DateOnly transactionDate,
        decimal amount = 10m,
        string currencyCode = "USD") => Transaction.Create(
            subcategory.Category.UserId,
            TransactionType.Expense,
            Description,
            subcategory,
            transactionDate,
            new Money(amount, Currency.FromCode(currencyCode)),
            PaymentMethodCommandData.GetCreditMethod(subcategory.Category.UserId),
            null,
            null,
            UtcNow).Value;

    // Paid on its own date: a credit expense, or an income
    public static Transaction GetPaidTransaction(
        Subcategory subcategory,
        DateOnly paymentDate,
        decimal amount = 10m,
        string currencyCode = "USD") =>
        GetPaidTransaction(subcategory, paymentDate, GetWallet(subcategory.Category.UserId, currencyCode), amount);

    public static Transaction GetPaidTransaction(
        Subcategory subcategory,
        DateOnly paymentDate,
        Wallet wallet,
        decimal amount = 10m)
    {
        if (subcategory.Type is TransactionType.Income)
        {
            return Transaction.Create(
                subcategory.Category.UserId,
                TransactionType.Income,
                Description,
                subcategory,
                paymentDate,
                new Money(amount, wallet.Balance.Currency),
                null,
                wallet,
                null,
                UtcNow).Value;
        }

        Transaction transaction = GetPendingExpense(subcategory, paymentDate, amount, wallet.Balance.Currency.Code);
        transaction.Pay(wallet, paymentDate, UtcNow);

        return transaction;
    }

    public static Transaction GetPlannedTransaction(
        Subcategory subcategory,
        DateOnly expectedDate,
        PaymentMethod? paymentMethod = null,
        Wallet? wallet = null) => Transaction.Plan(
            subcategory.Category.UserId,
            subcategory.Type,
            Description,
            subcategory,
            expectedDate,
            new Money(10m, Currency.Usd),
            paymentMethod,
            wallet,
            null,
            UtcNow).Value;
}
