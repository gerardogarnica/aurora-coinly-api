using Aurora.Coinly.Domain.Methods;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.ToTable("payment_methods");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(PaymentMethod.MaxNameLength);

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);

        // Optional: only credit methods have it. EF reads it as null when its columns are null
        builder.OwnsOne(x => x.BillingCycle, y =>
        {
            y.Property(x => x.StatementCutoffDay).HasColumnName("statement_cutoff_day");
            y.Property(x => x.SuggestedPaymentDay).HasColumnName("suggested_payment_day");
        });

        builder.Property(x => x.Notes).HasMaxLength(PaymentMethod.MaxNotesLength);

        builder
            .HasOne(x => x.Wallet)
            .WithMany(x => x.Methods)
            .HasForeignKey(x => x.WalletId)
            .IsRequired(false);

        builder.HasIndex(x => x.UserId);
    }
}