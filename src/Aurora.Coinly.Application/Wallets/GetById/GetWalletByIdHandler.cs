namespace Aurora.Coinly.Application.Wallets.GetById;

internal sealed class GetWalletByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetWalletByIdQuery, WalletResponse>
{
    public async Task<Result<WalletResponse>> Handle(
        GetWalletByIdQuery query,
        CancellationToken cancellationToken)
    {
        // Get wallet with its methods: they decide whether it can be archived
        Wallet? wallet = await dbContext
            .Wallets
            .Include(x => x.Methods)
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail<WalletResponse>(WalletErrors.NotFound);
        }

        // Return wallet response
        return new WalletResponse(
            wallet.Id,
            wallet.Name,
            wallet.Balance.Currency.Code,
            wallet.Balance.Amount,
            wallet.Type,
            wallet.Purpose,
            wallet.AllowNegative,
            wallet.Icon,
            wallet.Color,
            wallet.CanBeArchived(),
            wallet.IsArchived,
            wallet.Notes,
            wallet.OpenedOn,
            wallet.LastOperationOn);
    }
}
