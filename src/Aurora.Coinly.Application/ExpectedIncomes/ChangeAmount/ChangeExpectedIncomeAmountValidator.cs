namespace Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

internal sealed class ChangeExpectedIncomeAmountValidator : AbstractValidator<ChangeExpectedIncomeAmountCommand>
{
    public ChangeExpectedIncomeAmountValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.FromMonth).MustBeNearbyMonth(dateTimeService);
    }
}
