using Aurora.Coinly.Application.AnnualGoals.GetList;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.GetList;

public sealed class GetAnnualGoalListValidatorTests
{
    private readonly GetAnnualGoalListValidator _validator;

    public GetAnnualGoalListValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _validator = new GetAnnualGoalListValidator(dateTimeService);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid) =>
        _validator.Validate(new GetAnnualGoalListQuery(year)).IsValid.Should().Be(isValid);
}
