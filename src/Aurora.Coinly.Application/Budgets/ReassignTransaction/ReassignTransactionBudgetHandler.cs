namespace Aurora.Coinly.Application.Budgets.ReassignTransaction;

// Leaves the transaction in the budget it belongs to now, or in none. Running it again, or in other order, gives the same result
internal sealed class ReassignTransactionBudgetHandler(
    ICoinlyDbContext dbContext) : ICommandHandler<ReassignTransactionBudgetCommand>
{
    public async Task<Result> Handle(
        ReassignTransactionBudgetCommand command,
        CancellationToken cancellationToken)
    {
        // Get transaction
        Transaction? transaction = await dbContext
            .Transactions
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .SingleOrDefaultAsync(x => x.Id == command.TransactionId, cancellationToken);

        if (transaction is null)
        {
            return Result.Fail(TransactionErrors.NotFound);
        }

        // Get the budgets that count it now and the one of its current category, if it is paid
        Guid categoryId = transaction.Subcategory.CategoryId;
        int? paymentYear = transaction.IsPaid ? transaction.PaymentDate!.Value.Year : null;

        List<Budget> budgets = await dbContext
            .Budgets
            .Include(x => x.Periods)
            .ThenInclude(x => x.Transactions)
            .AsSplitQuery()
            .Where(x =>
                x.UserId == transaction.UserId &&
                ((x.CategoryId == categoryId && x.Year == paymentYear) ||
                x.Periods.Any(p => p.Transactions.Any(t => t.TransactionId == transaction.Id))))
            .ToListAsync(cancellationToken);

        // Take it out of every budget; only the one of its category accepts it
        foreach (Budget budget in budgets)
        {
            budget.RemoveTransaction(transaction.Id);
            budget.AssignTransaction(transaction);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
