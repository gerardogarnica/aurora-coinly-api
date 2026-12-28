using Aurora.Coinly.Application.MonthlyPlan.Get;
using Aurora.Coinly.Application.UnitTests.Budgets;

namespace Aurora.Coinly.Application.UnitTests.MonthlyPlan.Get;

public sealed class GetMonthlyPlanValidatorTests
{
    private readonly GetMonthlyPlanValidator _validator;

    public GetMonthlyPlanValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new GetMonthlyPlanValidator(dateTimeService);
    }

    [Theory]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid) =>
        _validator.Validate(new GetMonthlyPlanQuery(BudgetCommandData.Month(6, year))).IsValid.Should().Be(isValid);
}
