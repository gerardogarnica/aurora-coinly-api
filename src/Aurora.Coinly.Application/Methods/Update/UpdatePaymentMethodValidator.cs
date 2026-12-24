namespace Aurora.Coinly.Application.Methods.Update;

internal sealed class UpdatePaymentMethodValidator : AbstractValidator<UpdatePaymentMethodCommand>
{
    public UpdatePaymentMethodValidator()
    {
        RuleFor(x => x.Name).MustBeValidName(PaymentMethod.MaxNameLength);

        RuleFor(x => x.WalletId)
            .NotEqual(Guid.Empty)
            .When(x => x.WalletId is not null);

        RuleFor(x => x.StatementCutoffDay)
            .InclusiveBetween(BillingCycle.MinDay, BillingCycle.MaxDay);

        RuleFor(x => x.StatementCutoffDay)
            .NotNull()
            .When(x => x.SuggestedPaymentDay is not null);

        RuleFor(x => x.SuggestedPaymentDay)
            .InclusiveBetween(BillingCycle.MinDay, BillingCycle.MaxDay);

        RuleFor(x => x.SuggestedPaymentDay)
            .NotNull()
            .When(x => x.StatementCutoffDay is not null);

        RuleFor(x => x.Notes).MaximumLength(PaymentMethod.MaxNotesLength);
    }
}
