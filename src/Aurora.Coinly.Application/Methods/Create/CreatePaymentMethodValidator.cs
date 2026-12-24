namespace Aurora.Coinly.Application.Methods.Create;

internal sealed class CreatePaymentMethodValidator : AbstractValidator<CreatePaymentMethodCommand>
{
    public CreatePaymentMethodValidator()
    {
        RuleFor(x => x.Name).MustBeValidName(PaymentMethod.MaxNameLength);

        RuleFor(x => x.Type)
            .NotNull()
            .IsInEnum();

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
