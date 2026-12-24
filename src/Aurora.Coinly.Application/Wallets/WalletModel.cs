namespace Aurora.Coinly.Application.Wallets;

public sealed record WalletModel(
    Guid WalletId,
    string Name,
    string CurrencyCode,
    decimal Balance,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    bool AllowNegative,
    string Color,
    bool CanArchive,
    bool IsArchived,
    string? Notes,
    DateOnly OpenedOn,
    DateOnly LastOperationOn,
    List<WalletTransactionModel> Transactions);

internal static class WalletModelExtensions
{
    internal static WalletModel ToModel(this Wallet wallet, IEnumerable<WalletHistory> operations) => new(
        wallet.Id,
        wallet.Name,
        wallet.Balance.Currency.Code,
        wallet.Balance.Amount,
        wallet.Type,
        wallet.AllowNegative,
        wallet.Color,
        wallet.CanBeArchived(),
        wallet.IsArchived,
        wallet.Notes,
        wallet.OpenedOn,
        wallet.LastOperationOn,
        [.. operations.Select(x => x.ToModel()).OrderBy(x => x.Date)]);
}