using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Domain.Categories;

public sealed class Subcategory
{
    public const int MaxNameLength = 100;

    public Guid Id { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Name { get; private set; }
    public bool IsArchived { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public DateTime? ArchivedOnUtc { get; private set; }
    public Category Category { get; private set; } = null!;
    public TransactionType Type => Category.Type;
    public bool IsAvailable => !IsArchived && !Category.IsArchived;

    private Subcategory() { } // EF Core

    private Subcategory(
        Guid id,
        Guid categoryId,
        string name,
        DateTime createdOnUtc)
    {
        Id = id;
        CategoryId = categoryId;
        Name = name;
        IsArchived = false;
        CreatedOnUtc = createdOnUtc;
    }

    internal static Result<Subcategory> Create(Category category, string name, DateTime createdOnUtc)
    {
        BaseError? nameError = ValidateName(name);
        if (nameError is not null)
        {
            return Result.Fail<Subcategory>(nameError);
        }

        return new Subcategory(
            Guid.NewGuid(),
            category.Id,
            name.Trim(),
            createdOnUtc)
        {
            Category = category
        };
    }

    internal static BaseError? ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return CategoryErrors.SubcategoryNameRequired;
        }

        return name.Trim().Length > MaxNameLength ? CategoryErrors.SubcategoryNameTooLong : null;
    }

    internal void Rename(string name, DateTime updatedOnUtc)
    {
        Name = name;
        UpdatedOnUtc = updatedOnUtc;
    }

    internal void MoveTo(Category target, DateTime movedOnUtc)
    {
        CategoryId = target.Id;
        Category = target;
        UpdatedOnUtc = movedOnUtc;
    }

    internal void Archive(DateTime archivedOnUtc)
    {
        IsArchived = true;
        ArchivedOnUtc = archivedOnUtc;
    }

    internal void Reactivate(DateTime updatedOnUtc)
    {
        IsArchived = false;
        ArchivedOnUtc = null;
        UpdatedOnUtc = updatedOnUtc;
    }
}
