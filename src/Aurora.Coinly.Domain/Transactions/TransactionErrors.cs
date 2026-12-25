namespace Aurora.Coinly.Domain.Transactions;

public static class TransactionErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "Transaction.NotFound",
        "The transaction with the specified identifier was not found");

    public static readonly BaseError DescriptionRequired = BaseError.Validation(
        "Transaction.DescriptionRequired",
        "The transaction description is required");

    public static readonly BaseError DescriptionTooLong = BaseError.Validation(
        "Transaction.DescriptionTooLong",
        "The transaction description exceeds the maximum length");

    public static readonly BaseError PaymentMethodRequired = BaseError.Validation(
        "Transaction.PaymentMethodRequired",
        "An expense needs a payment method");

    public static readonly BaseError WalletRequired = BaseError.Validation(
        "Transaction.WalletRequired",
        "An income needs a wallet");

    public static readonly BaseError PaymentMethodNotAllowed = BaseError.Validation(
        "Transaction.PaymentMethodNotAllowed",
        "An income goes with a wallet, not with a payment method");

    public static readonly BaseError WalletNotAllowed = BaseError.Validation(
        "Transaction.WalletNotAllowed",
        "An expense goes with a payment method, not with a wallet");

    public static BaseError InvalidPaymentDate(DateOnly transactionDate) => BaseError.Validation(
        "Transaction.InvalidPaymentDate",
        $"Payment date must be greater than or equal to the '{transactionDate}'");

    public static readonly BaseError NotPending = BaseError.Validation(
        "Transaction.NotPending",
        "The transaction is not in pending status");

    public static readonly BaseError NotPaid = BaseError.Validation(
        "Transaction.NotPaid",
        "The transaction is not in paid status");

    public static readonly BaseError PaymentNotReversible = BaseError.Validation(
        "Transaction.PaymentNotReversible",
        "Only the payment of a credit expense can be undone; void the transaction instead");

    public static readonly BaseError IsVoided = BaseError.Validation(
        "Transaction.IsVoided",
        "The transaction is voided");

    public static readonly BaseError IsPlanned = BaseError.Validation(
        "Transaction.IsPlanned",
        "The transaction is planned; discard it instead");

    public static readonly BaseError NotPlanned = BaseError.Validation(
        "Transaction.NotPlanned",
        "The transaction is not in planned status");
}
