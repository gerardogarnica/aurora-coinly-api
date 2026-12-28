namespace Aurora.Coinly.Application.AnnualGoals.Create;

internal sealed class CreateAnnualGoalValidator : AbstractValidator<CreateAnnualGoalCommand>
{
    public CreateAnnualGoalValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.StartMonth).MustBeNearbyMonth(dateTimeService);
    }
}
