namespace Aurora.Coinly.Application.Budgets.UpdateLimit;

internal sealed class UpdateBudgetLimitValidator : AbstractValidator<UpdateBudgetLimitCommand>
{
    public UpdateBudgetLimitValidator()
    {
        RuleFor(x => x.AmountLimit)
            .GreaterThanOrEqualTo(0)
            .PrecisionScale(9, 2, true);
    }
}
