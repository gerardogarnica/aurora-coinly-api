namespace Aurora.Coinly.Application.AnnualGoals.GetList;

internal sealed class GetAnnualGoalListValidator : AbstractValidator<GetAnnualGoalListQuery>
{
    public GetAnnualGoalListValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Year).MustBeNearbyYear(dateTimeService);
    }
}
