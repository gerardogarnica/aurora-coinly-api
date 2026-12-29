using Aurora.Coinly.Application.Budgets.GetById;

namespace Aurora.Coinly.Application.UnitTests.Budgets.GetById;

public sealed class GetBudgetByIdValidatorTests
{
    private readonly GetBudgetByIdValidator _validator;

    public GetBudgetByIdValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new GetBudgetByIdValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(new GetBudgetByIdQuery(Guid.NewGuid(), BudgetCommandData.Month(3)), true);
        AssertValidity(new GetBudgetByIdQuery(Guid.Empty, BudgetCommandData.Month(3)), false);
        AssertValidity(new GetBudgetByIdQuery(Guid.NewGuid(), BudgetCommandData.Month(3, 2032)), false);
    }

    private void AssertValidity(GetBudgetByIdQuery query, bool isValid) =>
        _validator.Validate(query).IsValid.Should().Be(isValid);
}
