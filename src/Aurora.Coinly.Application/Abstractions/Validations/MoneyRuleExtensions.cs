namespace Aurora.Coinly.Application.Abstractions.Validations;

internal static class MoneyRuleExtensions
{
    // Matches the numeric(9, 2) columns that store every Money amount.
    internal const int Precision = 9;
    internal const int Scale = 2;

    internal static IRuleBuilderOptions<T, decimal> MustBeNonNegativeAmount<T>(this IRuleBuilder<T, decimal> ruleBuilder) =>
        ruleBuilder
            .GreaterThanOrEqualTo(0)
            .PrecisionScale(Precision, Scale, true);

    internal static IRuleBuilderOptions<T, decimal> MustBePositiveAmount<T>(this IRuleBuilder<T, decimal> ruleBuilder) =>
        ruleBuilder
            .GreaterThan(0)
            .PrecisionScale(Precision, Scale, true);
}
