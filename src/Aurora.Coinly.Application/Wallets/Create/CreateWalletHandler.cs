namespace Aurora.Coinly.Application.Wallets.Create;

internal sealed class CreateWalletHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateWalletCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateWalletCommand command,
        CancellationToken cancellationToken)
    {
        Result<Icon> icon = Icon.Create(command.Icon);
        if (!icon.IsSuccessful)
        {
            return Result.Fail<Guid>(icon.Error);
        }

        Result<Color> color = Color.Create(command.Color);
        if (!color.IsSuccessful)
        {
            return Result.Fail<Guid>(color.Error);
        }

        // Create wallet
        Result<Wallet> result = Wallet.Create(
            userContext.UserId,
            command.Name,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            command.Type!.Value,
            command.Purpose,
            command.AllowNegative,
            icon.Value,
            color.Value,
            command.Notes,
            command.OpenedOn,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        dbContext.Wallets.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
