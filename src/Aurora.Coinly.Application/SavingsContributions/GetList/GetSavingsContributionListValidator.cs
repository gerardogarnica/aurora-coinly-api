namespace Aurora.Coinly.Application.SavingsContributions.GetList;

internal sealed class GetSavingsContributionListValidator : AbstractValidator<GetSavingsContributionListQuery>
{
    public GetSavingsContributionListValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Month).MustBeNearbyMonth(dateTimeService);
    }
}
