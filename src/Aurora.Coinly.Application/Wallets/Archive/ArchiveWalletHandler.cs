namespace Aurora.Coinly.Application.Wallets.Archive;

internal sealed class ArchiveWalletHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ArchiveWalletCommand>
{
    public async Task<Result> Handle(
        ArchiveWalletCommand command,
        CancellationToken cancellationToken)
    {
        // Get wallet with its methods: an active one prevents archiving it
        Wallet? wallet = await dbContext
            .Wallets
            .Include(x => x.Methods)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail(WalletErrors.NotFound);
        }

        // Archive wallet
        Result<Wallet> result = wallet.Archive(dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
