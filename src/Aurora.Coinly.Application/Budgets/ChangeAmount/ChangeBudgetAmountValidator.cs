namespace Aurora.Coinly.Application.Budgets.ChangeAmount;

internal sealed class ChangeBudgetAmountValidator : AbstractValidator<ChangeBudgetAmountCommand>
{
    public ChangeBudgetAmountValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.FromMonth).MustBeNearbyMonth(dateTimeService);
    }
}
