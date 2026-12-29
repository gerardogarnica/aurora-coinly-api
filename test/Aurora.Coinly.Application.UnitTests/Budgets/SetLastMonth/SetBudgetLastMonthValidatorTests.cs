using Aurora.Coinly.Application.Budgets.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.Budgets.SetLastMonth;

public sealed class SetBudgetLastMonthValidatorTests
{
    private static readonly SetBudgetLastMonthCommand ValidCommand = new(Guid.NewGuid(), BudgetCommandData.Month(6));

    private readonly SetBudgetLastMonthValidator _validator;

    public SetBudgetLastMonthValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new SetBudgetLastMonthValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { LastMonth = null }, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { LastMonth = BudgetCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(SetBudgetLastMonthCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
