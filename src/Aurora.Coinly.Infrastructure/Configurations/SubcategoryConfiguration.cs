using Aurora.Coinly.Domain.Categories;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class SubcategoryConfiguration : IEntityTypeConfiguration<Subcategory>
{
    public void Configure(EntityTypeBuilder<Subcategory> builder)
    {
        builder.ToTable("subcategories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(Subcategory.MaxNameLength);

        // Optional: income subcategories don't have it
        builder.Property(x => x.BudgetType).HasConversion<string>().HasMaxLength(40);

        builder.Ignore(x => x.Type);
        builder.Ignore(x => x.IsAvailable);

        builder
            .HasOne(x => x.Category)
            .WithMany(x => x.Subcategories)
            .HasForeignKey(x => x.CategoryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
