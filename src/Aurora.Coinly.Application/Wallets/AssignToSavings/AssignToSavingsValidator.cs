namespace Aurora.Coinly.Application.Wallets.AssignToSavings;

internal sealed class AssignToSavingsValidator : AbstractValidator<AssignToSavingsCommand>
{
    public AssignToSavingsValidator()
    {
        RuleFor(x => x.Amount)
            .MustBePositiveAmount();
    }
}
