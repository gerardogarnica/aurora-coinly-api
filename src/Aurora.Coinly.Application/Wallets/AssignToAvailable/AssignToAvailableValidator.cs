namespace Aurora.Coinly.Application.Wallets.AssignToAvailable;

internal sealed class AssignToAvailableValidator : AbstractValidator<AssignToAvailableCommand>
{
    public AssignToAvailableValidator()
    {
        RuleFor(x => x.Amount)
            .MustBePositiveAmount();
    }
}
