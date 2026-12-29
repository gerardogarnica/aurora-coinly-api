using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Domain.Categories;

public sealed class Subcategory
{
    public const int MaxNameLength = 100;

    public Guid Id { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Name { get; private set; }
    public BudgetType? BudgetType { get; private set; }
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
        BudgetType? budgetType,
        DateTime createdOnUtc)
    {
        Id = id;
        CategoryId = categoryId;
        Name = name;
        BudgetType = budgetType;
        IsArchived = false;
        CreatedOnUtc = createdOnUtc;
    }

    internal static Result<Subcategory> Create(
        Category category,
        string name,
        BudgetType? budgetType,
        DateTime createdOnUtc)
    {
        BaseError? error = ValidateName(name) ?? ValidateBudgetType(category.Type, budgetType);
        if (error is not null)
        {
            return Result.Fail<Subcategory>(error);
        }

        return new Subcategory(
            Guid.NewGuid(),
            category.Id,
            name.Trim(),
            budgetType,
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

    // Mandatory, so no expense is left out of the plan without the person noticing
    internal static BaseError? ValidateBudgetType(TransactionType type, BudgetType? budgetType)
    {
        if (type is TransactionType.Income)
        {
            return budgetType is null ? null : CategoryErrors.BudgetTypeNotAllowed;
        }

        return budgetType is null ? CategoryErrors.BudgetTypeRequired : null;
    }

    internal BaseError? ValidateAvailability()
    {
        if (Category.IsArchived)
        {
            return CategoryErrors.IsArchived;
        }

        return IsArchived ? CategoryErrors.SubcategoryIsArchived : null;
    }

    internal void Update(string name, BudgetType? budgetType, DateTime updatedOnUtc)
    {
        Name = name;
        BudgetType = budgetType;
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
