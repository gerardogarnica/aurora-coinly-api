namespace Aurora.Coinly.Domain.Wallets;

public enum WalletHistoryType
{
    InitialBalance,
    Income,
    Expense,
    Transfer,
    Adjustment,
    Voided,
    PaymentUndone
}