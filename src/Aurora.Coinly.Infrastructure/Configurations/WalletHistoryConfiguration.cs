using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class WalletHistoryConfiguration : IEntityTypeConfiguration<WalletHistory>
{
    public void Configure(EntityTypeBuilder<WalletHistory> builder)
    {
        builder.ToTable("wallet_history");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);

        builder.Property(x => x.Description).HasMaxLength(WalletHistory.MaxDescriptionLength);

        builder.OwnsOne(x => x.Amount, y =>
        {
            y.Property(x => x.Amount)
                .HasColumnName("amount")
                .HasMoneyColumnType();

            y.Property(x => x.Currency)
                .HasConversion(x => x.Code, code => Currency.FromCode(code))
                .HasMaxLength(3);
        });

        builder
            .HasOne<Wallet>()
            .WithMany(x => x.Operations)
            .HasForeignKey(x => x.WalletId)
            .IsRequired();

        // Optional: only transfers have it. It is read to show the current name of the other wallet
        builder
            .HasOne(x => x.CounterpartWallet)
            .WithMany()
            .HasForeignKey(x => x.CounterpartWalletId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
