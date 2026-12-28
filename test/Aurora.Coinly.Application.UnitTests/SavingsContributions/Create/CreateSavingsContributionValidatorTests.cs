using Aurora.Coinly.Application.SavingsContributions.Create;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.Create;

public sealed class CreateSavingsContributionValidatorTests
{
    private static readonly CreateSavingsContributionCommand ValidCommand = new(
        Guid.NewGuid(),
        400m,
        SavingsContributionCommandData.Month(3),
        null);

    private readonly CreateSavingsContributionValidator _validator;

    public CreateSavingsContributionValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _validator = new CreateSavingsContributionValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { WalletId = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { StartMonth = SavingsContributionCommandData.Month(1, 2032) }, false);
        AssertValidity(ValidCommand with { LastMonth = SavingsContributionCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(CreateSavingsContributionCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
