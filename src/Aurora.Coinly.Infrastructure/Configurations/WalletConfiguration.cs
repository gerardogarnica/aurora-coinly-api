using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("wallets");

        builder.HasKey(x => x.Id);

        builder.HasXminConcurrencyToken();

        builder.Property(x => x.Name).HasMaxLength(Wallet.MaxNameLength);

        builder.OwnsOne(x => x.Balance, y =>
        {
            y.Property(x => x.Amount)
                .HasColumnName("balance")
                .HasMoneyColumnType();

            y.Property(x => x.Currency)
                .HasConversion(x => x.Code, code => Currency.FromCode(code))
                .HasMaxLength(3);
        });

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);

        // Optional: only savings wallets have it
        builder.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(40);

        builder.OwnsOne(x => x.Icon, y =>
        {
            y.Property(x => x.Value).HasColumnName("icon").HasMaxLength(Icon.MaxLength);
        });

        builder.OwnsOne(x => x.Color, y =>
        {
            y.Property(x => x.Value).HasColumnName("color").HasMaxLength(Color.MaxLength);
        });

        builder.Property(x => x.Notes).HasMaxLength(Wallet.MaxNotesLength);

        builder.HasIndex(x => x.UserId);
    }
}
