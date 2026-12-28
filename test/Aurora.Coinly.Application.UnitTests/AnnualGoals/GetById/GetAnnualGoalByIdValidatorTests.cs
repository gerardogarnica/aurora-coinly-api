using Aurora.Coinly.Application.AnnualGoals.GetById;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.GetById;

public sealed class GetAnnualGoalByIdValidatorTests
{
    private readonly GetAnnualGoalByIdValidator _validator;

    public GetAnnualGoalByIdValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _validator = new GetAnnualGoalByIdValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(new GetAnnualGoalByIdQuery(Guid.NewGuid(), 2026), true);
        AssertValidity(new GetAnnualGoalByIdQuery(Guid.Empty, 2026), false);
        AssertValidity(new GetAnnualGoalByIdQuery(Guid.NewGuid(), 2032), false);
    }

    private void AssertValidity(GetAnnualGoalByIdQuery query, bool isValid) =>
        _validator.Validate(query).IsValid.Should().Be(isValid);
}
