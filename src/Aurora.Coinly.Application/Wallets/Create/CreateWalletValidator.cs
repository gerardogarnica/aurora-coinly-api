using Aurora.Coinly.Application.Abstractions.Validations;

namespace Aurora.Coinly.Application.Wallets.Create;

internal sealed class CreateWalletValidator : AbstractValidator<CreateWalletCommand>
{
    public CreateWalletValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Wallet.MaxNameLength);

        RuleFor(x => x.CurrencyCode)
            .MustBeValidCurrencyCode();

        RuleFor(x => x.Amount)
            .MustBeNonNegativeAmount();

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Wallet.MaxNotesLength);
    }
}
