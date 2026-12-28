using Aurora.Coinly.Domain.ExpectedIncomes;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class ExpectedIncomeConfiguration : IEntityTypeConfiguration<ExpectedIncome>
{
    public void Configure(EntityTypeBuilder<ExpectedIncome> builder) =>
        builder.ConfigureRecurringAmount("expected_incomes", "expected_income_amounts", "ExpectedIncomeId");
}
