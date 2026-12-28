using Aurora.Coinly.Application.AnnualGoals.Create;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.Create;

public sealed class CreateAnnualGoalValidatorTests
{
    private static readonly CreateAnnualGoalCommand ValidCommand = new(
        Guid.NewGuid(),
        "USD",
        1200m,
        AnnualGoalCommandData.Month(3));

    private readonly CreateAnnualGoalValidator _validator;

    public CreateAnnualGoalValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _validator = new CreateAnnualGoalValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { SubcategoryId = Guid.Empty }, false);
        AssertValidity(ValidCommand with { CurrencyCode = "XXX" }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { StartMonth = AnnualGoalCommandData.Month(1, 2031) }, true);
        AssertValidity(ValidCommand with { StartMonth = AnnualGoalCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(CreateAnnualGoalCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
