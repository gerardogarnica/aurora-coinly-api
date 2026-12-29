namespace Aurora.Coinly.Infrastructure.Configurations;

internal static class RecurringAmountConfigurationExtensions
{
    // RecurringAmount is not mapped: for EF, each entity that inherits it has its own tables
    internal static void ConfigureRecurringAmount<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        string tableName,
        string amountsTableName,
        string ownerKeyName) where TEntity : RecurringAmount
    {
        builder.ToTable(tableName);

        builder.HasKey(x => x.Id);

        // Read from its amounts
        builder.Ignore(x => x.Currency);

        builder.HasIndex(x => x.UserId);

        builder.OwnsMany(x => x.Amounts, version =>
        {
            version.ToTable(amountsTableName);

            version.WithOwner().HasForeignKey(ownerKeyName);

            // Named here because the snake_case convention skips it when the owner has another owned type
            version.HasKey(x => x.Id).HasName($"pk_{amountsTableName}");

            version.HasIndex(ownerKeyName, nameof(AmountVersion.FromMonth)).IsUnique();

            version.OwnsOne(x => x.Amount, y =>
            {
                y.Property(x => x.Amount)
                    .HasColumnName("amount")
                    .HasMoneyColumnType();

                y.Property(x => x.Currency)
                    .HasConversion(x => x.Code, code => Currency.FromCode(code))
                    .HasMaxLength(3);
            });

            version.Navigation(x => x.Amount).IsRequired();
        });

        builder.Navigation(x => x.Amounts)
            .HasField("_amounts")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
