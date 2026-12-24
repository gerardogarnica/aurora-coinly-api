namespace Aurora.Coinly.Application.Wallets.GetList;

public sealed record GetWalletListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<WalletSummaryResponse>>;
