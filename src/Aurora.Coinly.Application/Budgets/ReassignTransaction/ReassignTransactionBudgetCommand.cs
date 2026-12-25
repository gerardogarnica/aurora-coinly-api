namespace Aurora.Coinly.Application.Budgets.ReassignTransaction;

public sealed record ReassignTransactionBudgetCommand(Guid TransactionId) : ICommand;
