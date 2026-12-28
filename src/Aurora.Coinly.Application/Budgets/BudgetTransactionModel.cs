namespace Aurora.Coinly.Application.Budgets;

public sealed record BudgetTransactionModel(
    Guid TransactionId,
    string Description,
    DateOnly Date,
    decimal Amount);

internal static class BudgetTransactionModelExtensions
{
    internal static BudgetTransactionModel ToModel(
        this BudgetTransaction budgetTransaction,
        IReadOnlyDictionary<Guid, string> descriptions) => new(
        budgetTransaction.TransactionId,
        descriptions[budgetTransaction.TransactionId],
        budgetTransaction.TransactionDate,
        budgetTransaction.Amount.Amount);
}