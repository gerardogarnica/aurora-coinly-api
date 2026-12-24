namespace Aurora.Coinly.Application.Wallets.Create;

internal sealed class CreateWalletValidator : AbstractValidator<CreateWalletCommand>
{
    public CreateWalletValidator()
    {
        RuleFor(x => x.Name).MustBeValidName(Wallet.MaxNameLength);

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBeNonNegativeAmount();

        RuleFor(x => x.Type)
            .NotNull()
            .IsInEnum();

        RuleFor(x => x.Purpose).IsInEnum();

        RuleFor(x => x.Icon).MustBeValidIcon();

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Wallet.MaxNotesLength);
    }
}
