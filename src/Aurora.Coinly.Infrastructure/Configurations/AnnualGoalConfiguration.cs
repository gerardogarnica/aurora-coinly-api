using Aurora.Coinly.Domain.AnnualGoals;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class AnnualGoalConfiguration : IEntityTypeConfiguration<AnnualGoal>
{
    public void Configure(EntityTypeBuilder<AnnualGoal> builder)
    {
        builder.ConfigureRecurringAmount("annual_goals", "annual_goal_amounts", "AnnualGoalId");

        builder.OwnsOne(x => x.SpentBefore, y =>
        {
            y.Property(x => x.Amount)
                .HasColumnName("spent_before")
                .HasMoneyColumnType();

            y.Property(x => x.Currency)
                .HasConversion(x => x.Code, code => Currency.FromCode(code))
                .HasMaxLength(3);
        });

        builder.Navigation(x => x.SpentBefore).IsRequired();

        builder
            .HasOne(x => x.Subcategory)
            .WithMany()
            .HasForeignKey(x => x.SubcategoryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
