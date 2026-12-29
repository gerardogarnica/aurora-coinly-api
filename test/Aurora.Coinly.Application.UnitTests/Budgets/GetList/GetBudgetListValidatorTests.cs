using Aurora.Coinly.Application.Budgets.GetList;

namespace Aurora.Coinly.Application.UnitTests.Budgets.GetList;

public sealed class GetBudgetListValidatorTests
{
    private readonly GetBudgetListValidator _validator;

    public GetBudgetListValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new GetBudgetListValidator(dateTimeService);
    }

    [Theory]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid) =>
        _validator.Validate(new GetBudgetListQuery(BudgetCommandData.Month(6, year))).IsValid.Should().Be(isValid);
}
