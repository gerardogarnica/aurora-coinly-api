namespace Aurora.Coinly.Application.Abstractions.Validations;

internal static class NameRuleExtensions
{
    internal const int MinNameLength = 3;

    internal static IRuleBuilderOptions<T, string> MustBeValidName<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        int maxLength) =>
        ruleBuilder
            .NotEmpty()
            .Must(name => string.IsNullOrWhiteSpace(name) || name.Trim().Length >= MinNameLength)
            .WithMessage($"'{{PropertyName}}' must be at least {MinNameLength} characters long, without counting leading or trailing spaces.")
            .Must(name => string.IsNullOrWhiteSpace(name) || name.Trim().Length <= maxLength)
            .WithMessage($"'{{PropertyName}}' must be {maxLength} characters or fewer, without counting leading or trailing spaces.");
}
