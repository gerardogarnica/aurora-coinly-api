namespace Aurora.Coinly.Application.Wallets.Update;

internal sealed class UpdateWalletValidator : AbstractValidator<UpdateWalletCommand>
{
    public UpdateWalletValidator()
    {
        RuleFor(x => x.Name).MustBeValidName(Wallet.MaxNameLength);

        RuleFor(x => x.Purpose).IsInEnum();

        RuleFor(x => x.Icon).MustBeValidIcon();

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Wallet.MaxNotesLength);
    }
}
