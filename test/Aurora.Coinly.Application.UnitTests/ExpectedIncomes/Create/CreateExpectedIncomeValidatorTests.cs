using Aurora.Coinly.Application.ExpectedIncomes.Create;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.Create;

public sealed class CreateExpectedIncomeValidatorTests
{
    private static readonly CreateExpectedIncomeCommand ValidCommand = new(
        "USD",
        2500m,
        ExpectedIncomeCommandData.Month(3),
        null);

    private readonly CreateExpectedIncomeValidator _validator;

    public CreateExpectedIncomeValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _validator = new CreateExpectedIncomeValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { CurrencyCode = "XXX" }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { StartMonth = ExpectedIncomeCommandData.Month(1, 2032) }, false);
        AssertValidity(ValidCommand with { LastMonth = ExpectedIncomeCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(CreateExpectedIncomeCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
