using Aurora.Coinly.Domain.Categories;
using Aurora.Coinly.Domain.Shared;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(Category.MaxNameLength);

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);

        builder.OwnsOne(x => x.Icon, y =>
        {
            y.Property(x => x.Value).HasColumnName("icon").HasMaxLength(Icon.MaxLength);
        });

        builder.OwnsOne(x => x.Color, y =>
        {
            y.Property(x => x.Value).HasColumnName("color").HasMaxLength(Color.MaxLength);
        });

        builder.Property(x => x.Notes).HasMaxLength(Category.MaxNotesLength);

        builder.HasIndex(x => x.UserId);
    }
}
