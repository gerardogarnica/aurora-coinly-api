namespace Aurora.Coinly.Application.Wallets;

public sealed record WalletTransactionModel(
    Guid OperationId,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletHistoryType Type,
    string Description,
    decimal Amount,
    DateOnly Date);

internal static class WalletTransactionModelExtensions
{
    internal static WalletTransactionModel ToModel(this WalletHistory walletHistory) => new(
        walletHistory.Id,
        walletHistory.Type,
        walletHistory.Description,
        walletHistory.Amount.Amount,
        walletHistory.Date);
}