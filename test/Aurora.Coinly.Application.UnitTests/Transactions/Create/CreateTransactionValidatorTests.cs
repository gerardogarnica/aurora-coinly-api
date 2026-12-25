using Aurora.Coinly.Application.Transactions.Create;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Create;

public sealed class CreateTransactionValidatorTests
{
    private static readonly CreateTransactionCommand ValidCommand = new(
        TransactionType.Expense,
        Guid.NewGuid(),
        Guid.NewGuid(),
        null,
        TransactionCommandData.Description,
        TransactionCommandData.Today,
        "USD",
        25m,
        null);

    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateTransactionValidator _validator;

    public CreateTransactionValidatorTests()
    {
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _validator = new CreateTransactionValidator(_dateTimeService);
    }

    [Theory]
    [InlineData(-30, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Should_RejectFutureDates(int daysFromToday, bool isValid) =>
        AssertValidity(ValidCommand with { TransactionDate = TransactionCommandData.Today.AddDays(daysFromToday) }, isValid);

    [Fact]
    public void Should_ReadTodayOnEveryCall()
    {
        // Arrange: the validator outlives midnight
        CreateTransactionCommand command = ValidCommand with { TransactionDate = TransactionCommandData.Today.AddDays(1) };
        _dateTimeService.Today.Returns(TransactionCommandData.Today.AddDays(1));

        // Act & Assert
        AssertValidity(command, true);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand with { Type = null }, false);
        AssertValidity(ValidCommand with { Type = (TransactionType)9 }, false);
        AssertValidity(ValidCommand with { SubcategoryId = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Description = " ab " }, false);
        AssertValidity(ValidCommand with { Description = new string('a', Transaction.MaxDescriptionLength + 1) }, false);
        AssertValidity(ValidCommand with { CurrencyCode = "XXX" }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { Amount = 10.123m }, false);
        AssertValidity(ValidCommand with { Notes = new string('a', Transaction.MaxNotesLength + 1) }, false);
    }

    private void AssertValidity(CreateTransactionCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
