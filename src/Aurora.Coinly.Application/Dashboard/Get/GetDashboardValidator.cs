namespace Aurora.Coinly.Application.Dashboard.Get;

internal sealed class GetDashboardValidator : AbstractValidator<GetDashboardQuery>
{
    public GetDashboardValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Today).MustBeLocalToday(dateTimeService);
    }
}
