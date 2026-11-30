using Aurora.Coinly.Domain.Summary;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class MonthlySummaryConfiguration : IEntityTypeConfiguration<MonthlySummary>
{
    public void Configure(EntityTypeBuilder<MonthlySummary> builder)
    {
        builder.ToTable("monthly_summaries");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.CurrencyCode).HasMaxLength(3);
        builder.Property(x => x.TotalIncome).HasMoneyColumnType();
        builder.Property(x => x.TotalExpense).HasMoneyColumnType();
        builder.Property(x => x.Savings).HasMoneyColumnType();

        builder.Ignore(x => x.Balance);
    }
}
