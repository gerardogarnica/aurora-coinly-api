namespace Aurora.Coinly.Application.Abstractions.Validations;

internal static class IconRuleExtensions
{
    internal static IRuleBuilderOptions<T, string> MustBeValidIcon<T>(this IRuleBuilder<T, string> ruleBuilder) =>
        ruleBuilder
            .NotEmpty()
            .MaximumLength(Icon.MaxLength)
            .Matches(Icon.Pattern);
}
