namespace Aurora.Coinly.Application.Abstractions.Validations;

internal static class LocalDateRuleExtensions
{
    // Today is in UTC, so the person's local day can be yesterday or tomorrow. Without a date, the handler uses UTC
    internal static IRuleBuilderOptions<T, DateOnly?> MustBeLocalToday<T>(
        this IRuleBuilder<T, DateOnly?> ruleBuilder,
        IDateTimeService dateTimeService) =>
        ruleBuilder
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today.AddDays(1));
}
