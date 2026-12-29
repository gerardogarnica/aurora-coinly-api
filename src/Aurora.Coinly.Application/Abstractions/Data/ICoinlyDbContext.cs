namespace Aurora.Coinly.Application.Abstractions.Data;

public interface ICoinlyDbContext : IAsyncDisposable
{
    DbSet<AnnualGoal> AnnualGoals { get; }
    DbSet<Budget> Budgets { get; }
    DbSet<Category> Categories { get; }
    DbSet<Subcategory> Subcategories { get; }
    DbSet<ExpectedIncome> ExpectedIncomes { get; }
    DbSet<MonthlySummary> MonthlySummaries { get; }
    DbSet<PaymentMethod> PaymentMethods { get; }
    DbSet<SavingsContribution> SavingsContributions { get; }
    DbSet<Transaction> Transactions { get; }
    DbSet<User> Users { get; }
    DbSet<UserToken> UserTokens { get; }
    DbSet<Wallet> Wallets { get; }
    DbSet<WalletHistory> WalletHistories { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
