namespace Aurora.Coinly.Application.Wallets.AssignToAvailable;

internal sealed class AssignToAvailableValidator : AbstractValidator<AssignToAvailableCommand>
{
    public AssignToAvailableValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .PrecisionScale(9, 2, true);
    }
}
