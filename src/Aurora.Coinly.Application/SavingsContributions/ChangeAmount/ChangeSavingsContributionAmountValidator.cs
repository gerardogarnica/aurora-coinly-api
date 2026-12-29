namespace Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

internal sealed class ChangeSavingsContributionAmountValidator : AbstractValidator<ChangeSavingsContributionAmountCommand>
{
    public ChangeSavingsContributionAmountValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.FromMonth).MustBeNearbyMonth(dateTimeService);
    }
}
