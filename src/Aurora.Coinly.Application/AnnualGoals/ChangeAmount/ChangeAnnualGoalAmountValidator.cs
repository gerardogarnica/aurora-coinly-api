namespace Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

internal sealed class ChangeAnnualGoalAmountValidator : AbstractValidator<ChangeAnnualGoalAmountCommand>
{
    public ChangeAnnualGoalAmountValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.FromMonth).MustBeNearbyMonth(dateTimeService);
    }
}
