using Aurora.Coinly.Application.Abstractions.Validations;

namespace Aurora.Coinly.Application.Wallets.Create;

internal sealed class CreateWalletCommandValidator : AbstractValidator<CreateWalletCommand>
{
    public CreateWalletCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Wallet.MaxNameLength);

        RuleFor(x => x.CurrencyCode)
            .MustBeValidCurrencyCode();

        RuleFor(x => x.Amount)
            .GreaterThanOrEqualTo(0)
            .PrecisionScale(9, 2, true);

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Wallet.MaxNotesLength);
    }
}
