using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Domain.Categories;

public sealed class Category : BaseEntity
{
    public const int MaxNameLength = 100;
    public const int MaxNotesLength = 1000;

    private readonly List<Subcategory> _subcategories = [];

    public Guid UserId { get; private set; }
    public string Name { get; private set; }
    public TransactionType Type { get; private set; }
    public Icon Icon { get; private set; }
    public Color Color { get; private set; }
    public string? Notes { get; private set; }
    public bool IsArchived { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public DateTime? ArchivedOnUtc { get; private set; }

    public IReadOnlyCollection<Subcategory> Subcategories => _subcategories.AsReadOnly();

    private Category() : base(Guid.Empty) { } // EF Core

    private Category(
        Guid id,
        Guid userId,
        string name,
        TransactionType type,
        Icon icon,
        Color color,
        string? notes,
        DateTime createdOnUtc) : base(id)
    {
        UserId = userId;
        Name = name;
        Type = type;
        Icon = icon;
        Color = color;
        Notes = notes;
        IsArchived = false;
        CreatedOnUtc = createdOnUtc;
    }

    public static Result<Category> Create(
        Guid userId,
        string name,
        TransactionType type,
        Icon icon,
        Color color,
        string? notes,
        IReadOnlyCollection<(string Name, BudgetType? BudgetType)> subcategories,
        DateTime createdOnUtc)
    {
        BaseError? nameError = ValidateName(name);
        if (nameError is not null)
        {
            return Result.Fail<Category>(nameError);
        }

        var category = new Category(
            Guid.NewGuid(),
            userId,
            name.Trim(),
            type,
            icon,
            color,
            notes,
            createdOnUtc);

        foreach ((string subcategoryName, BudgetType? budgetType) in subcategories)
        {
            Result<Subcategory> result = category.AppendSubcategory(subcategoryName, budgetType, createdOnUtc);
            if (!result.IsSuccessful)
            {
                return Result.Fail<Category>(result.Error);
            }
        }

        return category;
    }

    public Result<Category> Update(
        string name,
        Icon icon,
        Color color,
        string? notes,
        DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsArchived);
        }

        BaseError? nameError = ValidateName(name);
        if (nameError is not null)
        {
            return Result.Fail<Category>(nameError);
        }

        Name = name.Trim();
        Icon = icon;
        Color = color;
        Notes = notes;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<Subcategory> AddSubcategory(string name, BudgetType? budgetType, DateTime createdOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<Subcategory>(CategoryErrors.IsArchived);
        }

        Result<Subcategory> result = AppendSubcategory(name, budgetType, createdOnUtc);
        if (result.IsSuccessful)
        {
            UpdatedOnUtc = createdOnUtc;
        }

        return result;
    }

    public Result<Category> UpdateSubcategory(
        Guid subcategoryId,
        string name,
        BudgetType? budgetType,
        DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsArchived);
        }

        Subcategory? subcategory = FindSubcategory(subcategoryId);
        if (subcategory is null)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNotFound);
        }

        if (subcategory.IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryIsArchived);
        }

        BaseError? error = Subcategory.ValidateName(name) ?? Subcategory.ValidateBudgetType(Type, budgetType);
        if (error is not null)
        {
            return Result.Fail<Category>(error);
        }

        string trimmedName = name.Trim();
        if (HasSubcategoryNamed(trimmedName, subcategory.Id))
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNameAlreadyExists);
        }

        subcategory.Update(trimmedName, budgetType, updatedOnUtc);
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<Category> MoveSubcategory(Guid subcategoryId, Category target, DateTime movedOnUtc)
    {
        if (target.Id == Id)
        {
            return Result.Fail<Category>(CategoryErrors.SameCategory);
        }

        if (target.Type != Type)
        {
            return Result.Fail<Category>(CategoryErrors.TypeMismatch);
        }

        if (IsArchived || target.IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsArchived);
        }

        Subcategory? subcategory = FindSubcategory(subcategoryId);
        if (subcategory is null)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNotFound);
        }

        if (subcategory.IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryIsArchived);
        }

        if (target.HasSubcategoryNamed(subcategory.Name, null))
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNameAlreadyExists);
        }

        _subcategories.Remove(subcategory);
        subcategory.MoveTo(target, movedOnUtc);
        target._subcategories.Add(subcategory);

        UpdatedOnUtc = movedOnUtc;
        target.UpdatedOnUtc = movedOnUtc;

        return this;
    }

    public Result<Category> Archive(DateTime archivedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsArchived);
        }

        IsArchived = true;
        ArchivedOnUtc = archivedOnUtc;
        UpdatedOnUtc = archivedOnUtc;

        return this;
    }

    public Result<Category> Reactivate(DateTime updatedOnUtc)
    {
        if (!IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsNotArchived);
        }

        IsArchived = false;
        ArchivedOnUtc = null;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<Category> ArchiveSubcategory(Guid subcategoryId, DateTime archivedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsArchived);
        }

        Subcategory? subcategory = FindSubcategory(subcategoryId);
        if (subcategory is null)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNotFound);
        }

        if (subcategory.IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryIsArchived);
        }

        subcategory.Archive(archivedOnUtc);
        UpdatedOnUtc = archivedOnUtc;

        return this;
    }

    public Result<Category> ReactivateSubcategory(Guid subcategoryId, DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsArchived);
        }

        Subcategory? subcategory = FindSubcategory(subcategoryId);
        if (subcategory is null)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNotFound);
        }

        if (!subcategory.IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryIsNotArchived);
        }

        subcategory.Reactivate(updatedOnUtc);
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    private static BaseError? ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return CategoryErrors.NameRequired;
        }

        return name.Trim().Length > MaxNameLength ? CategoryErrors.NameTooLong : null;
    }

    private Result<Subcategory> AppendSubcategory(string name, BudgetType? budgetType, DateTime createdOnUtc)
    {
        Result<Subcategory> result = Subcategory.Create(this, name, budgetType, createdOnUtc);
        if (!result.IsSuccessful)
        {
            return result;
        }

        if (HasSubcategoryNamed(result.Value.Name, null))
        {
            return Result.Fail<Subcategory>(CategoryErrors.SubcategoryNameAlreadyExists);
        }

        _subcategories.Add(result.Value);

        return result;
    }

    private Subcategory? FindSubcategory(Guid subcategoryId) =>
        _subcategories.Find(x => x.Id == subcategoryId);

    private bool HasSubcategoryNamed(string name, Guid? excludedSubcategoryId) =>
        _subcategories.Exists(x =>
            x.Id != excludedSubcategoryId &&
            string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
}
