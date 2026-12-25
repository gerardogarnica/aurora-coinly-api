using Aurora.Coinly.Application.Transactions.Plan;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Plan;

public sealed class PlanTransactionValidatorTests
{
    private static readonly PlanTransactionCommand ValidCommand = new(
        TransactionType.Expense,
        Guid.NewGuid(),
        null,
        null,
        TransactionCommandData.Description,
        TransactionCommandData.Today,
        "USD",
        25m,
        null);

    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly PlanTransactionValidator _validator;

    public PlanTransactionValidatorTests()
    {
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _validator = new PlanTransactionValidator(_dateTimeService);
    }

    [Theory]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(400, true)]
    public void Should_RejectPastDates(int daysFromToday, bool isValid) =>
        AssertValidity(ValidCommand with { TransactionDate = TransactionCommandData.Today.AddDays(daysFromToday) }, isValid);

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand with { Type = null }, false);
        AssertValidity(ValidCommand with { Type = (TransactionType)9 }, false);
        AssertValidity(ValidCommand with { SubcategoryId = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Description = " ab " }, false);
        AssertValidity(ValidCommand with { CurrencyCode = "XXX" }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { Notes = new string('a', Transaction.MaxNotesLength + 1) }, false);
    }

    private void AssertValidity(PlanTransactionCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
