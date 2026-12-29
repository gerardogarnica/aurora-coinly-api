namespace Aurora.Coinly.Domain.Categories;

public static class CategoryErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "Category.NotFound",
        "The category with the specified identifier was not found");

    public static readonly BaseError SubcategoryNotFound = BaseError.NotFound(
        "Category.SubcategoryNotFound",
        "The subcategory with the specified identifier was not found");

    public static readonly BaseError NameAlreadyExists = BaseError.Conflict(
        "Category.NameAlreadyExists",
        "A category of the same type with this name already exists");

    public static readonly BaseError SubcategoryNameAlreadyExists = BaseError.Conflict(
        "Category.SubcategoryNameAlreadyExists",
        "A subcategory with this name already exists in the category");

    public static readonly BaseError NameRequired = BaseError.Validation(
        "Category.NameRequired",
        "The category name is required");

    public static readonly BaseError NameTooLong = BaseError.Validation(
        "Category.NameTooLong",
        "The category name exceeds the maximum length");

    public static readonly BaseError SubcategoryNameRequired = BaseError.Validation(
        "Category.SubcategoryNameRequired",
        "The subcategory name is required");

    public static readonly BaseError SubcategoryNameTooLong = BaseError.Validation(
        "Category.SubcategoryNameTooLong",
        "The subcategory name exceeds the maximum length");

    public static readonly BaseError InvalidType = BaseError.Validation(
        "Category.InvalidType",
        "The subcategory type does not match the transaction type");

    public static readonly BaseError IsArchived = BaseError.Validation(
        "Category.IsArchived",
        "The category is archived");

    public static readonly BaseError IsNotArchived = BaseError.Validation(
        "Category.IsNotArchived",
        "The category is not archived");

    public static readonly BaseError SubcategoryIsArchived = BaseError.Validation(
        "Category.SubcategoryIsArchived",
        "The subcategory is archived");

    public static readonly BaseError SubcategoryIsNotArchived = BaseError.Validation(
        "Category.SubcategoryIsNotArchived",
        "The subcategory is not archived");

    public static readonly BaseError SubcategoryRequired = BaseError.Validation(
        "Category.SubcategoryRequired",
        "Transactions are registered in a subcategory, not in a category");

    public static readonly BaseError BudgetTypeRequired = BaseError.Validation(
        "Category.BudgetTypeRequired",
        "An expense subcategory requires a budget type");

    public static readonly BaseError BudgetTypeNotAllowed = BaseError.Validation(
        "Category.BudgetTypeNotAllowed",
        "Only an expense subcategory can have a budget type");

    public static readonly BaseError TypeMismatch = BaseError.Validation(
        "Category.TypeMismatch",
        "A subcategory can only be moved to a category of the same type");

    public static readonly BaseError SameCategory = BaseError.Validation(
        "Category.SameCategory",
        "The subcategory already belongs to the target category");

    public static readonly BaseError CatalogRequiresNoCategories = BaseError.Conflict(
        "Category.CatalogRequiresNoCategories",
        "The starter catalog can only be loaded when you have no categories.");
}
