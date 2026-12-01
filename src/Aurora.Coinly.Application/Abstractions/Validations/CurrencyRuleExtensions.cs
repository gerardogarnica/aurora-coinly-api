namespace Aurora.Coinly.Application.Abstractions.Validations;

internal static class CurrencyRuleExtensions
{
    internal static IRuleBuilderOptions<T, string> MustBeValidCurrencyCode<T>(this IRuleBuilder<T, string> ruleBuilder) =>
        ruleBuilder
            .NotEmpty()
            .Must(code => Currency.All.Contains(Currency.FromCode(code)))
            .WithMessage("'{PropertyName}' is not a valid currency code.");
}
