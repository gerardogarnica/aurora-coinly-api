namespace Aurora.Coinly.Application.ExpectedIncomes.Discard;

internal sealed class DiscardExpectedIncomeValidator : AbstractValidator<DiscardExpectedIncomeCommand>
{
    public DiscardExpectedIncomeValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
