using Aurora.Coinly.Application.Methods.Create;
using FluentValidation.Results;

namespace Aurora.Coinly.Application.UnitTests.Methods.Create;

public sealed class CreatePaymentMethodValidatorTests
{
    private readonly CreatePaymentMethodValidator _validator = new();

    [Fact]
    public void Should_BeValid_When_BothDaysAreGiven()
    {
        // Arrange

        // Act
        ValidationResult result = _validator.Validate(GetCommand(PaymentMethodType.Credit, 20, 5));

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Should_Fail_When_TypeIsMissing()
    {
        // Arrange

        // Act
        ValidationResult result = _validator.Validate(GetCommand(null, 20, 5));

        // Assert
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreatePaymentMethodCommand.Type));
    }

    [Theory]
    [InlineData(20, null, nameof(CreatePaymentMethodCommand.SuggestedPaymentDay))]
    [InlineData(null, 5, nameof(CreatePaymentMethodCommand.StatementCutoffDay))]
    [InlineData(32, 5, nameof(CreatePaymentMethodCommand.StatementCutoffDay))]
    [InlineData(20, 0, nameof(CreatePaymentMethodCommand.SuggestedPaymentDay))]
    public void Should_Fail_When_DaysAreIncompleteOrOutOfRange(
        int? statementCutoffDay,
        int? suggestedPaymentDay,
        string propertyName)
    {
        // Arrange

        // Act
        ValidationResult result = _validator.Validate(
            GetCommand(PaymentMethodType.Credit, statementCutoffDay, suggestedPaymentDay));

        // Assert
        result.Errors.Should().Contain(x => x.PropertyName == propertyName);
    }

    private static CreatePaymentMethodCommand GetCommand(
        PaymentMethodType? type,
        int? statementCutoffDay,
        int? suggestedPaymentDay) => new(
            "Visa",
            false,
            type,
            null,
            statementCutoffDay,
            suggestedPaymentDay,
            null);
}
