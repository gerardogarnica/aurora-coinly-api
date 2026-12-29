using Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.ChangeAmount;

public sealed class ChangeSavingsContributionAmountValidatorTests
{
    private static readonly ChangeSavingsContributionAmountCommand ValidCommand = new(Guid.NewGuid(), 450m, SavingsContributionCommandData.Month(5));

    private readonly ChangeSavingsContributionAmountValidator _validator;

    public ChangeSavingsContributionAmountValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _validator = new ChangeSavingsContributionAmountValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { FromMonth = SavingsContributionCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(ChangeSavingsContributionAmountCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
