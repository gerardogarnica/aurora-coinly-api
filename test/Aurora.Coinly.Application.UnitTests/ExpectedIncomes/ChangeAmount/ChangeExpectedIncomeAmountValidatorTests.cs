using Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.ChangeAmount;

public sealed class ChangeExpectedIncomeAmountValidatorTests
{
    private static readonly ChangeExpectedIncomeAmountCommand ValidCommand = new(Guid.NewGuid(), 450m, ExpectedIncomeCommandData.Month(5));

    private readonly ChangeExpectedIncomeAmountValidator _validator;

    public ChangeExpectedIncomeAmountValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _validator = new ChangeExpectedIncomeAmountValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { FromMonth = ExpectedIncomeCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(ChangeExpectedIncomeAmountCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
