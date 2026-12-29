using Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.SetLastMonth;

public sealed class SetExpectedIncomeLastMonthValidatorTests
{
    private static readonly SetExpectedIncomeLastMonthCommand ValidCommand = new(Guid.NewGuid(), ExpectedIncomeCommandData.Month(6));

    private readonly SetExpectedIncomeLastMonthValidator _validator;

    public SetExpectedIncomeLastMonthValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _validator = new SetExpectedIncomeLastMonthValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { LastMonth = null }, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { LastMonth = ExpectedIncomeCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(SetExpectedIncomeLastMonthCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
