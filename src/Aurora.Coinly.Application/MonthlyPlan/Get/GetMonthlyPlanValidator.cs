namespace Aurora.Coinly.Application.MonthlyPlan.Get;

internal sealed class GetMonthlyPlanValidator : AbstractValidator<GetMonthlyPlanQuery>
{
    public GetMonthlyPlanValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Month).MustBeNearbyMonth(dateTimeService);
    }
}
