using Aurora.Coinly.Domain.Methods;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.ToTable("payment_methods");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(PaymentMethod.MaxNameLength);

        builder.Property(x => x.Notes).HasMaxLength(PaymentMethod.MaxNotesLength);

        builder
            .HasOne(x => x.Wallet)
            .WithMany(x => x.Methods)
            .HasForeignKey(x => x.WalletId)
            .IsRequired();
    }
}