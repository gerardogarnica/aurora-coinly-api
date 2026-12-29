namespace Aurora.Coinly.Application.AnnualGoals.Discard;

internal sealed class DiscardAnnualGoalValidator : AbstractValidator<DiscardAnnualGoalCommand>
{
    public DiscardAnnualGoalValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
