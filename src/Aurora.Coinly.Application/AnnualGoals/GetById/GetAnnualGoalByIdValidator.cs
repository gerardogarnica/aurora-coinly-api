namespace Aurora.Coinly.Application.AnnualGoals.GetById;

internal sealed class GetAnnualGoalByIdValidator : AbstractValidator<GetAnnualGoalByIdQuery>
{
    public GetAnnualGoalByIdValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Year).MustBeNearbyYear(dateTimeService);
    }
}
