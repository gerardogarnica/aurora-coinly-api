namespace Aurora.Coinly.Domain.SavingsContributions;

public static class SavingsContributionErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "SavingsContribution.NotFound",
        "The savings contribution with the specified identifier was not found");

    public static readonly BaseError AlreadyExists = BaseError.Conflict(
        "SavingsContribution.AlreadyExists",
        "The wallet already has a contribution in those months");

    public static readonly BaseError WalletNotAllowed = BaseError.Validation(
        "SavingsContribution.WalletNotAllowed",
        "Only a savings wallet that is not for occasional expenses can have a contribution");
}
