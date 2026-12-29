using Aurora.Coinly.Application.ExpectedIncomes.GetList;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.GetList;

public sealed class GetExpectedIncomeListValidatorTests
{
    private readonly GetExpectedIncomeListValidator _validator;

    public GetExpectedIncomeListValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _validator = new GetExpectedIncomeListValidator(dateTimeService);
    }

    [Theory]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid) => _validator
        .Validate(new GetExpectedIncomeListQuery(ExpectedIncomeCommandData.Month(6, year)))
        .IsValid.Should().Be(isValid);
}
