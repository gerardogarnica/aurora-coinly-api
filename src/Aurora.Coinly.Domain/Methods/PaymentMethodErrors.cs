namespace Aurora.Coinly.Domain.Methods;

public static class PaymentMethodErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "PaymentMethod.NotFound",
        "The payment method with the specified identifier was not found");

    public static readonly BaseError NameRequired = BaseError.Validation(
        "PaymentMethod.NameRequired",
        "The payment method name is required");

    public static readonly BaseError NameTooLong = BaseError.Validation(
        "PaymentMethod.NameTooLong",
        "The payment method name exceeds the maximum length");

    public static readonly BaseError WalletRequired = BaseError.Validation(
        "PaymentMethod.WalletRequired",
        "An immediate payment method requires a wallet");

    public static readonly BaseError WalletNotAllowed = BaseError.Validation(
        "PaymentMethod.WalletNotAllowed",
        "A credit payment method cannot have a wallet");

    public static readonly BaseError BillingCycleRequired = BaseError.Validation(
        "PaymentMethod.BillingCycleRequired",
        "A credit payment method requires a statement cutoff day and a suggested payment day");

    public static readonly BaseError BillingCycleNotAllowed = BaseError.Validation(
        "PaymentMethod.BillingCycleNotAllowed",
        "An immediate payment method cannot have a statement cutoff day or a suggested payment day");

    public static readonly BaseError IsArchived = BaseError.Validation(
        "PaymentMethod.IsArchived",
        "The payment method is archived");

    public static readonly BaseError IsNotArchived = BaseError.Validation(
        "PaymentMethod.IsNotArchived",
        "The payment method is not archived");
}
