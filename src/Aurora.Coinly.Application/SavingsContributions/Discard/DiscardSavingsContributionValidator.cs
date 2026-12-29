namespace Aurora.Coinly.Application.SavingsContributions.Discard;

internal sealed class DiscardSavingsContributionValidator : AbstractValidator<DiscardSavingsContributionCommand>
{
    public DiscardSavingsContributionValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
