namespace Aurora.Coinly.Domain.Categories;

public static class IconErrors
{
    public static readonly BaseError Required = BaseError.Validation(
        "Icon.Required",
        "The icon is required");

    public static readonly BaseError TooLong = BaseError.Validation(
        "Icon.TooLong",
        $"The icon cannot exceed {Icon.MaxLength} characters");

    public static readonly BaseError InvalidFormat = BaseError.Validation(
        "Icon.InvalidFormat",
        "The icon can only contain lowercase letters, digits and single hyphens between them");
}
