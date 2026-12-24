namespace Aurora.Coinly.Application.Abstractions.Validations;

internal static class MoneyRuleExtensions
{
    internal static IRuleBuilderOptions<T, decimal> MustBeNonNegativeAmount<T>(this IRuleBuilder<T, decimal> ruleBuilder) =>
        ruleBuilder
            .GreaterThanOrEqualTo(0)
            .PrecisionScale(Money.Precision, Money.Scale, true);

    internal static IRuleBuilderOptions<T, decimal> MustBePositiveAmount<T>(this IRuleBuilder<T, decimal> ruleBuilder) =>
        ruleBuilder
            .GreaterThan(0)
            .PrecisionScale(Money.Precision, Money.Scale, true);

    internal static IRuleBuilderOptions<T, decimal> MustBeValidSignedAmount<T>(this IRuleBuilder<T, decimal> ruleBuilder) =>
        ruleBuilder.PrecisionScale(Money.Precision, Money.Scale, true);
}
