using Aurora.Coinly.Application.Transactions;
using Aurora.Coinly.Application.Transactions.GetList;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.GetList;

public sealed class GetTransactionListHandlerTests
{
    private static readonly DateOnly Day = new(2026, 3, 10);

    private static readonly GetTransactionListQuery MarchQuery = new(
        new DateOnly(2026, 3, 1),
        new DateOnly(2026, 3, 31),
        null,
        null,
        null,
        null,
        null,
        null,
        DisplayDateType.TransactionDate,
        null);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly Subcategory _expense = TransactionCommandData.GetSubcategory(TransactionCommandData.UserId);
    private readonly Subcategory _income = TransactionCommandData.GetSubcategory(TransactionCommandData.UserId, TransactionType.Income);
    private readonly Wallet _bank = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
    private readonly GetTransactionListHandler _handler;

    public GetTransactionListHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _handler = new GetTransactionListHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_FilterByWallet_When_ItReceivedPaidOrIsExpectedToReceive()
    {
        // Arrange
        Wallet otherWallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Transaction paid = TransactionCommandData.GetPaidTransaction(_expense, Day, _bank);
        Transaction received = TransactionCommandData.GetPaidTransaction(_income, Day, _bank);
        Transaction planned = TransactionCommandData.GetPlannedTransaction(_income, Day, wallet: _bank);
        Transaction pending = TransactionCommandData.GetPendingExpense(_expense, Day);
        Transaction fromOther = TransactionCommandData.GetPaidTransaction(_expense, Day, otherWallet);
        Seed(paid, received, planned, pending, fromOther);

        // Act & Assert
        await AssertList(MarchQuery with { WalletId = _bank.Id }, paid, received, planned);
        await AssertList(MarchQuery with { WalletId = _bank.Id, Type = TransactionType.Expense }, paid);
        await AssertList(MarchQuery with { WalletId = _bank.Id, Status = TransactionStatus.Planned }, planned);
        await AssertList(MarchQuery with { Type = TransactionType.Income }, received, planned);
    }

    [Fact]
    public async Task Should_HideVoided_When_TheyAreNotAskedFor()
    {
        // Arrange
        Transaction paid = TransactionCommandData.GetPaidTransaction(_expense, Day, _bank);
        Transaction voided = TransactionCommandData.GetPaidTransaction(_expense, Day, _bank);
        voided.Void(TransactionCommandData.Today, TransactionCommandData.UtcNow);
        Seed(paid, voided);

        // Act & Assert
        await AssertList(MarchQuery, paid);
        await AssertList(MarchQuery with { Status = TransactionStatus.Voided }, voided);
        await AssertList(MarchQuery with { Status = TransactionStatus.Voided, WalletId = _bank.Id }, voided);
    }

    [Fact]
    public async Task Should_CombineTheOtherFilters_When_TheyAreGiven()
    {
        // Arrange
        Category food = CategoryCommandData.GetCategory(
            TransactionCommandData.UserId, "Alimentación", TransactionType.Expense, "Supermercado");
        Transaction fuel = TransactionCommandData.GetPendingExpense(_expense, Day);
        Transaction groceries = TransactionCommandData.GetPendingExpense(food.Subcategories.First(), Day);
        Transaction lastMonth = TransactionCommandData.GetPaidTransaction(_expense, new DateOnly(2026, 2, 28), _bank);
        Seed(fuel, groceries, lastMonth);

        // Act & Assert
        await AssertList(MarchQuery, fuel, groceries);
        await AssertList(MarchQuery with { CategoryId = food.Id }, groceries);
        await AssertList(MarchQuery with { SubcategoryId = _expense.Id }, fuel);
        await AssertList(MarchQuery with { PaymentMethodId = fuel.PaymentMethodId }, fuel);
        await AssertList(MarchQuery with { DisplayDateType = DisplayDateType.PaymentDate });
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, false)]
    [InlineData(6, true)]
    public async Task Should_FlagAPendingExpense_When_ItsMaxPaymentDatePassed(int aprilDay, bool isOverdue)
    {
        // Arrange: the maximum payment date is April 5
        Seed(TransactionCommandData.GetPendingExpense(_expense, Day));

        // Act
        Result<IReadOnlyCollection<TransactionSummaryResponse>> result = await _handler.Handle(
            MarchQuery with { Today = new DateOnly(2026, 4, aprilDay) },
            CancellationToken.None);

        // Assert
        result.Value.Single().IsOverdue.Should().Be(isOverdue);
    }

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, false)]
    [InlineData(11, true)]
    public async Task Should_FlagAPlannedOne_When_ItsExpectedDatePassed(int marchDay, bool isOverdue)
    {
        // Arrange
        Seed(TransactionCommandData.GetPlannedTransaction(_expense, Day));
        _dateTimeService.Today.Returns(new DateOnly(2026, 3, marchDay));

        // Act
        Result<IReadOnlyCollection<TransactionSummaryResponse>> result = await _handler.Handle(MarchQuery, CancellationToken.None);

        // Assert
        result.Value.Single().IsOverdue.Should().Be(isOverdue);
    }

    [Fact]
    public async Task Should_NotFlagPaidOrVoided_When_TheirDatesPassed()
    {
        // Arrange
        Transaction voided = TransactionCommandData.GetPendingExpense(_expense, Day);
        voided.Void(TransactionCommandData.Today, TransactionCommandData.UtcNow);
        Seed(TransactionCommandData.GetPaidTransaction(_expense, Day, _bank), voided);
        GetTransactionListQuery query = MarchQuery with { Today = new DateOnly(2027, 1, 1) };

        // Act
        Result<IReadOnlyCollection<TransactionSummaryResponse>> paid = await _handler.Handle(query, CancellationToken.None);
        Result<IReadOnlyCollection<TransactionSummaryResponse>> removed = await _handler.Handle(
            query with { Status = TransactionStatus.Voided },
            CancellationToken.None);

        // Assert
        paid.Value.Single().IsOverdue.Should().BeFalse();
        removed.Value.Single().IsOverdue.Should().BeFalse();
    }

    [Fact]
    public async Task Should_NeverShowOthersTransactions_When_FilteringByTheirWallet()
    {
        // Arrange
        Wallet foreignWallet = TransactionCommandData.GetWallet(TransactionCommandData.OtherUserId);
        Subcategory foreign = TransactionCommandData.GetSubcategory(TransactionCommandData.OtherUserId);
        Seed(TransactionCommandData.GetPaidTransaction(foreign, Day, foreignWallet));

        // Act & Assert
        await AssertList(MarchQuery);
        await AssertList(MarchQuery with { WalletId = foreignWallet.Id });
    }

    private void Seed(params Transaction[] transactions) => _dbContext.Seed(c => c.Transactions, transactions);

    private async Task AssertList(GetTransactionListQuery query, params Transaction[] expected)
    {
        Result<IReadOnlyCollection<TransactionSummaryResponse>> result = await _handler.Handle(query, CancellationToken.None);

        result.IsSuccessful.Should().BeTrue();
        result.Value.Select(x => x.TransactionId).Should().BeEquivalentTo(expected.Select(x => x.Id));
    }
}
