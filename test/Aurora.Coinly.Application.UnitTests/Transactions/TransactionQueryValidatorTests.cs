using Aurora.Coinly.Application.Transactions;
using Aurora.Coinly.Application.Transactions.GetById;
using Aurora.Coinly.Application.Transactions.GetList;

namespace Aurora.Coinly.Application.UnitTests.Transactions;

public sealed class TransactionQueryValidatorTests
{
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();

    public TransactionQueryValidatorTests() => _dateTimeService.Today.Returns(TransactionCommandData.Today);

    [Theory]
    [InlineData(null, true)]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void Should_AcceptTheLocalDayOfAnyTimeZone_When_ValidatingToday(int? daysFromToday, bool isValid)
    {
        // Arrange
        DateOnly? today = daysFromToday is null ? null : TransactionCommandData.Today.AddDays(daysFromToday.Value);
        var listQuery = new GetTransactionListQuery(
            TransactionCommandData.Today,
            TransactionCommandData.Today,
            null,
            null,
            null,
            null,
            null,
            null,
            DisplayDateType.TransactionDate,
            today);

        // Act & Assert
        new GetTransactionListValidator(_dateTimeService).Validate(listQuery).IsValid.Should().Be(isValid);
        new GetTransactionByIdValidator(_dateTimeService)
            .Validate(new GetTransactionByIdQuery(Guid.NewGuid(), today)).IsValid.Should().Be(isValid);
    }
}
