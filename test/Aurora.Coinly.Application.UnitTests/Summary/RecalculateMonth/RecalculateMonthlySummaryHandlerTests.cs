using Aurora.Coinly.Application.Summary.RecalculateMonth;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Transactions;
using Aurora.Coinly.Domain.Summary;

namespace Aurora.Coinly.Application.UnitTests.Summary.RecalculateMonth;

public sealed class RecalculateMonthlySummaryHandlerTests
{
    private static readonly DateOnly MarchDay = new(2026, 3, 10);
    private static readonly DateOnly AprilDay = new(2026, 4, 2);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly List<MonthlySummary> _summaries = [];
    private readonly Subcategory _expense = GetSubcategory(TransactionType.Expense);
    private readonly Subcategory _income = GetSubcategory(TransactionType.Income);
    private readonly RecalculateMonthlySummaryHandler _handler;

    public RecalculateMonthlySummaryHandlerTests() => _handler = new RecalculateMonthlySummaryHandler(_dbContext);

    [Fact]
    public async Task Should_CreateTheYearAndAddUpTheMonth_When_ThereIsNoSummary()
    {
        // Arrange
        Transaction expense = TransactionCommandData.GetPaidTransaction(_expense, MarchDay, 30m);
        Seed(
            expense,
            TransactionCommandData.GetPaidTransaction(_expense, new DateOnly(2026, 3, 31), 20m),
            TransactionCommandData.GetPaidTransaction(_income, new DateOnly(2026, 3, 1), 500m),
            TransactionCommandData.GetPaidTransaction(_expense, AprilDay, 7m),
            TransactionCommandData.GetPaidTransaction(_expense, new DateOnly(2025, 3, 10), 9m),
            TransactionCommandData.GetPendingExpense(_expense, MarchDay, 11m));

        // Act
        Result result = await Recalculate(expense);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _summaries.Should().HaveCount(12);
        AssertMonth(3, "USD", 500m, 50m);
        AssertMonth(4, "USD", 0m, 0m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_KeepTheSameTotals_When_TheEventIsRepeated()
    {
        // Arrange
        Transaction expense = TransactionCommandData.GetPaidTransaction(_expense, MarchDay, 30m);
        Seed(expense);
        await Recalculate(expense);
        Seed(expense);

        // Act
        await Recalculate(expense);

        // Assert
        _summaries.Should().HaveCount(12);
        AssertMonth(3, "USD", 0m, 30m);
    }

    [Fact]
    public async Task Should_AddUpEachCurrency_When_TheYearHasTwo()
    {
        // Arrange: the year already exists in USD
        _summaries.AddRange(MonthlySummary.Create(TransactionCommandData.UserId, 2026, "USD"));
        Transaction euros = TransactionCommandData.GetPaidTransaction(_expense, MarchDay, 40m, "EUR");
        Seed(euros, TransactionCommandData.GetPaidTransaction(_expense, MarchDay, 30m));

        // Act
        Result result = await Recalculate(euros);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _summaries.Should().HaveCount(24);
        AssertMonth(3, "EUR", 0m, 40m);
        AssertMonth(3, "USD", 0m, 30m);
    }

    [Fact]
    public async Task Should_LeaveTheMonthInZero_When_ItsOnlyPaymentWasUndoneBeforeProcessingTheEvents()
    {
        // Arrange: it was paid and undone before the job ran
        Transaction expense = TransactionCommandData.GetPaidTransaction(_expense, MarchDay, 30m);
        expense.UndoPayment(TransactionCommandData.Today, TransactionCommandData.UtcNow);

        // Act: first the paid event, then the unpaid one
        Seed(expense);
        Result paid = await Recalculate(expense);
        Seed(expense);
        Result unpaid = await Recalculate(expense, MarchDay);

        // Assert
        paid.IsSuccessful.Should().BeTrue();
        unpaid.IsSuccessful.Should().BeTrue();
        _summaries.Should().OnlyContain(x => x.TotalIncome == 0m && x.TotalExpense == 0m);
    }

    [Fact]
    public async Task Should_RecalculateBothMonths_When_ItWasPaidAgainInOtherMonth()
    {
        // Arrange: March still counts the payment that was undone
        _summaries.AddRange(MonthlySummary.Create(TransactionCommandData.UserId, 2026, "USD"));
        _summaries.Single(x => x.Month == 3).SetTotals(0m, 30m);
        Transaction expense = TransactionCommandData.GetPaidTransaction(_expense, AprilDay, 30m);
        Seed(expense);

        // Act
        await Recalculate(expense, MarchDay);

        // Assert
        AssertMonth(3, "USD", 0m, 0m);
        AssertMonth(4, "USD", 0m, 30m);
    }

    [Fact]
    public async Task Should_IgnoreOtherUsers_When_TheyPaidInTheSameMonth()
    {
        // Arrange
        Transaction expense = TransactionCommandData.GetPaidTransaction(_expense, MarchDay, 30m);
        Subcategory foreign = CategoryCommandData
            .GetCategory(TransactionCommandData.OtherUserId, "Transporte", TransactionType.Expense, "Peajes")
            .Subcategories.First();
        Seed(expense, TransactionCommandData.GetPaidTransaction(foreign, MarchDay, 99m));

        // Act
        await Recalculate(expense);

        // Assert
        AssertMonth(3, "USD", 0m, 30m);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_TransactionDoesNotExist()
    {
        // Arrange
        Seed();

        // Act
        Result result = await _handler.Handle(
            new RecalculateMonthlySummaryCommand(Guid.NewGuid(), null),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotFound);
    }

    private Task<Result> Recalculate(Transaction transaction, DateOnly? previousPaymentDate = null) =>
        _handler.Handle(
            new RecalculateMonthlySummaryCommand(transaction.Id, previousPaymentDate),
            CancellationToken.None);

    private void Seed(params Transaction[] transactions)
    {
        _dbContext.Seed(c => c.Transactions, transactions);
        DbSet<MonthlySummary> summaries = _dbContext.Seed(c => c.MonthlySummaries, _summaries);
        summaries
            .When(x => x.AddRange(Arg.Any<IEnumerable<MonthlySummary>>()))
            .Do(x => _summaries.AddRange(x.Arg<IEnumerable<MonthlySummary>>()));
    }

    private void AssertMonth(int month, string currencyCode, decimal totalIncome, decimal totalExpense)
    {
        MonthlySummary summary = _summaries.Single(x => x.Month == month && x.CurrencyCode == currencyCode);
        summary.TotalIncome.Should().Be(totalIncome);
        summary.TotalExpense.Should().Be(totalExpense);
    }

    private static Subcategory GetSubcategory(TransactionType type) => CategoryCommandData
        .GetCategory(TransactionCommandData.UserId, "Categoría", type, "Subcategoría")
        .Subcategories.First();
}
