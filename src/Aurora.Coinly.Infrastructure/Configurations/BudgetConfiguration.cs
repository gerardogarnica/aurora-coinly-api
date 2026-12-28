using Aurora.Coinly.Domain.Budgets;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class BudgetConfiguration : IEntityTypeConfiguration<Budget>
{
    public void Configure(EntityTypeBuilder<Budget> builder)
    {
        builder.ConfigureRecurringAmount("budgets", "budget_amounts", "BudgetId");

        // Read from its subcategory
        builder.Ignore(x => x.Type);

        builder
            .HasOne(x => x.Subcategory)
            .WithMany()
            .HasForeignKey(x => x.SubcategoryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
