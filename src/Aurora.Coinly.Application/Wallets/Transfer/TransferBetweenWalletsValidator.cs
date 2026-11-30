namespace Aurora.Coinly.Application.Wallets.Transfer;

internal sealed class TransferBetweenWalletsValidator : AbstractValidator<TransferBetweenWalletsCommand>
{
    public TransferBetweenWalletsValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .PrecisionScale(9, 2, true);
    }
}
