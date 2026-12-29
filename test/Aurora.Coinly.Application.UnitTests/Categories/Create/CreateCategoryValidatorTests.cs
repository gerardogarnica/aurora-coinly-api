using Aurora.Coinly.Application.Categories.Create;
using FluentValidation.Results;

namespace Aurora.Coinly.Application.UnitTests.Categories.Create;

public sealed class CreateCategoryValidatorTests
{
    private readonly CreateCategoryValidator _validator = new();

    [Fact]
    public void Should_BeValid_When_NameHasSpacesAroundValidLength()
    {
        // Arrange
        CreateCategoryCommand command = GetCommand("  Transporte  ", [" Peajes "]);

        // Act
        ValidationResult result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("  ab  ")]
    [InlineData("ab ")]
    public void Should_BeInvalid_When_TrimmedNameIsTooShort(string name)
    {
        // Arrange
        CreateCategoryCommand command = GetCommand(name, []);

        // Act
        ValidationResult result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(x => x.PropertyName == nameof(CreateCategoryCommand.Name));
    }

    [Fact]
    public void Should_BeValid_When_NameExceedsMaximumOnlyBySpaces()
    {
        // Arrange
        string name = $" {new string('a', Category.MaxNameLength)} ";
        CreateCategoryCommand command = GetCommand(name, []);

        // Act
        ValidationResult result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Should_ReportOneError_When_NameIsWhitespace()
    {
        // Arrange
        CreateCategoryCommand command = GetCommand("   ", []);

        // Act
        ValidationResult result = _validator.Validate(command);

        // Assert
        result.Errors.Should().ContainSingle(x => x.PropertyName == nameof(CreateCategoryCommand.Name));
    }

    [Fact]
    public void Should_BeInvalid_When_TrimmedSubcategoryNameIsTooShort()
    {
        // Arrange
        CreateCategoryCommand command = GetCommand("Transporte", ["  ab  "]);

        // Act
        ValidationResult result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(x => x.PropertyName.StartsWith(nameof(CreateCategoryCommand.Subcategories), StringComparison.Ordinal));
    }

    [Fact]
    public void Should_BeInvalid_When_SubcategoryNamesDifferOnlyBySpaces()
    {
        // Arrange
        CreateCategoryCommand command = GetCommand("Transporte", ["Peajes", " peajes "]);

        // Act
        ValidationResult result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(x => x.PropertyName == nameof(CreateCategoryCommand.Subcategories));
    }

    [Fact]
    public void Should_BeInvalid_When_BudgetTypeIsUnknown()
    {
        // Arrange
        CreateCategoryCommand command = GetCommand("Transporte", []) with
        {
            Subcategories = [new("Peajes", (BudgetType)9)]
        };

        // Act
        ValidationResult result = _validator.Validate(command);

        // Assert
        result.Errors.Should().ContainSingle(x => x.PropertyName.EndsWith(nameof(NewSubcategory.BudgetType), StringComparison.Ordinal));
    }

    private static CreateCategoryCommand GetCommand(string name, IReadOnlyCollection<string> subcategories) =>
        new(name, TransactionType.Expense, "car", "#000000", null, [.. subcategories.Select(x => new NewSubcategory(x, BudgetType.Variable))]);
}
