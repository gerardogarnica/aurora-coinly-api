namespace Aurora.Coinly.Application.Wallets.AdjustBalance;

internal sealed class AdjustWalletBalanceHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<AdjustWalletBalanceCommand>
{
    public async Task<Result> Handle(
        AdjustWalletBalanceCommand command,
        CancellationToken cancellationToken)
    {
        // Get wallet
        Wallet? wallet = await dbContext
            .Wallets
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail(WalletErrors.NotFound);
        }

        // Adjust balance
        Result<Wallet> result = wallet.AdjustBalance(
            new Money(command.Balance, wallet.Balance.Currency),
            command.Notes,
            command.AdjustedOn,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
