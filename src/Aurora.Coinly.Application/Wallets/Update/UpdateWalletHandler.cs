namespace Aurora.Coinly.Application.Wallets.Update;

internal sealed class UpdateWalletHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UpdateWalletCommand>
{
    public async Task<Result> Handle(
        UpdateWalletCommand command,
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

        Result<Icon> icon = Icon.Create(command.Icon);
        if (!icon.IsSuccessful)
        {
            return Result.Fail(icon.Error);
        }

        Result<Color> color = Color.Create(command.Color);
        if (!color.IsSuccessful)
        {
            return Result.Fail(color.Error);
        }

        // Update wallet
        Result<Wallet> result = wallet.Update(
            command.Name,
            command.Purpose,
            command.AllowNegative,
            icon.Value,
            color.Value,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
