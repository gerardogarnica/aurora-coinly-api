namespace Aurora.Coinly.Application.Categories.ArchiveSubcategory;

public sealed record ArchiveSubcategoryCommand(
    Guid CategoryId,
    Guid SubcategoryId) : ICommand;
