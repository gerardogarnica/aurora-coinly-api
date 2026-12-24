namespace Aurora.Coinly.Domain.Wallets;

public static class WalletErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "Wallet.NotFound",
        "The wallet with the specified identifier was not found");

    public static readonly BaseError NameRequired = BaseError.Validation(
        "Wallet.NameRequired",
        "The wallet name is required");

    public static readonly BaseError NameTooLong = BaseError.Validation(
        "Wallet.NameTooLong",
        $"The wallet name cannot exceed {Wallet.MaxNameLength} characters");

    public static readonly BaseError PurposeRequired = BaseError.Validation(
        "Wallet.PurposeRequired",
        "A savings wallet requires a purpose");

    public static readonly BaseError PurposeNotAllowed = BaseError.Validation(
        "Wallet.PurposeNotAllowed",
        "Only a savings wallet can have a purpose");

    public static readonly BaseError NegativeBalanceNotAllowed = BaseError.Validation(
        "Wallet.NegativeBalanceNotAllowed",
        "The wallet cannot have a negative balance");

    public static readonly BaseError SavingsCannotPay = BaseError.Validation(
        "Wallet.SavingsCannotPay",
        "A savings wallet cannot pay expenses or be linked to a payment method");

    public static readonly BaseError SameWalletTransfer = BaseError.Validation(
        "Wallet.SameWalletTransfer",
        "The source and destination wallets must be different");

    public static readonly BaseError InvalidTransferAmount = BaseError.Validation(
        "Wallet.InvalidTransferAmount",
        "The transfer amount must be greater than zero");

    public static readonly BaseError CurrenciesNotMatch = BaseError.Validation(
        "Wallet.CurrenciesNotMatch",
        "The currencies do not match");

    public static readonly BaseError InsufficientFunds = BaseError.Validation(
        "Wallet.InsufficientFunds",
        "The wallet does not have sufficient funds to perform this operation");

    public static readonly BaseError BalanceUnchanged = BaseError.Validation(
        "Wallet.BalanceUnchanged",
        "The wallet already has that balance");

    public static readonly BaseError BalanceNotZero = BaseError.Validation(
        "Wallet.BalanceNotZero",
        "The wallet balance must be zero to archive it");

    public static readonly BaseError HasActivePaymentMethods = BaseError.Validation(
        "Wallet.HasActivePaymentMethods",
        "The wallet has active payment methods");

    public static readonly BaseError IsArchived = BaseError.Validation(
        "Wallet.IsArchived",
        "The wallet is archived");

    public static readonly BaseError IsNotArchived = BaseError.Validation(
        "Wallet.IsNotArchived",
        "The wallet is not archived");
}