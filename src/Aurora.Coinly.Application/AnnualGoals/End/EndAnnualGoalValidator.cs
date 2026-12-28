namespace Aurora.Coinly.Application.AnnualGoals.End;

internal sealed class EndAnnualGoalValidator : AbstractValidator<EndAnnualGoalCommand>
{
    public EndAnnualGoalValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
