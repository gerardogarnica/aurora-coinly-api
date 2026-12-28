using Aurora.Coinly.Application.Budgets.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.Budgets.ChangeAmount;

public sealed class ChangeBudgetAmountValidatorTests
{
    private static readonly ChangeBudgetAmountCommand ValidCommand = new(Guid.NewGuid(), 450m, BudgetCommandData.Month(5));

    private readonly ChangeBudgetAmountValidator _validator;

    public ChangeBudgetAmountValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new ChangeBudgetAmountValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { FromMonth = BudgetCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(ChangeBudgetAmountCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
