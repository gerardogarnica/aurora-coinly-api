using Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.SetLastMonth;

public sealed class SetSavingsContributionLastMonthValidatorTests
{
    private static readonly SetSavingsContributionLastMonthCommand ValidCommand = new(Guid.NewGuid(), SavingsContributionCommandData.Month(6));

    private readonly SetSavingsContributionLastMonthValidator _validator;

    public SetSavingsContributionLastMonthValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _validator = new SetSavingsContributionLastMonthValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { LastMonth = null }, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { LastMonth = SavingsContributionCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(SetSavingsContributionLastMonthCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
