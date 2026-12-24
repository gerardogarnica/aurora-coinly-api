namespace Aurora.Coinly.Application.Wallets.GetList;

internal sealed class GetWalletListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetWalletListQuery, IReadOnlyCollection<WalletSummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<WalletSummaryResponse>>> Handle(
        GetWalletListQuery query,
        CancellationToken cancellationToken)
    {
        // Get wallets with their methods: they decide whether each one can be archived
        IQueryable<Wallet> walletsQuery = dbContext
            .Wallets
            .Include(x => x.Methods)
            .Where(x => x.UserId == userContext.UserId)
            .AsNoTracking();

        if (!query.ShowArchived)
        {
            walletsQuery = walletsQuery.Where(x => !x.IsArchived);
        }

        List<Wallet> wallets = await walletsQuery
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        // Return wallet summaries
        return wallets.Select(ToResponse).ToList();
    }

    private static WalletSummaryResponse ToResponse(Wallet wallet) => new(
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
