namespace Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

internal sealed class SetSavingsContributionLastMonthValidator : AbstractValidator<SetSavingsContributionLastMonthCommand>
{
    public SetSavingsContributionLastMonthValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
