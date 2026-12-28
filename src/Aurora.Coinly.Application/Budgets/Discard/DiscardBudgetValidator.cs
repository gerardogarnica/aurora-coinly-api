namespace Aurora.Coinly.Application.Budgets.Discard;

internal sealed class DiscardBudgetValidator : AbstractValidator<DiscardBudgetCommand>
{
    public DiscardBudgetValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
