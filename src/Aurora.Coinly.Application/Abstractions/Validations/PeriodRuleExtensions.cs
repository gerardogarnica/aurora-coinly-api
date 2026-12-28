namespace Aurora.Coinly.Application.Abstractions.Validations;

// A person plans or looks up months and years near today. The service is read on every call,
// because a validator can outlive the year in which it was built
internal static class PeriodRuleExtensions
{
    internal const int MaxYearsFromCurrent = 5;

    private static readonly string Message =
        $"'{{PropertyName}}' must be within {MaxYearsFromCurrent} years of the current one.";

    internal static IRuleBuilderOptions<T, int> MustBeNearbyYear<T>(
        this IRuleBuilder<T, int> ruleBuilder,
        IDateTimeService dateTimeService) =>
        ruleBuilder
            .Must(year => IsNearby(year, dateTimeService))
            .WithMessage(Message);

    internal static IRuleBuilderOptions<T, DateOnly> MustBeNearbyMonth<T>(
        this IRuleBuilder<T, DateOnly> ruleBuilder,
        IDateTimeService dateTimeService) =>
        ruleBuilder
            .Must(month => IsNearby(month.Year, dateTimeService))
            .WithMessage(Message);

    internal static IRuleBuilderOptions<T, DateOnly?> MustBeNearbyMonth<T>(
        this IRuleBuilder<T, DateOnly?> ruleBuilder,
        IDateTimeService dateTimeService) =>
        ruleBuilder
            .Must(month => month is null || IsNearby(month.Value.Year, dateTimeService))
            .WithMessage(Message);

    private static bool IsNearby(int year, IDateTimeService dateTimeService) =>
        Math.Abs(year - dateTimeService.Today.Year) <= MaxYearsFromCurrent;
}
