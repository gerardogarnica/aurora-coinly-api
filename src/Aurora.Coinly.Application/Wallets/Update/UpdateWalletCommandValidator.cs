using Aurora.Coinly.Application.Abstractions.Validations;

namespace Aurora.Coinly.Application.Wallets.Update;

internal sealed class UpdateWalletCommandValidator : AbstractValidator<UpdateWalletCommand>
{
    public UpdateWalletCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Wallet.MaxNameLength);

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Wallet.MaxNotesLength);
    }
}
