using Aurora.Coinly.Application.SavingsContributions.GetList;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.GetList;

public sealed class GetSavingsContributionListValidatorTests
{
    private readonly GetSavingsContributionListValidator _validator;

    public GetSavingsContributionListValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _validator = new GetSavingsContributionListValidator(dateTimeService);
    }

    [Theory]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid) => _validator
        .Validate(new GetSavingsContributionListQuery(SavingsContributionCommandData.Month(6, year)))
        .IsValid.Should().Be(isValid);
}
