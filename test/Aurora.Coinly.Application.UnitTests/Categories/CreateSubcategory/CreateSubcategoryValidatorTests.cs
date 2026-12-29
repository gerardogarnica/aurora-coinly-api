using Aurora.Coinly.Application.Categories.CreateSubcategory;
using FluentValidation.Results;

namespace Aurora.Coinly.Application.UnitTests.Categories.CreateSubcategory;

public sealed class CreateSubcategoryValidatorTests
{
    private readonly CreateSubcategoryValidator _validator = new();

    [Fact]
    public void Should_BeValid_When_NameHasSpacesAroundValidLength()
    {
        // Arrange
        var command = new CreateSubcategoryCommand(Guid.NewGuid(), "  Gym  ", BudgetType.Fixed);

        // Act
        ValidationResult result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Should_BeInvalid_When_TrimmedNameIsTooShort()
    {
        // Arrange
        var command = new CreateSubcategoryCommand(Guid.NewGuid(), "  TV  ", BudgetType.Fixed);

        // Act
        ValidationResult result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(x => x.PropertyName == nameof(CreateSubcategoryCommand.Name));
    }

    [Fact]
    public void Should_BeInvalid_When_BudgetTypeIsUnknown()
    {
        // Arrange
        var command = new CreateSubcategoryCommand(Guid.NewGuid(), "Gimnasio", (BudgetType)9);

        // Act
        ValidationResult result = _validator.Validate(command);

        // Assert
        result.Errors.Should().ContainSingle(x => x.PropertyName == nameof(CreateSubcategoryCommand.BudgetType));
    }
}
