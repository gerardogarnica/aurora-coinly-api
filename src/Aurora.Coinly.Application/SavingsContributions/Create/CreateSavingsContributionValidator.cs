namespace Aurora.Coinly.Application.SavingsContributions.Create;

internal sealed class CreateSavingsContributionValidator : AbstractValidator<CreateSavingsContributionCommand>
{
    public CreateSavingsContributionValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.WalletId).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.StartMonth).MustBeNearbyMonth(dateTimeService);

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
