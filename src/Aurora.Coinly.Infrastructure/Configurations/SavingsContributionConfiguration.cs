using Aurora.Coinly.Domain.SavingsContributions;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class SavingsContributionConfiguration : IEntityTypeConfiguration<SavingsContribution>
{
    public void Configure(EntityTypeBuilder<SavingsContribution> builder)
    {
        builder.ConfigureRecurringAmount(
            "savings_contributions",
            "savings_contribution_amounts",
            "SavingsContributionId");

        builder
            .HasOne(x => x.Wallet)
            .WithMany()
            .HasForeignKey(x => x.WalletId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
