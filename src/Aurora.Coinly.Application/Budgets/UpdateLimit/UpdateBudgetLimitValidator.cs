namespace Aurora.Coinly.Application.Budgets.UpdateLimit;

internal sealed class UpdateBudgetLimitValidator : AbstractValidator<UpdateBudgetLimitCommand>
{
    public UpdateBudgetLimitValidator()
    {
        RuleFor(x => x.AmountLimit)
            .MustBeNonNegativeAmount();
    }
}
