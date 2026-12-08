using Aurora.Coinly.Domain.Budgets;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class BudgetTransactionConfiguration : IEntityTypeConfiguration<BudgetTransaction>
{
    public void Configure(EntityTypeBuilder<BudgetTransaction> builder)
    {
        builder.ToTable("budget_transactions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Description).HasMaxLength(100);

        builder.OwnsOne(x => x.Amount, y =>
        {
            y.Property(x => x.Amount).HasMoneyColumnType();
            y.Property(x => x.Currency)
                .HasConversion(x => x.Code, code => Currency.FromCode(code))
                .HasMaxLength(3);
        });

        builder
            .HasOne<BudgetPeriod>()
            .WithMany(x => x.Transactions)
            .HasForeignKey(x => x.BudgetPeriodId)
            .IsRequired();
    }
}
