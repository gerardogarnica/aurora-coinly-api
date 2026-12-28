using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Description).HasMaxLength(Transaction.MaxDescriptionLength);

        builder.OwnsOne(x => x.Amount, y =>
        {
            y.Property(x => x.Amount)
                .HasColumnName("amount")
                .HasMoneyColumnType();

            y.Property(x => x.Currency)
                .HasConversion(x => x.Code, code => Currency.FromCode(code))
                .HasMaxLength(3);
        });

        builder.Property(x => x.Notes).HasMaxLength(Transaction.MaxNotesLength);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);

        builder.Ignore(x => x.Type);
        builder.Ignore(x => x.IsPaid);

        builder.HasIndex(x => new { x.UserId, x.TransactionDate });

        // The monthly summary adds up what a user paid in a month
        builder.HasIndex(x => new { x.UserId, x.PaymentDate });

        builder
            .HasOne(x => x.Subcategory)
            .WithMany()
            .HasForeignKey(x => x.SubcategoryId)
            .IsRequired();

        builder
            .HasOne(x => x.PaymentMethod)
            .WithMany()
            .HasForeignKey(x => x.PaymentMethodId)
            .IsRequired(false);

        builder
            .HasOne(x => x.Wallet)
            .WithMany()
            .HasForeignKey(x => x.WalletId)
            .IsRequired(false);
    }
}
