using Aurora.Coinly.Application.Dashboard.Get;

namespace Aurora.Coinly.Application.UnitTests.Dashboard.Get;

public sealed class GetDashboardHandlerTests
{
    private static readonly DateOnly Today = DashboardQueryData.Today;
    private static readonly DateOnly PurchaseDate = new(2027, 3, 2);
    private static readonly DateOnly DueDate = new(2027, 3, 25);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly List<Wallet> _wallets = [];
    private readonly List<Transaction> _transactions = [];
    private readonly List<Category> _categories = [];
    private readonly Category _food;
    private readonly PaymentMethod _visa = DashboardQueryData.GetCard("Visa");
    private readonly PaymentMethod _diners = DashboardQueryData.GetCard("Diners");
    private readonly GetDashboardHandler _handler;

    public GetDashboardHandlerTests()
    {
        IUserContext userContext = Substitute.For<IUserContext>();
        userContext.UserId.Returns(DashboardQueryData.UserId);
        _dateTimeService.Today.Returns(Today);
        _dbContext.Seed(c => c.Wallets, _wallets);
        _dbContext.Seed(c => c.Transactions, _transactions);
        _dbContext.Seed(c => c.Categories, _categories);
        _food = AddCategory("Alimentación");
        _handler = new GetDashboardHandler(_dbContext, userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_SubtractTheDebtOfEveryCard_When_ThereAreSeveral()
    {
        // Arrange
        AddWallet("Banco", 800m);
        AddWallet("Efectivo", 50m);
        AddWallet("Emergencias", 1000m, purpose: SavingsPurpose.EmergencyFund);
        AddExpense(80m, DashboardQueryData.GetCard("American"));
        AddExpense(200m, _visa);
        AddExpense(100m, _visa);
        AddExpense(120m, _diners);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        DashboardCurrencyResponse usd = dashboard.Currencies.Should().ContainSingle().Subject;
        (usd.Currency, usd.Balance, usd.Owed, usd.Remaining, usd.Saved).Should().Be(("USD", 850m, 500m, 350m, 1000m));
        usd.Debts.Select(x => (x.Name, x.Amount)).Should().Equal(("Visa", 300m), ("Diners", 120m), ("American", 80m));
        usd.Debts.First().PaymentMethodId.Should().Be(_visa.Id);
    }

    [Fact]
    public async Task Should_CountEveryPendingExpense_When_TheyAreOverdueFarAwayOrOnAnArchivedCard()
    {
        // Arrange
        AddWallet("Banco", 100m);
        AddExpense(10m, _visa, Today.AddYears(-2));
        AddExpense(20m, _visa, Today.AddMonths(6));
        AddExpense(300m, _diners);
        _diners.Archive(DashboardQueryData.UtcNow);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        DashboardCurrencyResponse usd = dashboard.Currencies.Should().ContainSingle().Subject;
        (usd.Owed, usd.Remaining).Should().Be((330m, -230m));
        usd.Debts.Select(x => (x.Name, x.Amount)).Should().Equal(("Diners", 300m), ("Visa", 30m));
    }

    [Fact]
    public async Task Should_KeepWhatRemains_When_ACreditExpenseIsPaid()
    {
        // Arrange
        Wallet bank = AddWallet("Banco", 850m);
        Transaction expense = AddExpense(300m, _visa);
        AddExpense(200m, _diners);
        expense.Pay(bank, Today, DashboardQueryData.UtcNow);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        DashboardCurrencyResponse usd = dashboard.Currencies.Should().ContainSingle().Subject;
        (usd.Balance, usd.Owed, usd.Remaining).Should().Be((550m, 200m, 350m));
        usd.Debts.Should().ContainSingle(x => x.Name == "Diners");
    }

    [Fact]
    public async Task Should_IgnoreVoidedAndPlanned_When_AddingUpTheDebt()
    {
        // Arrange
        AddWallet("Banco", 850m);
        AddExpense(300m, _visa).Void(Today, DashboardQueryData.UtcNow);
        _transactions.Add(DashboardQueryData.GetPlanned(_food, "Cena", 40m, Today, _visa));

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        DashboardCurrencyResponse usd = dashboard.Currencies.Should().ContainSingle().Subject;
        (usd.Balance, usd.Owed, usd.Remaining).Should().Be((850m, 0m, 850m));
        usd.Debts.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_SeparateCurrencies_When_OneOnlyHasDebt()
    {
        // Arrange
        AddWallet("Banco", 850m);
        AddExpense(40m, _visa, currencyCode: "EUR");

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        dashboard.Currencies
            .Select(x => (x.Currency, x.Balance, x.Owed, x.Remaining, x.Saved))
            .Should().Equal(("EUR", 0m, 40m, -40m, 0m), ("USD", 850m, 0m, 850m, 0m));
    }

    [Fact]
    public async Task Should_ShowACurrency_When_ItOnlyHasSavings()
    {
        // Arrange
        AddWallet("Viaje", 70m, "EUR", SavingsPurpose.General);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        DashboardCurrencyResponse eur = dashboard.Currencies.Should().ContainSingle().Subject;
        (eur.Currency, eur.Balance, eur.Remaining, eur.Saved).Should().Be(("EUR", 0m, 0m, 70m));
    }

    [Fact]
    public async Task Should_SubtractAWalletBelowZero_When_AddingUpTheBalance()
    {
        // Arrange
        AddWallet("Banco", 100m);
        Wallet overdrawn = AddWallet("Efectivo", 10m);
        AddExpense(40m, DashboardQueryData.GetCashMethod(overdrawn));

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        dashboard.Currencies.Should().ContainSingle().Which.Balance.Should().Be(70m);
    }

    [Fact]
    public async Task Should_ShowActiveWalletsByName_When_OneIsArchived()
    {
        // Arrange
        Wallet savings = AddWallet("Emergencias", 1000m, purpose: SavingsPurpose.EmergencyFund);
        AddWallet("Banco", 800m);
        AddWallet("Antiguo", 0m).Archive(DashboardQueryData.UtcNow);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        dashboard.Wallets.Select(x => x.Name).Should().Equal("Banco", "Emergencias");
        dashboard.Wallets.First().Purpose.Should().BeNull();
        dashboard.Wallets.Last().Should().Be(new DashboardWalletResponse(
            savings.Id,
            "Emergencias",
            "USD",
            1000m,
            WalletType.Savings,
            SavingsPurpose.EmergencyFund,
            DashboardQueryData.IconValue,
            DashboardQueryData.ColorValue));
    }

    [Fact]
    public async Task Should_ReturnEmptyLists_When_OnlyOtherUserHasData()
    {
        // Arrange
        Category category = DashboardQueryData.GetCategory("Otra", userId: DashboardQueryData.OtherUserId);
        PaymentMethod card = DashboardQueryData.GetCard("Visa", DashboardQueryData.OtherUserId);
        _categories.Add(category);
        _wallets.Add(DashboardQueryData.GetWallet("Banco", 100m, userId: DashboardQueryData.OtherUserId));
        _transactions.Add(DashboardQueryData.GetExpense(category, card, 10m, PurchaseDate));
        _transactions.Add(DashboardQueryData.GetPlanned(category, "Cena", 10m, Today));

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        dashboard.Currencies.Should().BeEmpty();
        dashboard.Upcoming.Should().BeEmpty();
        dashboard.Wallets.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_AddUpPurchasesByCategory_When_SomeAreStillPending()
    {
        // Arrange
        PaymentMethod cash = DashboardQueryData.GetCashMethod(AddWallet("Efectivo", 1000m));
        Category transport = AddCategory("Transporte");
        AddExpense(60m, cash, category: transport);
        AddExpense(200m, cash);
        AddExpense(100m, _visa);
        AddExpense(500m, _visa).Void(Today, DashboardQueryData.UtcNow);
        _transactions.Add(DashboardQueryData.GetPlanned(_food, "Cena", 40m, Today));
        _transactions.Add(DashboardQueryData.GetIncome(AddCategory("Salario", TransactionType.Income), _wallets[0], 900m, Today));

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        DashboardCurrencyResponse usd = dashboard.Currencies.Should().ContainSingle().Subject;
        usd.Spent.Should().Be(360m);
        usd.Categories.Should().Equal(
            new DashboardCategorySpendingResponse(
                _food.Id,
                "Alimentación",
                DashboardQueryData.IconValue,
                DashboardQueryData.ColorValue,
                300m),
            new DashboardCategorySpendingResponse(
                transport.Id,
                "Transporte",
                DashboardQueryData.IconValue,
                DashboardQueryData.ColorValue,
                60m));
    }

    [Fact]
    public async Task Should_CountByPurchaseDate_When_AnExpenseIsPaidInOtherMonth()
    {
        // Arrange
        Wallet bank = AddWallet("Banco", 1000m);
        AddExpense(90m, _visa, new DateOnly(2027, 2, 28)).Pay(bank, Today, DashboardQueryData.UtcNow);
        AddExpense(30m, _visa, new DateOnly(2027, 3, 1)).Pay(bank, Today, DashboardQueryData.UtcNow);
        AddExpense(20m, _visa, new DateOnly(2027, 3, 31));
        AddExpense(70m, _visa, new DateOnly(2027, 4, 1));

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        dashboard.Currencies.Should().ContainSingle().Which.Spent.Should().Be(50m);
    }

    [Fact]
    public async Task Should_ShowEveryCategory_When_ThereAreManyAndOneIsArchived()
    {
        // Arrange
        for (int i = 1; i <= 14; i++)
        {
            AddExpense(i, _visa, category: AddCategory($"Categoría {i:00}"));
        }

        _categories[^1].Archive(DashboardQueryData.UtcNow);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        DashboardCurrencyResponse usd = dashboard.Currencies.Should().ContainSingle().Subject;
        usd.Spent.Should().Be(105m);
        usd.Categories.Should().HaveCount(14);
        usd.Categories.First().Name.Should().Be("Categoría 14");
    }

    [Fact]
    public async Task Should_CountInTheNewCategory_When_ASubcategoryWasMoved()
    {
        // Arrange
        Category vehicle = AddCategory("Vehículo");
        Category transport = DashboardQueryData.GetCategory("Transporte", subcategoryName: "Peajes");
        _categories.Add(transport);
        AddExpense(10m, _visa, category: transport);
        transport.MoveSubcategory(transport.Subcategories.First().Id, vehicle, DashboardQueryData.UtcNow);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        dashboard.Currencies.Should().ContainSingle()
            .Which.Categories.Should().ContainSingle()
            .Which.CategoryId.Should().Be(vehicle.Id);
    }

    [Fact]
    public async Task Should_SeparateSpendingByCurrency_When_ACategoryHasTwo()
    {
        // Arrange
        PaymentMethod cash = DashboardQueryData.GetCashMethod(AddWallet("Euros", 100m, "EUR"));
        AddWallet("Banco", 1000m);
        AddExpense(25m, cash, currencyCode: "EUR");
        AddExpense(360m, _visa);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        dashboard.Currencies.Select(x => (x.Currency, x.Spent)).Should().Equal(("EUR", 25m), ("USD", 360m));
        dashboard.Currencies.Should().OnlyContain(x => x.Categories.Single().CategoryId == _food.Id);
    }

    [Fact]
    public async Task Should_ShowACurrency_When_ItOnlyHasSpending()
    {
        // Arrange: the wallet it was paid from is archived
        Wallet cash = DashboardQueryData.GetWallet("Euros", 25m, "EUR");
        AddExpense(25m, DashboardQueryData.GetCashMethod(cash), currencyCode: "EUR");

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        DashboardCurrencyResponse eur = dashboard.Currencies.Should().ContainSingle().Subject;
        (eur.Currency, eur.Balance, eur.Owed, eur.Spent).Should().Be(("EUR", 0m, 0m, 25m));
    }

    [Fact]
    public async Task Should_ShowZeroSpent_When_NothingWasBoughtThisMonth()
    {
        // Arrange
        AddWallet("Banco", 100m);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        DashboardCurrencyResponse usd = dashboard.Currencies.Should().ContainSingle().Subject;
        usd.Spent.Should().Be(0m);
        usd.Categories.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_UseTheMonthOfTheLocalDate_When_ItIsAlreadyOtherMonthInUtc()
    {
        // Arrange
        _dateTimeService.Today.Returns(new DateOnly(2027, 4, 1));
        AddExpense(80m, _visa, new DateOnly(2027, 3, 31));
        AddExpense(15m, _visa, new DateOnly(2027, 4, 1));

        // Act
        DashboardResponse local = await GetDashboardAsync(new DateOnly(2027, 3, 31));
        DashboardResponse utc = await GetDashboardAsync();

        // Assert
        local.Today.Should().Be(new DateOnly(2027, 3, 31));
        local.Currencies.Should().ContainSingle().Which.Spent.Should().Be(80m);
        utc.Today.Should().Be(new DateOnly(2027, 4, 1));
        utc.Currencies.Should().ContainSingle().Which.Spent.Should().Be(15m);
    }

    [Fact]
    public async Task Should_MixCardPaymentsAndPlanned_When_ShowingWhatIsComing()
    {
        // Arrange
        Category salary = AddCategory("Salario", TransactionType.Income);
        Transaction planned = AddPlanned("Sueldo", new DateOnly(2027, 3, 30), 1000m, salary);
        AddExpense(100m, _visa, new DateOnly(2027, 3, 1));
        AddExpense(100m, _visa, new DateOnly(2027, 3, 2));
        AddExpense(100m, _visa, new DateOnly(2027, 3, 9));

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        dashboard.Upcoming.Should().HaveCount(2);

        DashboardUpcomingResponse payment = dashboard.Upcoming.First();
        (payment.Kind, payment.Date, payment.IsOverdue).Should().Be((DashboardUpcomingKind.CreditPayment, DueDate, false));
        payment.Amounts.Should().Equal(new DashboardAmountResponse("USD", 300m));
        payment.PaymentMethod.Should().Be(new DashboardPaymentMethodResponse(_visa.Id, "Visa"));
        payment.Planned.Should().BeNull();

        DashboardUpcomingResponse income = dashboard.Upcoming.Last();
        (income.Kind, income.Date, income.IsOverdue)
            .Should().Be((DashboardUpcomingKind.Planned, new DateOnly(2027, 3, 30), false));
        income.Amounts.Should().Equal(new DashboardAmountResponse("USD", 1000m));
        income.PaymentMethod.Should().BeNull();
        income.Planned.Should().Be(new DashboardPlannedResponse(
            planned.Id,
            "Sueldo",
            TransactionType.Income,
            new DashboardPlannedCategoryResponse(
                salary.Id,
                "Salario",
                DashboardQueryData.IconValue,
                DashboardQueryData.ColorValue)));
    }

    [Fact]
    public async Task Should_ShowOverdueFirst_When_ThereAreSome()
    {
        // Arrange
        AddExpense(300m, _visa);
        AddExpense(90m, _visa, new DateOnly(2025, 3, 2));
        AddPlanned("Seguro", new DateOnly(2027, 3, 8));
        AddPlanned("Cena", Today);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        dashboard.Upcoming.Select(x => (x.Date, x.Amounts.Single().Amount, x.IsOverdue)).Should().Equal(
            (new DateOnly(2025, 3, 25), 90m, true),
            (new DateOnly(2027, 3, 8), 10m, true),
            (Today, 10m, false),
            (DueDate, 300m, false));
    }

    [Fact]
    public async Task Should_NotShowAPaymentAsOverdue_When_ItIsDueToday()
    {
        // Arrange
        AddExpense(300m, _visa);

        // Act
        DashboardResponse dueToday = await GetDashboardAsync(DueDate);
        DashboardResponse dueYesterday = await GetDashboardAsync(DueDate.AddDays(1));

        // Assert
        dueToday.Upcoming.Should().ContainSingle().Which.IsOverdue.Should().BeFalse();
        dueYesterday.Upcoming.Should().ContainSingle().Which.IsOverdue.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ShowUntilSixtyDaysAhead_When_ThereIsMoreLater()
    {
        // Arrange
        AddPlanned("Último día", new DateOnly(2027, 5, 9));
        AddPlanned("Un día después", new DateOnly(2027, 5, 10));
        AddExpense(300m, _visa);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();
        DashboardResponse sixtyDaysBefore = await GetDashboardAsync(DueDate.AddDays(-60));
        DashboardResponse sixtyOneDaysBefore = await GetDashboardAsync(DueDate.AddDays(-61));

        // Assert
        dashboard.Upcoming.Select(x => x.Date).Should().Equal(DueDate, new DateOnly(2027, 5, 9));
        sixtyDaysBefore.Upcoming.Should().ContainSingle();
        sixtyOneDaysBefore.Upcoming.Should().BeEmpty();
        sixtyOneDaysBefore.Currencies.Should().ContainSingle().Which.Owed.Should().Be(300m);
    }

    [Fact]
    public async Task Should_GroupByCardAndDueDate_When_TheyShareTheDate()
    {
        // Arrange
        AddPlanned("Arriendo", DueDate);
        AddExpense(300m, _visa);
        AddExpense(40m, _visa, currencyCode: "EUR");
        AddExpense(120m, _diners);

        // Act
        DashboardResponse dashboard = await GetDashboardAsync();

        // Assert
        dashboard.Upcoming.Should().OnlyContain(x => x.Date == DueDate);
        dashboard.Upcoming.Select(x => x.PaymentMethod?.Name).Should().Equal("Diners", "Visa", null);
        dashboard.Upcoming.ElementAt(1).Amounts.Should().Equal(
            new DashboardAmountResponse("EUR", 40m),
            new DashboardAmountResponse("USD", 300m));
    }

    [Fact]
    public async Task Should_ReduceThePayment_When_OneOfItsPurchasesIsPaid()
    {
        // Arrange
        Wallet bank = AddWallet("Banco", 1000m);
        Transaction first = AddExpense(100m, _visa);
        Transaction second = AddExpense(200m, _visa);
        first.Pay(bank, Today, DashboardQueryData.UtcNow);

        // Act
        DashboardResponse partlyPaid = await GetDashboardAsync();
        second.Pay(bank, Today, DashboardQueryData.UtcNow);
        DashboardResponse paid = await GetDashboardAsync();

        // Assert
        partlyPaid.Upcoming.Should().ContainSingle().Which.Amounts.Single().Amount.Should().Be(200m);
        paid.Upcoming.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_AddItToTheCardPayment_When_APlannedExpenseIsConfirmed()
    {
        // Arrange
        AddExpense(300m, _visa);
        Transaction planned = AddPlanned("Cena", Today, 40m, paymentMethod: _visa);

        // Act
        DashboardResponse before = await GetDashboardAsync();
        planned.Confirm(Today, 50m, null, null, DashboardQueryData.UtcNow);
        DashboardResponse after = await GetDashboardAsync();

        // Assert
        before.Upcoming.Select(x => x.Amounts.Single().Amount).Should().Equal(40m, 300m);
        after.Upcoming.Should().ContainSingle().Which.Amounts.Single().Amount.Should().Be(350m);
    }

    private async Task<DashboardResponse> GetDashboardAsync(DateOnly? today = null)
    {
        Result<DashboardResponse> result = await _handler.Handle(new GetDashboardQuery(today), CancellationToken.None);

        result.IsSuccessful.Should().BeTrue();

        return result.Value;
    }

    private Wallet AddWallet(
        string name,
        decimal balance,
        string currencyCode = "USD",
        SavingsPurpose? purpose = null)
    {
        Wallet wallet = DashboardQueryData.GetWallet(name, balance, currencyCode, purpose);
        _wallets.Add(wallet);

        return wallet;
    }

    private Category AddCategory(string name, TransactionType type = TransactionType.Expense)
    {
        Category category = DashboardQueryData.GetCategory(name, type);
        _categories.Add(category);

        return category;
    }

    private Transaction AddPlanned(
        string description,
        DateOnly date,
        decimal amount = 10m,
        Category? category = null,
        PaymentMethod? paymentMethod = null)
    {
        Transaction planned = DashboardQueryData.GetPlanned(category ?? _food, description, amount, date, paymentMethod);
        _transactions.Add(planned);

        return planned;
    }

    private Transaction AddExpense(
        decimal amount,
        PaymentMethod paymentMethod,
        DateOnly? date = null,
        Category? category = null,
        string currencyCode = "USD")
    {
        Transaction expense = DashboardQueryData.GetExpense(
            category ?? _food,
            paymentMethod,
            amount,
            date ?? PurchaseDate,
            currencyCode);
        _transactions.Add(expense);

        return expense;
    }
}
