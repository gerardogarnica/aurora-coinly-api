using Aurora.Coinly.Application.Budgets.Create;

namespace Aurora.Coinly.Application.UnitTests.Budgets.Create;

public sealed class CreateBudgetValidatorTests
{
    private static readonly CreateBudgetCommand ValidCommand = new(
        Guid.NewGuid(),
        "USD",
        400m,
        BudgetCommandData.Month(3),
        null);

    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateBudgetValidator _validator;

    public CreateBudgetValidatorTests()
    {
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new CreateBudgetValidator(_dateTimeService);
    }

    // The years within 5 of 2026
    [Theory]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2026, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid)
    {
        AssertValidity(ValidCommand with { StartMonth = BudgetCommandData.Month(12, year) }, isValid);
        AssertValidity(ValidCommand with { LastMonth = BudgetCommandData.Month(1, year) }, isValid);
    }

    [Fact]
    public void Should_ReadTheCurrentYearOnEveryCall()
    {
        // Arrange: the validator outlives the year
        _dateTimeService.Today.Returns(new DateOnly(2027, 1, 1));

        // Act & Assert
        AssertValidity(ValidCommand with { StartMonth = BudgetCommandData.Month(1, 2032) }, true);
        AssertValidity(ValidCommand with { StartMonth = BudgetCommandData.Month(1, 2021) }, false);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { SubcategoryId = Guid.Empty }, false);
        AssertValidity(ValidCommand with { CurrencyCode = "XXX" }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { Amount = 10.123m }, false);
    }

    private void AssertValidity(CreateBudgetCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
