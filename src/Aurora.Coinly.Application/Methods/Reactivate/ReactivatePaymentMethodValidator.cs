namespace Aurora.Coinly.Application.Methods.Reactivate;

internal sealed class ReactivatePaymentMethodValidator : AbstractValidator<ReactivatePaymentMethodCommand>
{
    public ReactivatePaymentMethodValidator()
    {
        RuleFor(x => x.WalletId)
            .NotEqual(Guid.Empty)
            .When(x => x.WalletId is not null);
    }
}
