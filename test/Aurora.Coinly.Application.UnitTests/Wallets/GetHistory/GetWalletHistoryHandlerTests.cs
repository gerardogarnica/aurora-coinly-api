using Aurora.Coinly.Application.UnitTests.Transactions;
using Aurora.Coinly.Application.Wallets.GetHistory;

namespace Aurora.Coinly.Application.UnitTests.Wallets.GetHistory;

public sealed class GetWalletHistoryHandlerTests
{
    private static readonly DateOnly From = new(2026, 3, 1);
    private static readonly DateOnly To = new(2026, 3, 31);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetWalletHistoryHandler _handler;

    public GetWalletHistoryHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _handler = new GetWalletHistoryHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnSignedAmountsAndCounterpart_When_PeriodHasOperations()
    {
        // Arrange: the savings wallet is renamed after the transfer
        Wallet bank = WalletCommandData.GetDailyWallet(WalletCommandData.UserId, 500m);
        Wallet savings = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        bank.TransferTo(savings, new Money(200m, Currency.Usd), new DateOnly(2026, 3, 10), WalletCommandData.UtcNow);
        bank.AdjustBalance(new Money(310m, Currency.Usd), "Intereses", new DateOnly(2026, 3, 15), WalletCommandData.UtcNow);
        savings.Update("Colchón", savings.Purpose, false, savings.Icon, savings.Color, null, WalletCommandData.UtcNow);
        Seed(bank, savings);

        // Act
        Result<IReadOnlyCollection<WalletOperationResponse>> result = await _handler.Handle(
            new GetWalletHistoryQuery(bank.Id, From, To),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Select(x => (x.Type, x.Description, x.Amount)).Should().Equal(
            (WalletHistoryType.InitialBalance, "Initial balance", 500m),
            (WalletHistoryType.Transfer, "Transfer", -200m),
            (WalletHistoryType.Adjustment, "Intereses", 10m));

        WalletOperationResponse transfer = result.Value.Single(x => x.Type is WalletHistoryType.Transfer);
        transfer.CounterpartWallet.Should().Be(new WalletOperationCounterpartResponse(savings.Id, "Colchón"));
        result.Value.First().CounterpartWallet.Should().BeNull();
    }

    [Fact]
    public async Task Should_ShowTheCurrentDescription_When_TransactionWasEdited()
    {
        // Arrange
        Wallet bank = WalletCommandData.GetDailyWallet(WalletCommandData.UserId, 500m);
        Subcategory subcategory = TransactionCommandData.GetSubcategory(WalletCommandData.UserId);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 10), bank);
        transaction.Update(
            "Gasolina",
            subcategory,
            transaction.TransactionDate,
            transaction.Amount,
            transaction.PaymentMethod,
            bank,
            null,
            WalletCommandData.Today,
            WalletCommandData.UtcNow);
        transaction.Void(new DateOnly(2026, 3, 15), WalletCommandData.UtcNow);
        Seed(bank);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result<IReadOnlyCollection<WalletOperationResponse>> result = await _handler.Handle(
            new GetWalletHistoryQuery(bank.Id, From, To),
            CancellationToken.None);

        // Assert
        result.Value.Select(x => (x.Type, x.Description, x.Amount)).Should().Equal(
            (WalletHistoryType.InitialBalance, "Initial balance", 500m),
            (WalletHistoryType.Expense, "Gasolina", -10m),
            (WalletHistoryType.Voided, "Gasolina", 10m));
    }

    [Fact]
    public async Task Should_ReturnOnlyThePeriod_When_ThereAreOlderOperations()
    {
        // Arrange
        Wallet bank = WalletCommandData.GetDailyWallet(WalletCommandData.UserId);
        bank.AdjustBalance(new Money(85m, Currency.Usd), null, new DateOnly(2026, 3, 15), WalletCommandData.UtcNow);
        Seed(bank);

        // Act
        Result<IReadOnlyCollection<WalletOperationResponse>> result = await _handler.Handle(
            new GetWalletHistoryQuery(bank.Id, new DateOnly(2026, 3, 10), To),
            CancellationToken.None);

        // Assert
        result.Value.Should().ContainSingle().Which.Amount.Should().Be(-15m);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet bank = WalletCommandData.GetDailyWallet(WalletCommandData.OtherUserId);
        Seed(bank);

        // Act
        Result<IReadOnlyCollection<WalletOperationResponse>> result = await _handler.Handle(
            new GetWalletHistoryQuery(bank.Id, From, To),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
    }

    private void Seed(params Wallet[] wallets)
    {
        _dbContext.Seed(c => c.Transactions);
        _dbContext.Seed(c => c.Wallets, wallets);
        _dbContext.Seed(c => c.WalletHistories, wallets.SelectMany(x => x.Operations));
    }
}
