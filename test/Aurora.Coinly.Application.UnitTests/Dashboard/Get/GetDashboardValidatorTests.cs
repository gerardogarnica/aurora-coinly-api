using Aurora.Coinly.Application.Dashboard.Get;

namespace Aurora.Coinly.Application.UnitTests.Dashboard.Get;

public sealed class GetDashboardValidatorTests
{
    private readonly GetDashboardValidator _validator;

    public GetDashboardValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(DashboardQueryData.Today);
        _validator = new GetDashboardValidator(dateTimeService);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void Should_AcceptTheLocalDayOfAnyTimeZone_When_ValidatingToday(int? daysFromToday, bool isValid)
    {
        // Arrange
        DateOnly? today = daysFromToday is null ? null : DashboardQueryData.Today.AddDays(daysFromToday.Value);

        // Act & Assert
        _validator.Validate(new GetDashboardQuery(today)).IsValid.Should().Be(isValid);
    }
}
