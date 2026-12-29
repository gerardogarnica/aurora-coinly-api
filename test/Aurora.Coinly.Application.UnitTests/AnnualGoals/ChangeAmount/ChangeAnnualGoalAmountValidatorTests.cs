using Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.ChangeAmount;

public sealed class ChangeAnnualGoalAmountValidatorTests
{
    private static readonly ChangeAnnualGoalAmountCommand ValidCommand = new(Guid.NewGuid(), 450m, AnnualGoalCommandData.Month(5));

    private readonly ChangeAnnualGoalAmountValidator _validator;

    public ChangeAnnualGoalAmountValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _validator = new ChangeAnnualGoalAmountValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { FromMonth = AnnualGoalCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(ChangeAnnualGoalAmountCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
