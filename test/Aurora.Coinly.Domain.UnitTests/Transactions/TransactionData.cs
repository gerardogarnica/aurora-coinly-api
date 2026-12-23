using Aurora.Coinly.Domain.UnitTests.Users;

namespace Aurora.Coinly.Domain.UnitTests.Transactions;

internal static class TransactionData
{
    public const string Description = "Description of the transaction";
    public static readonly Money Amount = new(10.0m, Currency.Usd);
    public const string? Notes = "Notes of the category";

    public static Transaction GetTransaction(Category category, PaymentMethod paymentMethod) =>
        GetTransaction(category.Subcategories.First(), paymentMethod);

    public static Transaction GetTransaction(Subcategory subcategory, PaymentMethod paymentMethod) =>
        CreateTransaction(subcategory, paymentMethod, DateOnly.FromDateTime(DateTime.UtcNow)).Value;

    public static Result<Transaction> CreateTransaction(
        Subcategory subcategory,
        PaymentMethod? paymentMethod,
        DateOnly transactionDate) => Transaction.Create(
            UserData.GetUser().Id,
            Description,
            subcategory,
            transactionDate,
            transactionDate,
            Amount,
            paymentMethod,
            Notes,
            DateTime.UtcNow);
}
