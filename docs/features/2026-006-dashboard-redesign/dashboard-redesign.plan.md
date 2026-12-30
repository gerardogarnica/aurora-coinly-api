# Reingeniería del dashboard — Plan de implementación

**Fecha:** 2026-12-29
**Estado:** Implementado
**Tickets:** COI-25, COI-26, COI-27
**Rama:** `feature/dashboard-redesign` · **PR:** #18
**Spec:** `docs/features/2026-006-dashboard-redesign/dashboard-redesign.design.md`

**Objetivo:** que `GET /dashboard` diga, en una sola llamada y por moneda, cuánto queda de verdad, en qué se fue el dinero este mes y qué viene en los próximos 60 días.

**Arquitectura:** una consulta nueva, `Dashboard/Get`, hace cinco consultas en secuencia con `ICoinlyDbContext` y calcula las cifras cada vez, sin guardar nada. La deuda y los pagos que vienen salen de los mismos pendientes, y el gasto reutiliza `GetPurchases`, como los presupuestos. Con eso sobran el agregado `MonthlySummary`, su recálculo, los dos eventos de pago y la factoría de contextos.

## Restricciones globales

- Reglas de `CLAUDE.md` y de `.claude/rules/` (en especial `ef-core-queries.md` y `unit-tests.md`): warnings como errores, handlers y validators `internal sealed`, filtro por `UserId`, `IDateTimeService` en lugar de `DateTime.UtcNow`, `Result` en lugar de excepciones.
- Cada tarea se implementa siguiendo la skill indicada en su línea **Skill:**. Invócala (Skill tool) antes de escribir el código de la tarea, aunque empieces sin contexto. Los tests de Application siguen `.claude/rules/unit-tests.md`, porque la skill `unit-testing` solo cubre Domain.
- Las rules y las skills describen el resumen mensual, los eventos de pago y la factoría de contextos hasta la tarea 9. Si contradicen este plan, manda el plan.
- Se ejecuta con la skill `execute-plan`. Aprobar el plan (`**Estado:** Aprobado`) autoriza un commit por tarea; nunca push ni PR sin que el usuario lo pida.
- **Antes de la tarea 1** hay documentos sin commitear: `docs/features/2026-006-dashboard-redesign/` y `docs/README.md`. Pregunta al usuario si van en un commit de documentación propio.
- La rama sale de `origin/staging`.
- Los commits añaden los ficheros uno por uno (`git add <fichero>`; `git rm <fichero>` para los borrados), nunca `git add -A` ni `git add .`. Los mensajes terminan con las líneas de atribución que indique la sesión.
- **No entran en ningún commit** `docs/reviews/short-term-remediation.md`, `docs/Egresos_clasificados.xlsx` (nunca se versiona, y el repo es público: ningún dato suyo va en código ni documentos), `src/Aurora.Coinly.Api/appsettings.Development.json` ni `.claude/settings.local.json`.
- **Cómo leer el código:** los ficheros nuevos están completos. Los cambios van en bloques `diff`: se quitan las líneas con `-` y se añaden las líneas con `+`. Cada `diff` parte del fichero tal como lo dejó la tarea anterior.
- **El código ya se probó** el 2026-12-29 en una copia del repo, desde `staging` en `fa28fe1`: los tests de cada tarea, la migración en una base desechable y los criterios por HTTP con el script de la verificación final (40 comprobaciones). Los números de tests son los de esa copia: si `staging` ha avanzado, pueden ser mayores.
- La solución completa compila y pasa sus tests al final de cada tarea.
- Cada tarea dice cómo fallan sus tests antes de implementar. Si el fallo es otro, para.
- Si `dotnet build` falla con `MSB3021`/`MSB3027`, la API está corriendo: pide que la detengan. No pares los contenedores `Aurora.Coinly.*` del usuario; las pruebas de este plan usan una base y un puerto propios.

## Mapa de ficheros

| Fichero | Acción | Responsabilidad | Tareas |
|---|---|---|---|
| `.claude/agents/code-reviewer.md` | Modificar | Ejemplo de evento y acceso a datos sin la factoría | 9 |
| `.claude/rules/architecture-tests.md` | Modificar | Las reglas de manejadores de eventos admiten que no haya ninguno | 9 |
| `.claude/rules/concurrency.md` | Modificar | Sin `MonthlySummary` entre los agregados sin token | 9 |
| `.claude/rules/domain-events-outbox.md` | Modificar | Ningún evento tiene manejador hoy | 9 |
| `.claude/rules/domain-model.md` | Modificar | Las monedas nunca se suman ni se convierten | 9 |
| `.claude/rules/ef-core-queries.md` | Modificar | Consultas en secuencia y `GetPurchases` compartida | 9 |
| `.claude/rules/unit-tests.md` | Modificar | Sin la factoría de contextos | 9 |
| `.claude/skills/backlog/SKILL.md` | Modificar | Ejemplo de regla fija del producto | 9 |
| `.claude/skills/create-feature/SKILL.md` | Modificar | Consultas en secuencia, cifras sin eventos y ejemplo de manejador | 9 |
| `.claude/skills/create-feature/references/query-slice.md` | Modificar | El dashboard ya sigue la forma de respuesta por caso de uso | 9 |
| `.claude/skills/domain-entity/SKILL.md` | Modificar | Ejemplo de evento | 9 |
| `.claude/skills/domain-entity/references/aggregate-root.md` | Modificar | Sin la excepción de `MonthlySummary` | 9 |
| `.claude/skills/domain-entity/references/errors-and-events.md` | Modificar | Ejemplo de evento | 9 |
| `.claude/skills/domain-entity/references/value-objects.md` | Modificar | Ejemplo de uso de `.Value` | 9 |
| `.claude/skills/story/SKILL.md` | Modificar | Las cifras cambian al momento | 9 |
| `.claude/skills/unit-testing/SKILL.md` | Modificar | Ejemplo de comprobación de un evento | 9 |
| `CLAUDE.md` | Modificar | Eventos sin manejadores y consultas en secuencia | 9 |
| `README.md` | Modificar | Dashboard nuevo, outbox y roadmap | 9 |
| `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` | Modificar | Petición de ejemplo con `today` | 5 |
| `src/Aurora.Coinly.Api/Endpoints/Dashboard/GetDashboard.cs` | Modificar | Endpoint, con `today` opcional | 5 |
| `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs` | Modificar | Sin `MonthlySummaries` | 6 |
| `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContextFactory.cs` | Borrar | Solo la usaba la consulta anterior | 5 |
| `src/Aurora.Coinly.Application/Abstractions/Validations/LocalDateRuleExtensions.cs` | Crear | Regla `MustBeLocalToday`: un día de margen respecto a UTC | 1 |
| `src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs` | Borrar | Respuesta anterior | 5 |
| `src/Aurora.Coinly.Application/Dashboard/Get/DashboardResponse.cs` | Crear | Respuesta: monedas, lo que viene y wallets | 2, 3, 4 |
| `src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardHandler.cs` | Crear | Las cinco consultas y el cálculo de las cifras | 2, 3, 4 |
| `src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardQuery.cs` | Crear | Consulta con la fecha de la persona | 2 |
| `src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardValidator.cs` | Crear | Valida la fecha | 2 |
| `src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs` | Borrar | Consulta anterior | 5 |
| `src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryQuery.cs` | Borrar | Consulta anterior | 5 |
| `src/Aurora.Coinly.Application/GlobalUsings.cs` | Modificar | Sin los espacios de nombres eliminados | 6 |
| `src/Aurora.Coinly.Application/Summary/GetListByYear/GetSummaryListByYearHandler.cs` | Borrar | Consulta anual sin endpoint | 6 |
| `src/Aurora.Coinly.Application/Summary/GetListByYear/GetSummaryListByYearQuery.cs` | Borrar | Consulta anual sin endpoint | 6 |
| `src/Aurora.Coinly.Application/Summary/MonthlySummaryModel.cs` | Borrar | Respuesta de la consulta anual | 6 |
| `src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryCommand.cs` | Borrar | Recálculo del resumen | 6 |
| `src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryHandler.cs` | Borrar | Recálculo del resumen | 6 |
| `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdValidator.cs` | Modificar | Usa la regla común | 1 |
| `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListValidator.cs` | Modificar | Usa la regla común | 1 |
| `src/Aurora.Coinly.Application/Transactions/Process/UpdateSummaryOnTransactionPaidEventHandler.cs` | Borrar | Lanzaba el recálculo al pagar | 6 |
| `src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateSummaryOnTransactionUnpaidEventHandler.cs` | Borrar | Lanzaba el recálculo al deshacer o anular | 6 |
| `src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs` | Borrar | Agregado del resumen | 8 |
| `src/Aurora.Coinly.Domain/Transactions/Events/TransactionPaidEvent.cs` | Borrar | Evento sin manejador | 7 |
| `src/Aurora.Coinly.Domain/Transactions/Events/TransactionUnpaidEvent.cs` | Borrar | Evento sin manejador | 7 |
| `src/Aurora.Coinly.Domain/Transactions/Transaction.cs` | Modificar | Deja de publicar los dos eventos | 7 |
| `src/Aurora.Coinly.Infrastructure/Configurations/MonthlySummaryConfiguration.cs` | Borrar | Mapeo del resumen | 8 |
| `src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs` | Modificar | Sin el índice por fecha de pago | 8 |
| `src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs` | Modificar | Sin `MonthlySummaries` | 8 |
| `src/Aurora.Coinly.Infrastructure/Database/CoinlyDbContextFactory.cs` | Borrar | Implementación de la factoría | 5 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RemoveMonthlySummary.Designer.cs` | Crear | Generado por EF | 8 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RemoveMonthlySummary.cs` | Crear | Elimina la tabla y el índice | 8 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs` | Modificar | Generado por EF | 8 |
| `src/Aurora.Coinly.Infrastructure/DependencyInjection.cs` | Modificar | Sin el registro de la factoría | 5 |
| `test/Aurora.Coinly.Application.UnitTests/Abstractions/Validations/LocalDateRuleExtensionsTests.cs` | Crear | Tests de la regla común | 1 |
| `test/Aurora.Coinly.Application.UnitTests/Dashboard/DashboardQueryData.cs` | Crear | Datos de los tests, con fecha fija del 10 de marzo de 2027 | 2, 3 |
| `test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardHandlerTests.cs` | Crear | Tests de los criterios de las tres historias | 2, 3, 4 |
| `test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardValidatorTests.cs` | Crear | Tests de la fecha | 2 |
| `test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs` | Borrar | Tests de la consulta anterior | 5 |
| `test/Aurora.Coinly.Application.UnitTests/Summary/RecalculateMonth/RecalculateMonthlySummaryHandlerTests.cs` | Borrar | Tests del recálculo | 6 |
| `test/Aurora.Coinly.ArchitectureTests/ApplicationLayerTests.cs` | Modificar | Admite que ningún evento tenga manejador | 6 |
| `test/Aurora.Coinly.Domain.UnitTests/Summary/MonthlySummaryTests.cs` | Borrar | Tests del agregado | 8 |
| `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` | Modificar | Una transacción no publica eventos | 7 |

## Tareas

### Tarea 1: regla común para la fecha de la persona

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Abstractions/Validations/LocalDateRuleExtensions.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListValidator.cs`
- Test, crear: `test/Aurora.Coinly.Application.UnitTests/Abstractions/Validations/LocalDateRuleExtensionsTests.cs`

La validación de `today` está repetida en las dos consultas de transacciones, y el dashboard la necesita también (supuesto 8 del spec). Pasa a una extensión de `Abstractions/Validations`, como `MustBeNearbyMonth`. `TransactionQueryValidatorTests` no cambia y tiene que seguir pasando.

- [x] Escribir los tests que fallan

`test/Aurora.Coinly.Application.UnitTests/Abstractions/Validations/LocalDateRuleExtensionsTests.cs`:

```csharp
using Aurora.Coinly.Application.Abstractions.Validations;
using FluentValidation;

namespace Aurora.Coinly.Application.UnitTests.Abstractions.Validations;

public sealed class LocalDateRuleExtensionsTests
{
    private static readonly DateOnly UtcToday = new(2027, 4, 1);

    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();

    public LocalDateRuleExtensionsTests() => _dateTimeService.Today.Returns(UtcToday);

    [Theory]
    [InlineData(null, true)]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void Should_AcceptTheLocalDayOfAnyTimeZone_When_ValidatingADate(int? daysFromToday, bool isValid)
    {
        // Arrange
        DateOnly? today = daysFromToday is null ? null : UtcToday.AddDays(daysFromToday.Value);
        var validator = new InlineValidator<DateHolder>();
        validator.RuleFor(x => x.Today).MustBeLocalToday(_dateTimeService);

        // Act & Assert
        validator.Validate(new DateHolder(today)).IsValid.Should().Be(isValid);
    }

    private sealed record DateHolder(DateOnly? Today);
}
```

- [x] Verlos fallar: `dotnet build "Aurora Coinly.slnx"` → no compila: `CS1061`
- [x] Implementar

`src/Aurora.Coinly.Application/Abstractions/Validations/LocalDateRuleExtensions.cs`:

```csharp
namespace Aurora.Coinly.Application.Abstractions.Validations;

internal static class LocalDateRuleExtensions
{
    // Today is in UTC, so the person's local day can be yesterday or tomorrow. Without a date, the handler uses UTC
    internal static IRuleBuilderOptions<T, DateOnly?> MustBeLocalToday<T>(
        this IRuleBuilder<T, DateOnly?> ruleBuilder,
        IDateTimeService dateTimeService) =>
        ruleBuilder
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today.AddDays(1));
}
```

`src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdValidator.cs` (cambios):

```diff
@@ -4,9 +4,6 @@ internal sealed class GetTransactionByIdValidator : AbstractValidator<GetTransac
 {
     public GetTransactionByIdValidator(IDateTimeService dateTimeService)
     {
-        // Today is in UTC, so the person's local day can be yesterday or tomorrow
-        RuleFor(x => x.Today)
-            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
-            .LessThanOrEqualTo(_ => dateTimeService.Today.AddDays(1));
+        RuleFor(x => x.Today).MustBeLocalToday(dateTimeService);
     }
 }
```

`src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListValidator.cs` (cambios):

```diff
@@ -4,9 +4,6 @@ internal sealed class GetTransactionListValidator : AbstractValidator<GetTransac
 {
     public GetTransactionListValidator(IDateTimeService dateTimeService)
     {
-        // Today is in UTC, so the person's local day can be yesterday or tomorrow
-        RuleFor(x => x.Today)
-            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
-            .LessThanOrEqualTo(_ => dateTimeService.Today.AddDays(1));
+        RuleFor(x => x.Today).MustBeLocalToday(dateTimeService);
     }
 }
```

- [x] Verlos pasar: `dotnet build "Aurora Coinly.slnx"` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "*.LocalDateRuleExtensionsTests" --filter-class "*.TransactionQueryValidatorTests"` → 12 tests, 0 fallos
- [x] Ver pasar todos los tests: `dotnet build "Aurora Coinly.slnx"` → 0 errores y 0 warnings; `dotnet test "Aurora Coinly.slnx" --no-build` → 830 tests, 0 fallos
- [x] Commit: `Share the rule that validates the local date` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Abstractions/Validations/LocalDateRuleExtensions.cs
git add src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdValidator.cs
git add src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListValidator.cs
git add test/Aurora.Coinly.Application.UnitTests/Abstractions/Validations/LocalDateRuleExtensionsTests.cs
git add docs/features/2026-006-dashboard-redesign/dashboard-redesign.plan.md
git commit -m "Share the rule that validates the local date"
```

### Tarea 2: consulta del dashboard con lo que queda en cada moneda

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Dashboard/Get/DashboardResponse.cs`
- Crear: `src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardQuery.cs`
- Crear: `src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardValidator.cs`
- Test, crear: `test/Aurora.Coinly.Application.UnitTests/Dashboard/DashboardQueryData.cs`
- Test, crear: `test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardHandlerTests.cs`
- Test, crear: `test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardValidatorTests.cs`

COI-25. Crea la consulta nueva en `Dashboard/Get/`, junto a la anterior, que sigue en uso hasta la tarea 5. `Spent`, `Categories` y `Upcoming` se añaden en las tareas 3 y 4. La consulta de pendientes agrupa por vencimiento desde ya, porque la tarea 4 usa las mismas filas: así la deuda y los pagos no pueden contradecirse.

- [x] Escribir los tests que fallan

`test/Aurora.Coinly.Application.UnitTests/Dashboard/DashboardQueryData.cs`:

```csharp
namespace Aurora.Coinly.Application.UnitTests.Dashboard;

internal static class DashboardQueryData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2027, 3, 10, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2027, 3, 10);
    public const string IconValue = "landmark";
    public const string ColorValue = "#1E88E5";

    // A daily wallet can go below zero here
    public static Wallet GetWallet(
        string name,
        decimal balance,
        string currencyCode = "USD",
        SavingsPurpose? purpose = null,
        Guid? userId = null) => Wallet.Create(
            userId ?? UserId,
            name,
            new Money(balance, Currency.FromCode(currencyCode)),
            purpose is null ? WalletType.Daily : WalletType.Savings,
            purpose,
            purpose is null,
            Icon.Create(IconValue).Value,
            Color.Create(ColorValue).Value,
            null,
            new DateOnly(2025, 1, 1),
            UtcNow).Value;

    // What is bought until the 19th is due on the 25th of the same month
    public static PaymentMethod GetCard(string name, Guid? userId = null) => PaymentMethod.Create(
        userId ?? UserId,
        name,
        false,
        PaymentMethodType.Credit,
        null,
        BillingCycle.Create(20, 25).Value,
        null,
        UtcNow).Value;

    public static PaymentMethod GetCashMethod(Wallet wallet) => PaymentMethod.Create(
        wallet.UserId,
        "Efectivo",
        false,
        PaymentMethodType.Immediate,
        wallet,
        null,
        null,
        UtcNow).Value;

    public static Category GetCategory(
        string name,
        TransactionType type = TransactionType.Expense,
        Guid? userId = null) => Category.Create(
            userId ?? UserId,
            name,
            type,
            Icon.Create(IconValue).Value,
            Color.Create(ColorValue).Value,
            null,
            [("General", type is TransactionType.Expense ? BudgetType.Variable : null)],
            UtcNow).Value;

    public static Transaction GetExpense(
        Category category,
        PaymentMethod paymentMethod,
        decimal amount,
        DateOnly date,
        string currencyCode = "USD") => Transaction.Create(
            category.UserId,
            TransactionType.Expense,
            "Compra",
            category.Subcategories.First(),
            date,
            new Money(amount, Currency.FromCode(currencyCode)),
            paymentMethod,
            null,
            null,
            UtcNow).Value;

    public static Transaction GetPlanned(
        Category category,
        string description,
        decimal amount,
        DateOnly date,
        PaymentMethod? paymentMethod = null) => Transaction.Plan(
            category.UserId,
            category.Type,
            description,
            category.Subcategories.First(),
            date,
            new Money(amount, Currency.Usd),
            paymentMethod,
            null,
            null,
            UtcNow).Value;
}
```

`test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardHandlerTests.cs`:

```csharp
using Aurora.Coinly.Application.Dashboard.Get;

namespace Aurora.Coinly.Application.UnitTests.Dashboard.Get;

public sealed class GetDashboardHandlerTests
{
    private static readonly DateOnly Today = DashboardQueryData.Today;
    private static readonly DateOnly PurchaseDate = new(2027, 3, 2);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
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
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(Today);
        _dbContext.Seed(c => c.Wallets, _wallets);
        _dbContext.Seed(c => c.Transactions, _transactions);
        _dbContext.Seed(c => c.Categories, _categories);
        _food = AddCategory("Alimentación");
        _handler = new GetDashboardHandler(_dbContext, userContext, dateTimeService);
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
        dashboard.Wallets.Should().BeEmpty();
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
```

`test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardValidatorTests.cs`:

```csharp
using Aurora.Coinly.Application.Dashboard.Get;

namespace Aurora.Coinly.Application.UnitTests.Dashboard.Get;

public sealed class GetDashboardValidatorTests
{
    private readonly GetDashboardValidator _validator;

    public GetDashboardValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(DashboardQueryData.Today);
        _validator = new GetDashboardValidator(dateTimeService);
    }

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
        DateOnly? today = daysFromToday is null ? null : DashboardQueryData.Today.AddDays(daysFromToday.Value);

        // Act & Assert
        _validator.Validate(new GetDashboardQuery(today)).IsValid.Should().Be(isValid);
    }
}
```

- [x] Verlos fallar: `dotnet build "Aurora Coinly.slnx"` → no compila: `CS0234`, `CS0246`
- [x] Implementar

`src/Aurora.Coinly.Application/Dashboard/Get/DashboardResponse.cs`:

```csharp
namespace Aurora.Coinly.Application.Dashboard.Get;

public sealed record DashboardResponse(
    DateOnly Today,
    IReadOnlyCollection<DashboardCurrencyResponse> Currencies,
    IReadOnlyCollection<DashboardWalletResponse> Wallets);

// Balance is only the money in daily wallets. Remaining is what is left of it after paying everything owed on
// credit: negative when money is missing
public sealed record DashboardCurrencyResponse(
    string Currency,
    decimal Balance,
    decimal Owed,
    decimal Remaining,
    decimal Saved,
    IReadOnlyCollection<DashboardDebtResponse> Debts);

public sealed record DashboardDebtResponse(
    Guid PaymentMethodId,
    string Name,
    decimal Amount);

public sealed record DashboardWalletResponse(
    Guid WalletId,
    string Name,
    string CurrencyCode,
    decimal Balance,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    SavingsPurpose? Purpose,
    string Icon,
    string Color);
```

`src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardHandler.cs`:

```csharp
namespace Aurora.Coinly.Application.Dashboard.Get;

// Nothing here is stored: every figure is added up again from the wallets and the transactions
internal sealed class GetDashboardHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : IQueryHandler<GetDashboardQuery, DashboardResponse>
{
    public async Task<Result<DashboardResponse>> Handle(
        GetDashboardQuery query,
        CancellationToken cancellationToken)
    {
        DateOnly today = query.Today ?? dateTimeService.Today;

        List<Wallet> wallets = await GetWalletsAsync(cancellationToken);
        List<CreditPayment> creditPayments = await GetCreditPaymentsAsync(cancellationToken);

        return new DashboardResponse(
            today,
            MapCurrencies(wallets, creditPayments),
            [.. wallets.Select(MapWallet)]);
    }

    private async Task<List<Wallet>> GetWalletsAsync(CancellationToken cancellationToken) => await dbContext
        .Wallets
        .AsNoTracking()
        .Where(x => x.UserId == userContext.UserId && !x.IsArchived)
        .OrderBy(x => x.Name)
        .ToListAsync(cancellationToken);

    // Everything owed on credit, whenever it is due: only credit expenses can be pending
    private async Task<List<CreditPayment>> GetCreditPaymentsAsync(CancellationToken cancellationToken) => await dbContext
        .Transactions
        .AsNoTracking()
        .Where(x => x.UserId == userContext.UserId && x.Status == TransactionStatus.Pending)
        .GroupBy(x => new { x.PaymentMethodId, x.PaymentMethod!.Name, x.MaxPaymentDate, x.Amount.Currency })
        .Select(g => new CreditPayment(
            g.Key.PaymentMethodId!.Value,
            g.Key.Name,
            g.Key.MaxPaymentDate,
            g.Key.Currency,
            g.Sum(x => x.Amount.Amount)))
        .ToListAsync(cancellationToken);

    private static List<DashboardCurrencyResponse> MapCurrencies(
        List<Wallet> wallets,
        List<CreditPayment> creditPayments)
    {
        IEnumerable<Currency> currencies = wallets
            .Select(x => x.Balance.Currency)
            .Concat(creditPayments.Select(x => x.Currency))
            .Distinct()
            .OrderBy(x => x.Code);

        return [.. currencies.Select(currency => MapCurrency(
            currency,
            [.. wallets.Where(x => x.Balance.Currency == currency)],
            [.. creditPayments.Where(x => x.Currency == currency)]))];
    }

    private static DashboardCurrencyResponse MapCurrency(
        Currency currency,
        List<Wallet> wallets,
        List<CreditPayment> creditPayments)
    {
        decimal balance = wallets.Where(x => x.Type is WalletType.Daily).Sum(x => x.Balance.Amount);
        decimal saved = wallets.Where(x => x.Type is WalletType.Savings).Sum(x => x.Balance.Amount);
        decimal owed = creditPayments.Sum(x => x.Amount);

        return new DashboardCurrencyResponse(
            currency.Code,
            balance,
            owed,
            balance - owed,
            saved,
            [.. creditPayments
                .GroupBy(x => (x.PaymentMethodId, x.PaymentMethodName))
                .Select(g => new DashboardDebtResponse(
                    g.Key.PaymentMethodId,
                    g.Key.PaymentMethodName,
                    g.Sum(x => x.Amount)))
                .OrderByDescending(x => x.Amount)
                .ThenBy(x => x.Name)]);
    }

    private static DashboardWalletResponse MapWallet(Wallet wallet) => new(
        wallet.Id,
        wallet.Name,
        wallet.Balance.Currency.Code,
        wallet.Balance.Amount,
        wallet.Type,
        wallet.Purpose,
        wallet.Icon,
        wallet.Color);

    // What is owed on one credit method, due on one date
    private sealed record CreditPayment(
        Guid PaymentMethodId,
        string PaymentMethodName,
        DateOnly DueDate,
        Currency Currency,
        decimal Amount);
}
```

`src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardQuery.cs`:

```csharp
namespace Aurora.Coinly.Application.Dashboard.Get;

public sealed record GetDashboardQuery(DateOnly? Today) : IQuery<DashboardResponse>;
```

`src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardValidator.cs`:

```csharp
namespace Aurora.Coinly.Application.Dashboard.Get;

internal sealed class GetDashboardValidator : AbstractValidator<GetDashboardQuery>
{
    public GetDashboardValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Today).MustBeLocalToday(dateTimeService);
    }
}
```

- [x] Verlos pasar: `dotnet build "Aurora Coinly.slnx"` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "*.Dashboard.Get.*"` → 15 tests, 0 fallos
- [x] Ver pasar todos los tests: `dotnet build "Aurora Coinly.slnx"` → 0 errores y 0 warnings; `dotnet test "Aurora Coinly.slnx" --no-build` → 845 tests, 0 fallos
- [x] Commit: `Show what is left in each currency after the credit debt` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Dashboard/Get/DashboardResponse.cs
git add src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardHandler.cs
git add src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardQuery.cs
git add src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardValidator.cs
git add test/Aurora.Coinly.Application.UnitTests/Dashboard/DashboardQueryData.cs
git add test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardValidatorTests.cs
git add docs/features/2026-006-dashboard-redesign/dashboard-redesign.plan.md
git commit -m "Show what is left in each currency after the credit debt"
```

### Tarea 3: gasto del mes por fecha de compra

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Dashboard/Get/DashboardResponse.cs`
- Modificar: `src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardHandler.cs`
- Test, modificar: `test/Aurora.Coinly.Application.UnitTests/Dashboard/DashboardQueryData.cs`
- Test, modificar: `test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardHandlerTests.cs`

COI-26. Reutiliza `GetPurchases`, la consulta de los presupuestos, para que el dashboard, los presupuestos y el plan cuenten las mismas compras.

- [x] Escribir los tests que fallan

`test/Aurora.Coinly.Application.UnitTests/Dashboard/DashboardQueryData.cs` (cambios):

```diff
@@ -52,14 +52,15 @@ internal static class DashboardQueryData
     public static Category GetCategory(
         string name,
         TransactionType type = TransactionType.Expense,
-        Guid? userId = null) => Category.Create(
+        Guid? userId = null,
+        string subcategoryName = "General") => Category.Create(
             userId ?? UserId,
             name,
             type,
             Icon.Create(IconValue).Value,
             Color.Create(ColorValue).Value,
             null,
-            [("General", type is TransactionType.Expense ? BudgetType.Variable : null)],
+            [(subcategoryName, type is TransactionType.Expense ? BudgetType.Variable : null)],
             UtcNow).Value;
 
     public static Transaction GetExpense(
@@ -79,6 +80,22 @@ internal static class DashboardQueryData
             null,
             UtcNow).Value;
 
+    public static Transaction GetIncome(
+        Category category,
+        Wallet wallet,
+        decimal amount,
+        DateOnly date) => Transaction.Create(
+            category.UserId,
+            TransactionType.Income,
+            "Sueldo",
+            category.Subcategories.First(),
+            date,
+            new Money(amount, wallet.Balance.Currency),
+            null,
+            wallet,
+            null,
+            UtcNow).Value;
+
     public static Transaction GetPlanned(
         Category category,
         string description,
```

`test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardHandlerTests.cs` (cambios):

```diff
@@ -8,6 +8,7 @@ public sealed class GetDashboardHandlerTests
     private static readonly DateOnly PurchaseDate = new(2027, 3, 2);
 
     private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
+    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
     private readonly List<Wallet> _wallets = [];
     private readonly List<Transaction> _transactions = [];
     private readonly List<Category> _categories = [];
@@ -20,13 +21,12 @@ public sealed class GetDashboardHandlerTests
     {
         IUserContext userContext = Substitute.For<IUserContext>();
         userContext.UserId.Returns(DashboardQueryData.UserId);
-        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
-        dateTimeService.Today.Returns(Today);
+        _dateTimeService.Today.Returns(Today);
         _dbContext.Seed(c => c.Wallets, _wallets);
         _dbContext.Seed(c => c.Transactions, _transactions);
         _dbContext.Seed(c => c.Categories, _categories);
         _food = AddCategory("Alimentación");
-        _handler = new GetDashboardHandler(_dbContext, userContext, dateTimeService);
+        _handler = new GetDashboardHandler(_dbContext, userContext, _dateTimeService);
     }
 
     [Fact]
@@ -194,6 +194,163 @@ public sealed class GetDashboardHandlerTests
         dashboard.Wallets.Should().BeEmpty();
     }
 
+    [Fact]
+    public async Task Should_AddUpPurchasesByCategory_When_SomeAreStillPending()
+    {
+        // Arrange
+        PaymentMethod cash = DashboardQueryData.GetCashMethod(AddWallet("Efectivo", 1000m));
+        Category transport = AddCategory("Transporte");
+        AddExpense(60m, cash, category: transport);
+        AddExpense(200m, cash);
+        AddExpense(100m, _visa);
+        AddExpense(500m, _visa).Void(Today, DashboardQueryData.UtcNow);
+        _transactions.Add(DashboardQueryData.GetPlanned(_food, "Cena", 40m, Today));
+        _transactions.Add(DashboardQueryData.GetIncome(AddCategory("Salario", TransactionType.Income), _wallets[0], 900m, Today));
+
+        // Act
+        DashboardResponse dashboard = await GetDashboardAsync();
+
+        // Assert
+        DashboardCurrencyResponse usd = dashboard.Currencies.Should().ContainSingle().Subject;
+        usd.Spent.Should().Be(360m);
+        usd.Categories.Should().Equal(
+            new DashboardCategorySpendingResponse(
+                _food.Id,
+                "Alimentación",
+                DashboardQueryData.IconValue,
+                DashboardQueryData.ColorValue,
+                300m),
+            new DashboardCategorySpendingResponse(
+                transport.Id,
+                "Transporte",
+                DashboardQueryData.IconValue,
+                DashboardQueryData.ColorValue,
+                60m));
+    }
+
+    [Fact]
+    public async Task Should_CountByPurchaseDate_When_AnExpenseIsPaidInOtherMonth()
+    {
+        // Arrange
+        Wallet bank = AddWallet("Banco", 1000m);
+        AddExpense(90m, _visa, new DateOnly(2027, 2, 28)).Pay(bank, Today, DashboardQueryData.UtcNow);
+        AddExpense(30m, _visa, new DateOnly(2027, 3, 1)).Pay(bank, Today, DashboardQueryData.UtcNow);
+        AddExpense(20m, _visa, new DateOnly(2027, 3, 31));
+        AddExpense(70m, _visa, new DateOnly(2027, 4, 1));
+
+        // Act
+        DashboardResponse dashboard = await GetDashboardAsync();
+
+        // Assert
+        dashboard.Currencies.Should().ContainSingle().Which.Spent.Should().Be(50m);
+    }
+
+    [Fact]
+    public async Task Should_ShowEveryCategory_When_ThereAreManyAndOneIsArchived()
+    {
+        // Arrange
+        for (int i = 1; i <= 14; i++)
+        {
+            AddExpense(i, _visa, category: AddCategory($"Categoría {i:00}"));
+        }
+
+        _categories[^1].Archive(DashboardQueryData.UtcNow);
+
+        // Act
+        DashboardResponse dashboard = await GetDashboardAsync();
+
+        // Assert
+        DashboardCurrencyResponse usd = dashboard.Currencies.Should().ContainSingle().Subject;
+        usd.Spent.Should().Be(105m);
+        usd.Categories.Should().HaveCount(14);
+        usd.Categories.First().Name.Should().Be("Categoría 14");
+    }
+
+    [Fact]
+    public async Task Should_CountInTheNewCategory_When_ASubcategoryWasMoved()
+    {
+        // Arrange
+        Category vehicle = AddCategory("Vehículo");
+        Category transport = DashboardQueryData.GetCategory("Transporte", subcategoryName: "Peajes");
+        _categories.Add(transport);
+        AddExpense(10m, _visa, category: transport);
+        transport.MoveSubcategory(transport.Subcategories.First().Id, vehicle, DashboardQueryData.UtcNow);
+
+        // Act
+        DashboardResponse dashboard = await GetDashboardAsync();
+
+        // Assert
+        dashboard.Currencies.Should().ContainSingle()
+            .Which.Categories.Should().ContainSingle()
+            .Which.CategoryId.Should().Be(vehicle.Id);
+    }
+
+    [Fact]
+    public async Task Should_SeparateSpendingByCurrency_When_ACategoryHasTwo()
+    {
+        // Arrange
+        PaymentMethod cash = DashboardQueryData.GetCashMethod(AddWallet("Euros", 100m, "EUR"));
+        AddWallet("Banco", 1000m);
+        AddExpense(25m, cash, currencyCode: "EUR");
+        AddExpense(360m, _visa);
+
+        // Act
+        DashboardResponse dashboard = await GetDashboardAsync();
+
+        // Assert
+        dashboard.Currencies.Select(x => (x.Currency, x.Spent)).Should().Equal(("EUR", 25m), ("USD", 360m));
+        dashboard.Currencies.Should().OnlyContain(x => x.Categories.Single().CategoryId == _food.Id);
+    }
+
+    [Fact]
+    public async Task Should_ShowACurrency_When_ItOnlyHasSpending()
+    {
+        // Arrange: the wallet it was paid from is archived
+        Wallet cash = DashboardQueryData.GetWallet("Euros", 25m, "EUR");
+        AddExpense(25m, DashboardQueryData.GetCashMethod(cash), currencyCode: "EUR");
+
+        // Act
+        DashboardResponse dashboard = await GetDashboardAsync();
+
+        // Assert
+        DashboardCurrencyResponse eur = dashboard.Currencies.Should().ContainSingle().Subject;
+        (eur.Currency, eur.Balance, eur.Owed, eur.Spent).Should().Be(("EUR", 0m, 0m, 25m));
+    }
+
+    [Fact]
+    public async Task Should_ShowZeroSpent_When_NothingWasBoughtThisMonth()
+    {
+        // Arrange
+        AddWallet("Banco", 100m);
+
+        // Act
+        DashboardResponse dashboard = await GetDashboardAsync();
+
+        // Assert
+        DashboardCurrencyResponse usd = dashboard.Currencies.Should().ContainSingle().Subject;
+        usd.Spent.Should().Be(0m);
+        usd.Categories.Should().BeEmpty();
+    }
+
+    [Fact]
+    public async Task Should_UseTheMonthOfTheLocalDate_When_ItIsAlreadyOtherMonthInUtc()
+    {
+        // Arrange
+        _dateTimeService.Today.Returns(new DateOnly(2027, 4, 1));
+        AddExpense(80m, _visa, new DateOnly(2027, 3, 31));
+        AddExpense(15m, _visa, new DateOnly(2027, 4, 1));
+
+        // Act
+        DashboardResponse local = await GetDashboardAsync(new DateOnly(2027, 3, 31));
+        DashboardResponse utc = await GetDashboardAsync();
+
+        // Assert
+        local.Today.Should().Be(new DateOnly(2027, 3, 31));
+        local.Currencies.Should().ContainSingle().Which.Spent.Should().Be(80m);
+        utc.Today.Should().Be(new DateOnly(2027, 4, 1));
+        utc.Currencies.Should().ContainSingle().Which.Spent.Should().Be(15m);
+    }
+
     private async Task<DashboardResponse> GetDashboardAsync(DateOnly? today = null)
     {
         Result<DashboardResponse> result = await _handler.Handle(new GetDashboardQuery(today), CancellationToken.None);
```

- [x] Verlos fallar: `dotnet build "Aurora Coinly.slnx"` → no compila: `CS0246`, `CS1061`, `CS1503`
- [x] Implementar

`src/Aurora.Coinly.Application/Dashboard/Get/DashboardResponse.cs` (cambios):

```diff
@@ -6,20 +6,29 @@ public sealed record DashboardResponse(
     IReadOnlyCollection<DashboardWalletResponse> Wallets);
 
 // Balance is only the money in daily wallets. Remaining is what is left of it after paying everything owed on
-// credit: negative when money is missing
+// credit: negative when money is missing. Spent counts this month's purchases, paid or not
 public sealed record DashboardCurrencyResponse(
     string Currency,
     decimal Balance,
     decimal Owed,
     decimal Remaining,
     decimal Saved,
-    IReadOnlyCollection<DashboardDebtResponse> Debts);
+    IReadOnlyCollection<DashboardDebtResponse> Debts,
+    decimal Spent,
+    IReadOnlyCollection<DashboardCategorySpendingResponse> Categories);
 
 public sealed record DashboardDebtResponse(
     Guid PaymentMethodId,
     string Name,
     decimal Amount);
 
+public sealed record DashboardCategorySpendingResponse(
+    Guid CategoryId,
+    string Name,
+    string Icon,
+    string Color,
+    decimal Amount);
+
 public sealed record DashboardWalletResponse(
     Guid WalletId,
     string Name,
```

`src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardHandler.cs` (cambios):

```diff
@@ -1,3 +1,5 @@
+using Aurora.Coinly.Application.Budgets;
+
 namespace Aurora.Coinly.Application.Dashboard.Get;
 
 // Nothing here is stored: every figure is added up again from the wallets and the transactions
@@ -14,10 +16,11 @@ internal sealed class GetDashboardHandler(
 
         List<Wallet> wallets = await GetWalletsAsync(cancellationToken);
         List<CreditPayment> creditPayments = await GetCreditPaymentsAsync(cancellationToken);
+        List<CategorySpending> spending = await GetSpendingAsync(today, cancellationToken);
 
         return new DashboardResponse(
             today,
-            MapCurrencies(wallets, creditPayments),
+            MapCurrencies(wallets, creditPayments, spending),
             [.. wallets.Select(MapWallet)]);
     }
 
@@ -42,26 +45,55 @@ internal sealed class GetDashboardHandler(
             g.Sum(x => x.Amount.Amount)))
         .ToListAsync(cancellationToken);
 
+    // The same purchases that count in the budgets and in the plan of the month
+    private async Task<List<CategorySpending>> GetSpendingAsync(DateOnly today, CancellationToken cancellationToken)
+    {
+        var amounts = await dbContext
+            .GetPurchases(userContext.UserId, DateRange.OfMonth(today))
+            .GroupBy(x => new { x.Subcategory.CategoryId, x.Amount.Currency })
+            .Select(g => new { g.Key.CategoryId, g.Key.Currency, Amount = g.Sum(x => x.Amount.Amount) })
+            .ToListAsync(cancellationToken);
+
+        List<Guid> categoryIds = [.. amounts.Select(x => x.CategoryId).Distinct()];
+
+        // Archived ones too: what was spent in them still counts
+        List<Category> categories = await dbContext
+            .Categories
+            .AsNoTracking()
+            .Where(x => x.UserId == userContext.UserId && categoryIds.Contains(x.Id))
+            .ToListAsync(cancellationToken);
+
+        return [.. amounts.Join(
+            categories,
+            x => x.CategoryId,
+            x => x.Id,
+            (amount, category) => new CategorySpending(category, amount.Currency, amount.Amount))];
+    }
+
     private static List<DashboardCurrencyResponse> MapCurrencies(
         List<Wallet> wallets,
-        List<CreditPayment> creditPayments)
+        List<CreditPayment> creditPayments,
+        List<CategorySpending> spending)
     {
         IEnumerable<Currency> currencies = wallets
             .Select(x => x.Balance.Currency)
             .Concat(creditPayments.Select(x => x.Currency))
+            .Concat(spending.Select(x => x.Currency))
             .Distinct()
             .OrderBy(x => x.Code);
 
         return [.. currencies.Select(currency => MapCurrency(
             currency,
             [.. wallets.Where(x => x.Balance.Currency == currency)],
-            [.. creditPayments.Where(x => x.Currency == currency)]))];
+            [.. creditPayments.Where(x => x.Currency == currency)],
+            [.. spending.Where(x => x.Currency == currency)]))];
     }
 
     private static DashboardCurrencyResponse MapCurrency(
         Currency currency,
         List<Wallet> wallets,
-        List<CreditPayment> creditPayments)
+        List<CreditPayment> creditPayments,
+        List<CategorySpending> spending)
     {
         decimal balance = wallets.Where(x => x.Type is WalletType.Daily).Sum(x => x.Balance.Amount);
         decimal saved = wallets.Where(x => x.Type is WalletType.Savings).Sum(x => x.Balance.Amount);
@@ -80,7 +112,17 @@ internal sealed class GetDashboardHandler(
                     g.Key.PaymentMethodName,
                     g.Sum(x => x.Amount)))
                 .OrderByDescending(x => x.Amount)
-                .ThenBy(x => x.Name)]);
+                .ThenBy(x => x.Name)],
+            spending.Sum(x => x.Amount),
+            [.. spending
+                .OrderByDescending(x => x.Amount)
+                .ThenBy(x => x.Category.Name)
+                .Select(x => new DashboardCategorySpendingResponse(
+                    x.Category.Id,
+                    x.Category.Name,
+                    x.Category.Icon,
+                    x.Category.Color,
+                    x.Amount))]);
     }
 
     private static DashboardWalletResponse MapWallet(Wallet wallet) => new(
@@ -100,4 +142,7 @@ internal sealed class GetDashboardHandler(
         DateOnly DueDate,
         Currency Currency,
         decimal Amount);
+
+    // What was bought this month in one category and currency
+    private sealed record CategorySpending(Category Category, Currency Currency, decimal Amount);
 }
```

- [x] Verlos pasar: `dotnet build "Aurora Coinly.slnx"` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "*.Dashboard.Get.*"` → 23 tests, 0 fallos
- [x] Ver pasar todos los tests: `dotnet build "Aurora Coinly.slnx"` → 0 errores y 0 warnings; `dotnet test "Aurora Coinly.slnx" --no-build` → 853 tests, 0 fallos
- [x] Commit: `Show the spending of the month by purchase date` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Dashboard/Get/DashboardResponse.cs
git add src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardHandler.cs
git add test/Aurora.Coinly.Application.UnitTests/Dashboard/DashboardQueryData.cs
git add test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardHandlerTests.cs
git add docs/features/2026-006-dashboard-redesign/dashboard-redesign.plan.md
git commit -m "Show the spending of the month by purchase date"
```

### Tarea 4: lo que viene, planificados y pagos de crédito

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Dashboard/Get/DashboardResponse.cs`
- Modificar: `src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardHandler.cs`
- Test, modificar: `test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardHandlerTests.cs`

COI-27. Los pagos salen de los pendientes que ya carga la tarea 2; solo se añade la consulta de planificados. `OrderBy` de LINQ es estable, y por eso basta ordenar por fecha al final para conservar el desempate: primero los pagos y después lo planificado, cada grupo por nombre.

- [x] Escribir los tests que fallan

`test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardHandlerTests.cs` (cambios):

```diff
@@ -6,6 +6,7 @@ public sealed class GetDashboardHandlerTests
 {
     private static readonly DateOnly Today = DashboardQueryData.Today;
     private static readonly DateOnly PurchaseDate = new(2027, 3, 2);
+    private static readonly DateOnly DueDate = new(2027, 3, 25);
 
     private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
     private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
@@ -191,6 +192,7 @@ public sealed class GetDashboardHandlerTests
 
         // Assert
         dashboard.Currencies.Should().BeEmpty();
+        dashboard.Upcoming.Should().BeEmpty();
         dashboard.Wallets.Should().BeEmpty();
     }
 
@@ -351,6 +353,155 @@ public sealed class GetDashboardHandlerTests
         utc.Currencies.Should().ContainSingle().Which.Spent.Should().Be(15m);
     }
 
+    [Fact]
+    public async Task Should_MixCardPaymentsAndPlanned_When_ShowingWhatIsComing()
+    {
+        // Arrange
+        Category salary = AddCategory("Salario", TransactionType.Income);
+        Transaction planned = AddPlanned("Sueldo", new DateOnly(2027, 3, 30), 1000m, salary);
+        AddExpense(100m, _visa, new DateOnly(2027, 3, 1));
+        AddExpense(100m, _visa, new DateOnly(2027, 3, 2));
+        AddExpense(100m, _visa, new DateOnly(2027, 3, 9));
+
+        // Act
+        DashboardResponse dashboard = await GetDashboardAsync();
+
+        // Assert
+        dashboard.Upcoming.Should().HaveCount(2);
+
+        DashboardUpcomingResponse payment = dashboard.Upcoming.First();
+        (payment.Kind, payment.Date, payment.IsOverdue).Should().Be((DashboardUpcomingKind.CreditPayment, DueDate, false));
+        payment.Amounts.Should().Equal(new DashboardAmountResponse("USD", 300m));
+        payment.PaymentMethod.Should().Be(new DashboardPaymentMethodResponse(_visa.Id, "Visa"));
+        payment.Planned.Should().BeNull();
+
+        DashboardUpcomingResponse income = dashboard.Upcoming.Last();
+        (income.Kind, income.Date, income.IsOverdue)
+            .Should().Be((DashboardUpcomingKind.Planned, new DateOnly(2027, 3, 30), false));
+        income.Amounts.Should().Equal(new DashboardAmountResponse("USD", 1000m));
+        income.PaymentMethod.Should().BeNull();
+        income.Planned.Should().Be(new DashboardPlannedResponse(
+            planned.Id,
+            "Sueldo",
+            TransactionType.Income,
+            new DashboardPlannedCategoryResponse(
+                salary.Id,
+                "Salario",
+                DashboardQueryData.IconValue,
+                DashboardQueryData.ColorValue)));
+    }
+
+    [Fact]
+    public async Task Should_ShowOverdueFirst_When_ThereAreSome()
+    {
+        // Arrange
+        AddExpense(300m, _visa);
+        AddExpense(90m, _visa, new DateOnly(2025, 3, 2));
+        AddPlanned("Seguro", new DateOnly(2027, 3, 8));
+        AddPlanned("Cena", Today);
+
+        // Act
+        DashboardResponse dashboard = await GetDashboardAsync();
+
+        // Assert
+        dashboard.Upcoming.Select(x => (x.Date, x.Amounts.Single().Amount, x.IsOverdue)).Should().Equal(
+            (new DateOnly(2025, 3, 25), 90m, true),
+            (new DateOnly(2027, 3, 8), 10m, true),
+            (Today, 10m, false),
+            (DueDate, 300m, false));
+    }
+
+    [Fact]
+    public async Task Should_NotShowAPaymentAsOverdue_When_ItIsDueToday()
+    {
+        // Arrange
+        AddExpense(300m, _visa);
+
+        // Act
+        DashboardResponse dueToday = await GetDashboardAsync(DueDate);
+        DashboardResponse dueYesterday = await GetDashboardAsync(DueDate.AddDays(1));
+
+        // Assert
+        dueToday.Upcoming.Should().ContainSingle().Which.IsOverdue.Should().BeFalse();
+        dueYesterday.Upcoming.Should().ContainSingle().Which.IsOverdue.Should().BeTrue();
+    }
+
+    [Fact]
+    public async Task Should_ShowUntilSixtyDaysAhead_When_ThereIsMoreLater()
+    {
+        // Arrange
+        AddPlanned("Último día", new DateOnly(2027, 5, 9));
+        AddPlanned("Un día después", new DateOnly(2027, 5, 10));
+        AddExpense(300m, _visa);
+
+        // Act
+        DashboardResponse dashboard = await GetDashboardAsync();
+        DashboardResponse sixtyDaysBefore = await GetDashboardAsync(DueDate.AddDays(-60));
+        DashboardResponse sixtyOneDaysBefore = await GetDashboardAsync(DueDate.AddDays(-61));
+
+        // Assert
+        dashboard.Upcoming.Select(x => x.Date).Should().Equal(DueDate, new DateOnly(2027, 5, 9));
+        sixtyDaysBefore.Upcoming.Should().ContainSingle();
+        sixtyOneDaysBefore.Upcoming.Should().BeEmpty();
+        sixtyOneDaysBefore.Currencies.Should().ContainSingle().Which.Owed.Should().Be(300m);
+    }
+
+    [Fact]
+    public async Task Should_GroupByCardAndDueDate_When_TheyShareTheDate()
+    {
+        // Arrange
+        AddPlanned("Arriendo", DueDate);
+        AddExpense(300m, _visa);
+        AddExpense(40m, _visa, currencyCode: "EUR");
+        AddExpense(120m, _diners);
+
+        // Act
+        DashboardResponse dashboard = await GetDashboardAsync();
+
+        // Assert
+        dashboard.Upcoming.Should().OnlyContain(x => x.Date == DueDate);
+        dashboard.Upcoming.Select(x => x.PaymentMethod?.Name).Should().Equal("Diners", "Visa", null);
+        dashboard.Upcoming.ElementAt(1).Amounts.Should().Equal(
+            new DashboardAmountResponse("EUR", 40m),
+            new DashboardAmountResponse("USD", 300m));
+    }
+
+    [Fact]
+    public async Task Should_ReduceThePayment_When_OneOfItsPurchasesIsPaid()
+    {
+        // Arrange
+        Wallet bank = AddWallet("Banco", 1000m);
+        Transaction first = AddExpense(100m, _visa);
+        Transaction second = AddExpense(200m, _visa);
+        first.Pay(bank, Today, DashboardQueryData.UtcNow);
+
+        // Act
+        DashboardResponse partlyPaid = await GetDashboardAsync();
+        second.Pay(bank, Today, DashboardQueryData.UtcNow);
+        DashboardResponse paid = await GetDashboardAsync();
+
+        // Assert
+        partlyPaid.Upcoming.Should().ContainSingle().Which.Amounts.Single().Amount.Should().Be(200m);
+        paid.Upcoming.Should().BeEmpty();
+    }
+
+    [Fact]
+    public async Task Should_AddItToTheCardPayment_When_APlannedExpenseIsConfirmed()
+    {
+        // Arrange
+        AddExpense(300m, _visa);
+        Transaction planned = AddPlanned("Cena", Today, 40m, paymentMethod: _visa);
+
+        // Act
+        DashboardResponse before = await GetDashboardAsync();
+        planned.Confirm(Today, 50m, null, null, DashboardQueryData.UtcNow);
+        DashboardResponse after = await GetDashboardAsync();
+
+        // Assert
+        before.Upcoming.Select(x => x.Amounts.Single().Amount).Should().Equal(40m, 300m);
+        after.Upcoming.Should().ContainSingle().Which.Amounts.Single().Amount.Should().Be(350m);
+    }
+
     private async Task<DashboardResponse> GetDashboardAsync(DateOnly? today = null)
     {
         Result<DashboardResponse> result = await _handler.Handle(new GetDashboardQuery(today), CancellationToken.None);
@@ -380,6 +531,19 @@ public sealed class GetDashboardHandlerTests
         return category;
     }
 
+    private Transaction AddPlanned(
+        string description,
+        DateOnly date,
+        decimal amount = 10m,
+        Category? category = null,
+        PaymentMethod? paymentMethod = null)
+    {
+        Transaction planned = DashboardQueryData.GetPlanned(category ?? _food, description, amount, date, paymentMethod);
+        _transactions.Add(planned);
+
+        return planned;
+    }
+
     private Transaction AddExpense(
         decimal amount,
         PaymentMethod paymentMethod,
```

- [x] Verlos fallar: `dotnet build "Aurora Coinly.slnx"` → no compila: `CS0103`, `CS0246`, `CS1061`
- [x] Implementar

`src/Aurora.Coinly.Application/Dashboard/Get/DashboardResponse.cs` (cambios):

```diff
@@ -3,6 +3,7 @@ namespace Aurora.Coinly.Application.Dashboard.Get;
 public sealed record DashboardResponse(
     DateOnly Today,
     IReadOnlyCollection<DashboardCurrencyResponse> Currencies,
+    IReadOnlyCollection<DashboardUpcomingResponse> Upcoming,
     IReadOnlyCollection<DashboardWalletResponse> Wallets);
 
 // Balance is only the money in daily wallets. Remaining is what is left of it after paying everything owed on
@@ -29,6 +30,43 @@ public sealed record DashboardCategorySpendingResponse(
     string Color,
     decimal Amount);
 
+// Kind tells which one comes: the payment method of a credit payment, or the planned transaction
+public sealed record DashboardUpcomingResponse(
+    [property: JsonConverter(typeof(JsonStringEnumConverter))]
+    DashboardUpcomingKind Kind,
+    DateOnly Date,
+    bool IsOverdue,
+    IReadOnlyCollection<DashboardAmountResponse> Amounts,
+    DashboardPaymentMethodResponse? PaymentMethod,
+    DashboardPlannedResponse? Planned);
+
+public enum DashboardUpcomingKind
+{
+    CreditPayment,
+    Planned
+}
+
+public sealed record DashboardAmountResponse(
+    string Currency,
+    decimal Amount);
+
+public sealed record DashboardPaymentMethodResponse(
+    Guid PaymentMethodId,
+    string Name);
+
+public sealed record DashboardPlannedResponse(
+    Guid TransactionId,
+    string Description,
+    [property: JsonConverter(typeof(JsonStringEnumConverter))]
+    TransactionType Type,
+    DashboardPlannedCategoryResponse Category);
+
+public sealed record DashboardPlannedCategoryResponse(
+    Guid CategoryId,
+    string Name,
+    string Icon,
+    string Color);
+
 public sealed record DashboardWalletResponse(
     Guid WalletId,
     string Name,
```

`src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardHandler.cs` (cambios):

```diff
@@ -8,6 +8,8 @@ internal sealed class GetDashboardHandler(
     IUserContext userContext,
     IDateTimeService dateTimeService) : IQueryHandler<GetDashboardQuery, DashboardResponse>
 {
+    private const int UpcomingDays = 60;
+
     public async Task<Result<DashboardResponse>> Handle(
         GetDashboardQuery query,
         CancellationToken cancellationToken)
@@ -16,11 +18,13 @@ internal sealed class GetDashboardHandler(
 
         List<Wallet> wallets = await GetWalletsAsync(cancellationToken);
         List<CreditPayment> creditPayments = await GetCreditPaymentsAsync(cancellationToken);
+        List<PlannedTransaction> planned = await GetPlannedAsync(today, cancellationToken);
         List<CategorySpending> spending = await GetSpendingAsync(today, cancellationToken);
 
         return new DashboardResponse(
             today,
             MapCurrencies(wallets, creditPayments, spending),
+            MapUpcoming(today, creditPayments, planned),
             [.. wallets.Select(MapWallet)]);
     }
 
@@ -45,6 +49,33 @@ internal sealed class GetDashboardHandler(
             g.Sum(x => x.Amount.Amount)))
         .ToListAsync(cancellationToken);
 
+    // The ones that should have happened already are included: they are still waiting to be confirmed or discarded
+    private async Task<List<PlannedTransaction>> GetPlannedAsync(DateOnly today, CancellationToken cancellationToken)
+    {
+        DateOnly lastDate = today.AddDays(UpcomingDays);
+
+        return await dbContext
+            .Transactions
+            .AsNoTracking()
+            .Where(x => x.UserId == userContext.UserId &&
+                x.Status == TransactionStatus.Planned &&
+                x.TransactionDate <= lastDate)
+            .Select(x => new PlannedTransaction(
+                x.TransactionDate,
+                x.Amount.Currency.Code,
+                x.Amount.Amount,
+                new DashboardPlannedResponse(
+                    x.Id,
+                    x.Description,
+                    x.Subcategory.Category.Type,
+                    new DashboardPlannedCategoryResponse(
+                        x.Subcategory.Category.Id,
+                        x.Subcategory.Category.Name,
+                        x.Subcategory.Category.Icon.Value,
+                        x.Subcategory.Category.Color.Value))))
+            .ToListAsync(cancellationToken);
+    }
+
     // The same purchases that count in the budgets and in the plan of the month
     private async Task<List<CategorySpending>> GetSpendingAsync(DateOnly today, CancellationToken cancellationToken)
     {
@@ -125,6 +156,43 @@ internal sealed class GetDashboardHandler(
                     x.Amount))]);
     }
 
+    // Ordering by date keeps the previous order of the same date: first the credit payments, then the planned ones
+    private static List<DashboardUpcomingResponse> MapUpcoming(
+        DateOnly today,
+        List<CreditPayment> creditPayments,
+        List<PlannedTransaction> planned)
+    {
+        DateOnly lastDate = today.AddDays(UpcomingDays);
+
+        IEnumerable<DashboardUpcomingResponse> payments = creditPayments
+            .Where(x => x.DueDate <= lastDate)
+            .GroupBy(x => (x.PaymentMethodId, x.PaymentMethodName, x.DueDate))
+            .OrderBy(g => g.Key.PaymentMethodName)
+            .ThenBy(g => g.Key.PaymentMethodId)
+            .Select(g => new DashboardUpcomingResponse(
+                DashboardUpcomingKind.CreditPayment,
+                g.Key.DueDate,
+                g.Key.DueDate < today,
+                [.. g
+                    .OrderBy(x => x.Currency.Code)
+                    .Select(x => new DashboardAmountResponse(x.Currency.Code, x.Amount))],
+                new DashboardPaymentMethodResponse(g.Key.PaymentMethodId, g.Key.PaymentMethodName),
+                null));
+
+        IEnumerable<DashboardUpcomingResponse> expected = planned
+            .OrderBy(x => x.Transaction.Description)
+            .ThenBy(x => x.Transaction.TransactionId)
+            .Select(x => new DashboardUpcomingResponse(
+                DashboardUpcomingKind.Planned,
+                x.Date,
+                x.Date < today,
+                [new DashboardAmountResponse(x.CurrencyCode, x.Amount)],
+                null,
+                x.Transaction));
+
+        return [.. payments.Concat(expected).OrderBy(x => x.Date)];
+    }
+
     private static DashboardWalletResponse MapWallet(Wallet wallet) => new(
         wallet.Id,
         wallet.Name,
@@ -143,6 +211,12 @@ internal sealed class GetDashboardHandler(
         Currency Currency,
         decimal Amount);
 
+    private sealed record PlannedTransaction(
+        DateOnly Date,
+        string CurrencyCode,
+        decimal Amount,
+        DashboardPlannedResponse Transaction);
+
     // What was bought this month in one category and currency
     private sealed record CategorySpending(Category Category, Currency Currency, decimal Amount);
 }
```

- [x] Verlos pasar: `dotnet build "Aurora Coinly.slnx"` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "*.Dashboard.Get.*"` → 30 tests, 0 fallos
- [x] Ver pasar todos los tests: `dotnet build "Aurora Coinly.slnx"` → 0 errores y 0 warnings; `dotnet test "Aurora Coinly.slnx" --no-build` → 860 tests, 0 fallos
- [x] Commit: `Show planned transactions and credit payments coming up` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Dashboard/Get/DashboardResponse.cs
git add src/Aurora.Coinly.Application/Dashboard/Get/GetDashboardHandler.cs
git add test/Aurora.Coinly.Application.UnitTests/Dashboard/Get/GetDashboardHandlerTests.cs
git add docs/features/2026-006-dashboard-redesign/dashboard-redesign.plan.md
git commit -m "Show planned transactions and credit payments coming up"
```

### Tarea 5: endpoint nuevo y retirada de la consulta anterior

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Dashboard/GetDashboard.cs`
- Borrar: `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContextFactory.cs`
- Borrar: `src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs`
- Borrar: `src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryQuery.cs`
- Borrar: `src/Aurora.Coinly.Infrastructure/Database/CoinlyDbContextFactory.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/DependencyInjection.cs`
- Test, borrar: `test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs`

`GET /dashboard` pasa a la consulta nueva, con `today` opcional. La consulta anterior era la única que usaba `ICoinlyDbContextFactory`, así que se elimina con ella. `AddDbContextFactory<ApplicationDbContext>` se queda: crea el contexto de cada petición. No hay tests de endpoints: los de arquitectura revisan el tipo, y el comportamiento se comprueba por HTTP en la verificación final.

- [x] Borrar la consulta anterior, sus tests y la factoría de contextos

```bash
git rm src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContextFactory.cs
git rm src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs
git rm src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs
git rm src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryQuery.cs
git rm src/Aurora.Coinly.Infrastructure/Database/CoinlyDbContextFactory.cs
git rm test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs
```

- [x] Cambiar el endpoint, el registro y la petición de ejemplo

`src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (cambios):

```diff
@@ -591,6 +591,6 @@ Authorization: Bearer {{token}}
 GET {{host}}/plan?month=2026-12-01
 Authorization: Bearer {{token}}
 
-### Dashboard
-GET {{host}}/dashboard
+### Dashboard (today is the local date; without it, the UTC one is used)
+GET {{host}}/dashboard?today=2026-12-29
 Authorization: Bearer {{token}}
```

`src/Aurora.Coinly.Api/Endpoints/Dashboard/GetDashboard.cs` (cambios):

```diff
@@ -1,5 +1,4 @@
-using Aurora.Coinly.Application.Dashboard;
-using Aurora.Coinly.Application.Dashboard.GetSummary;
+using Aurora.Coinly.Application.Dashboard.Get;
 
 namespace Aurora.Coinly.Api.Endpoints.Dashboard;
 
@@ -10,19 +9,21 @@ public sealed class GetDashboard : IBaseEndpoint
         app.MapGet(
             "dashboard",
             async (
-                IQueryHandler<GetDashboardSummaryQuery, DashboardSummaryModel> handler,
+                [FromQuery(Name = "today")] DateOnly? today,
+                IQueryHandler<GetDashboardQuery, DashboardResponse> handler,
                 CancellationToken cancellationToken) =>
             {
-                var query = new GetDashboardSummaryQuery();
+                var query = new GetDashboardQuery(today);
 
-                Result<DashboardSummaryModel> result = await handler.Handle(query, cancellationToken);
+                Result<DashboardResponse> result = await handler.Handle(query, cancellationToken);
 
                 return result.Match(Results.Ok, ApiResponses.Problem);
             })
             .RequireAuthorization()
             .WithName("GetDashboard")
             .WithTags(EndpointTags.Dashboard)
-            .Produces<DashboardSummaryModel>(StatusCodes.Status200OK)
+            .Produces<DashboardResponse>(StatusCodes.Status200OK)
+            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 }
```

`src/Aurora.Coinly.Infrastructure/DependencyInjection.cs` (cambios):

```diff
@@ -88,9 +88,6 @@ public static class DependencyInjection
                 .UseSnakeCaseNamingConvention()
                 .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>()));
 
-        // DbContextFactory implementations
-        services.AddScoped<ICoinlyDbContextFactory, CoinlyDbContextFactory>();
-
         // IUnitOfWork implementation
         services.AddScoped<ICoinlyDbContext>(sp => sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());
 
```

- [x] Ver pasar todos los tests: `dotnet build "Aurora Coinly.slnx"` → 0 errores y 0 warnings; `dotnet test "Aurora Coinly.slnx" --no-build` → 853 tests, 0 fallos
- [x] Comprobar que no quedan usos: `grep -rnE 'DashboardSummary|ICoinlyDbContextFactory|CoinlyDbContextFactory' src test --include=*.cs` → sin resultados
- [x] Commit: `Replace the dashboard endpoint and remove the old summary query` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan). Los borrados ya quedaron añadidos con `git rm`

```bash
git add src/Aurora.Coinly.Api/Aurora.Coinly.Api.http
git add src/Aurora.Coinly.Api/Endpoints/Dashboard/GetDashboard.cs
git add src/Aurora.Coinly.Infrastructure/DependencyInjection.cs
git add docs/features/2026-006-dashboard-redesign/dashboard-redesign.plan.md
git commit -m "Replace the dashboard endpoint and remove the old summary query"
```

### Tarea 6: dejar de guardar el resumen mensual

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs`
- Modificar: `src/Aurora.Coinly.Application/GlobalUsings.cs`
- Borrar: `src/Aurora.Coinly.Application/Summary/GetListByYear/GetSummaryListByYearHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Summary/GetListByYear/GetSummaryListByYearQuery.cs`
- Borrar: `src/Aurora.Coinly.Application/Summary/MonthlySummaryModel.cs`
- Borrar: `src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/Process/UpdateSummaryOnTransactionPaidEventHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateSummaryOnTransactionUnpaidEventHandler.cs`
- Test, borrar: `test/Aurora.Coinly.Application.UnitTests/Summary/RecalculateMonth/RecalculateMonthlySummaryHandlerTests.cs`
- Test, modificar: `test/Aurora.Coinly.ArchitectureTests/ApplicationLayerTests.cs`

Se eliminan el recálculo, los dos manejadores de eventos que lo lanzaban y la consulta anual, que no tenía endpoint. Con ellos desaparecen los únicos `IDomainEventHandler<>`, y dos tests de arquitectura exigían al menos uno. La tabla y el agregado siguen hasta la tarea 8.

- [x] Borrar el recálculo, los manejadores, la consulta anual y sus tests

```bash
git rm src/Aurora.Coinly.Application/Summary/GetListByYear/GetSummaryListByYearHandler.cs
git rm src/Aurora.Coinly.Application/Summary/GetListByYear/GetSummaryListByYearQuery.cs
git rm src/Aurora.Coinly.Application/Summary/MonthlySummaryModel.cs
git rm src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryCommand.cs
git rm src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryHandler.cs
git rm src/Aurora.Coinly.Application/Transactions/Process/UpdateSummaryOnTransactionPaidEventHandler.cs
git rm src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateSummaryOnTransactionUnpaidEventHandler.cs
git rm test/Aurora.Coinly.Application.UnitTests/Summary/RecalculateMonth/RecalculateMonthlySummaryHandlerTests.cs
```

- [x] Quitar lo que los nombraba

`src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs` (cambios):

```diff
@@ -7,7 +7,6 @@ public interface ICoinlyDbContext : IAsyncDisposable
     DbSet<Category> Categories { get; }
     DbSet<Subcategory> Subcategories { get; }
     DbSet<ExpectedIncome> ExpectedIncomes { get; }
-    DbSet<MonthlySummary> MonthlySummaries { get; }
     DbSet<PaymentMethod> PaymentMethods { get; }
     DbSet<SavingsContribution> SavingsContributions { get; }
     DbSet<Transaction> Transactions { get; }
```

`src/Aurora.Coinly.Application/GlobalUsings.cs` (cambios):

```diff
@@ -12,9 +12,7 @@ global using Aurora.Coinly.Domain.ExpectedIncomes;
 global using Aurora.Coinly.Domain.Methods;
 global using Aurora.Coinly.Domain.SavingsContributions;
 global using Aurora.Coinly.Domain.Shared;
-global using Aurora.Coinly.Domain.Summary;
 global using Aurora.Coinly.Domain.Transactions;
-global using Aurora.Coinly.Domain.Transactions.Events;
 global using Aurora.Coinly.Domain.Users;
 global using Aurora.Coinly.Domain.Wallets;
 global using FluentValidation;
```

- [x] Ver fallar los tests de arquitectura: `dotnet build "Aurora Coinly.slnx"` y `dotnet test test/Aurora.Coinly.ArchitectureTests --no-build` → 2 fallos, `DomainEventHandlers_Should_BeSealed` y `DomainEventHandlers_Should_HaveEventHandlerSuffix`, con `should not be empty but was`
- [x] Aceptar que un evento no tenga manejadores. El resto de selectores sigue exigiendo al menos un tipo

`test/Aurora.Coinly.ArchitectureTests/ApplicationLayerTests.cs` (cambios):

```diff
@@ -120,7 +120,7 @@ public class ApplicationLayerTests : BaseTest
     [Fact]
     public void DomainEventHandlers_Should_BeSealed()
     {
-        PredicateList handlers = SelectImplementations(typeof(IDomainEventHandler<>));
+        PredicateList handlers = SelectConcreteTypes(typeof(IDomainEventHandler<>));
 
         handlers.Should().BeSealed().GetResult().IsSuccessful.ShouldBeTrue();
     }
@@ -128,7 +128,7 @@ public class ApplicationLayerTests : BaseTest
     [Fact]
     public void DomainEventHandlers_Should_HaveEventHandlerSuffix()
     {
-        PredicateList handlers = SelectImplementations(typeof(IDomainEventHandler<>));
+        PredicateList handlers = SelectConcreteTypes(typeof(IDomainEventHandler<>));
 
         handlers.Should().HaveNameEndingWith("EventHandler").GetResult().IsSuccessful.ShouldBeTrue();
     }
@@ -136,17 +136,21 @@ public class ApplicationLayerTests : BaseTest
     // A selector that matches nothing makes every rule pass, so each one must find at least one type.
     private static PredicateList SelectImplementations(Type contract)
     {
-        PredicateList types = Types.InAssembly(ApplicationAssembly)
-            .That()
-            .ImplementInterface(contract)
-            .And()
-            .AreNotAbstract();
+        PredicateList types = SelectConcreteTypes(contract);
 
         types.GetTypes().ShouldNotBeEmpty();
 
         return types;
     }
 
+    // On its own, only for the domain event handlers: an event can have none
+    private static PredicateList SelectConcreteTypes(Type contract) =>
+        Types.InAssembly(ApplicationAssembly)
+            .That()
+            .ImplementInterface(contract)
+            .And()
+            .AreNotAbstract();
+
     private static PredicateList SelectValidators()
     {
         PredicateList validators = Types.InAssembly(ApplicationAssembly)
```

- [x] Ver pasar todos los tests: `dotnet build "Aurora Coinly.slnx"` → 0 errores y 0 warnings; `dotnet test "Aurora Coinly.slnx" --no-build` → 846 tests, 0 fallos
- [x] Commit: `Stop storing the monthly summary` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan). Los borrados ya quedaron añadidos con `git rm`

```bash
git add src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs
git add src/Aurora.Coinly.Application/GlobalUsings.cs
git add test/Aurora.Coinly.ArchitectureTests/ApplicationLayerTests.cs
git add docs/features/2026-006-dashboard-redesign/dashboard-redesign.plan.md
git commit -m "Stop storing the monthly summary"
```

### Tarea 7: quitar los eventos de pago

**Skill:** `domain-entity`

**Ficheros:**
- Borrar: `src/Aurora.Coinly.Domain/Transactions/Events/TransactionPaidEvent.cs`
- Borrar: `src/Aurora.Coinly.Domain/Transactions/Events/TransactionUnpaidEvent.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Test, modificar: `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`

Nadie atiende ya `TransactionPaidEvent` ni `TransactionUnpaidEvent`. Los tests cambian de "se publica el evento" a "no se publica ninguno", y conservan lo que comprueban del estado, el saldo y el historial. Sobran las llamadas a `ClearDomainEvents`, porque una transacción no publica nada.

- [x] Cambiar los tests

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` (cambios):

```diff
@@ -1,4 +1,3 @@
-using Aurora.Coinly.Domain.Transactions.Events;
 using Aurora.Coinly.Domain.UnitTests.Categories;
 using Aurora.Coinly.Domain.UnitTests.Methods;
 using Aurora.Coinly.Domain.UnitTests.Users;
@@ -336,7 +335,7 @@ public class TransactionTests : BaseTest
         transaction.WalletId.Should().Be(wallet.Id);
         wallet.Balance.Should().Be(WalletData.InitialBalance);
         wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.Voided && x.Date == RevertedOn);
-        AssertUnpaidEvent(transaction);
+        transaction.DomainEvents.Should().BeEmpty();
     }
 
     [Fact]
@@ -377,7 +376,6 @@ public class TransactionTests : BaseTest
         var wallet = WalletData.GetEmptyWallet();
         var transaction = TransactionData.GetPaidTransaction(TransactionType.Income, wallet);
         wallet.AdjustBalance(new Money(5m, Currency.Usd), null, RevertedOn, TransactionData.UpdatedOnUtc);
-        transaction.ClearDomainEvents();
 
         // Act
         var result = transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);
@@ -425,7 +423,7 @@ public class TransactionTests : BaseTest
         transaction.UpdatedOnUtc.Should().Be(TransactionData.UpdatedOnUtc);
         wallet.Balance.Should().Be(WalletData.InitialBalance);
         wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.PaymentUndone && x.Date == RevertedOn);
-        AssertUnpaidEvent(transaction);
+        transaction.DomainEvents.Should().BeEmpty();
     }
 
     [Fact]
@@ -819,7 +817,6 @@ public class TransactionTests : BaseTest
         var transaction = TransactionData.GetPaidTransaction(category.Subcategories.First(), wallet);
         var balance = wallet.Balance;
         var subcategory = category.Subcategories.Last();
-        transaction.ClearDomainEvents();
 
         // Act
         var result = Update(transaction, description: "Other description", subcategory: subcategory);
@@ -841,7 +838,6 @@ public class TransactionTests : BaseTest
         // Arrange
         var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, WalletData.GetWallet());
         var subcategory = GetSubcategory(TransactionType.Expense);
-        transaction.ClearDomainEvents();
 
         // Act
         var result = Update(transaction, subcategory: subcategory);
@@ -1044,13 +1040,6 @@ public class TransactionTests : BaseTest
         transaction.DomainEvents.Should().BeEmpty();
     }
 
-    private static void AssertUnpaidEvent(Transaction transaction)
-    {
-        var domainEvent = AssertDomainEventWasPublished<TransactionUnpaidEvent>(transaction);
-        domainEvent.TransactionId.Should().Be(transaction.Id);
-        domainEvent.PaymentDate.Should().Be(TransactionDate);
-    }
-
     private static void AssertPaymentFails(Wallet wallet, BaseError error)
     {
         var transaction = GetPendingExpense();
@@ -1087,7 +1076,7 @@ public class TransactionTests : BaseTest
         transaction.WalletId.Should().Be(wallet.Id);
         wallet.Balance.Amount.Should().Be(expectedBalance);
         wallet.Operations.Should().ContainSingle(x => x.TransactionId == transaction.Id && x.Date == paymentDate);
-        AssertDomainEventWasPublished<TransactionPaidEvent>(transaction).TransactionId.Should().Be(transaction.Id);
+        transaction.DomainEvents.Should().BeEmpty();
     }
 
     private static void AssertFails(Result<Transaction> result, BaseError error)
```

- [x] Verlos fallar: `dotnet build "Aurora Coinly.slnx"` y `dotnet test test/Aurora.Coinly.Domain.UnitTests --no-build --filter-class "Aurora.Coinly.Domain.UnitTests.Transactions.TransactionTests"` → 12 fallos de 65, todos porque `DomainEvents` no está vacío
- [x] Borrar los eventos y dejar de publicarlos

```bash
git rm src/Aurora.Coinly.Domain/Transactions/Events/TransactionPaidEvent.cs
git rm src/Aurora.Coinly.Domain/Transactions/Events/TransactionUnpaidEvent.cs
```

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (cambios):

```diff
@@ -1,6 +1,5 @@
 using Aurora.Coinly.Domain.Categories;
 using Aurora.Coinly.Domain.Methods;
-using Aurora.Coinly.Domain.Transactions.Events;
 using Aurora.Coinly.Domain.Wallets;
 
 namespace Aurora.Coinly.Domain.Transactions;
@@ -255,8 +254,6 @@ public sealed class Transaction : BaseEntity
             {
                 return Result.Fail<Transaction>(result.Error);
             }
-
-            AddDomainEvent(new TransactionUnpaidEvent(Id, PaymentDate!.Value));
         }
 
         // It keeps its wallet and payment date, so it can still be found by them
@@ -285,8 +282,6 @@ public sealed class Transaction : BaseEntity
             return Result.Fail<Transaction>(result.Error);
         }
 
-        AddDomainEvent(new TransactionUnpaidEvent(Id, PaymentDate!.Value));
-
         Status = TransactionStatus.Pending;
         PaymentDate = null;
         PaidOnUtc = null;
@@ -346,8 +341,6 @@ public sealed class Transaction : BaseEntity
         {
             wallet.Withdraw(this, paidOnUtc);
         }
-
-        AddDomainEvent(new TransactionPaidEvent(Id));
     }
 
     private void SetSubcategory(Subcategory subcategory)
```

- [x] Ver pasar todos los tests: `dotnet build "Aurora Coinly.slnx"` → 0 errores y 0 warnings; `dotnet test "Aurora Coinly.slnx" --no-build` → 846 tests, 0 fallos
- [x] Commit: `Remove the payment events that nothing handles` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan). Los borrados ya quedaron añadidos con `git rm`

```bash
git add src/Aurora.Coinly.Domain/Transactions/Transaction.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs
git add docs/features/2026-006-dashboard-redesign/dashboard-redesign.plan.md
git commit -m "Remove the payment events that nothing handles"
```

### Tarea 8: quitar el agregado `MonthlySummary` y su tabla

**Skill:** `domain-entity`

**Ficheros:**
- Borrar: `src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs`
- Borrar: `src/Aurora.Coinly.Infrastructure/Configurations/MonthlySummaryConfiguration.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs`
- Crear: `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RemoveMonthlySummary.Designer.cs`
- Crear: `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RemoveMonthlySummary.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs`
- Test, borrar: `test/Aurora.Coinly.Domain.UnitTests/Summary/MonthlySummaryTests.cs`

El agregado, su configuración y su `DbSet` van en el mismo commit que la migración, para que el modelo y la última migración coincidan en cada commit. Se elimina también el índice por usuario y fecha de pago, que solo servía al resumen.

- [x] Borrar el agregado, su configuración y sus tests

```bash
git rm src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs
git rm src/Aurora.Coinly.Infrastructure/Configurations/MonthlySummaryConfiguration.cs
git rm test/Aurora.Coinly.Domain.UnitTests/Summary/MonthlySummaryTests.cs
```

- [x] Quitar el `DbSet` y el índice

`src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs` (cambios):

```diff
@@ -32,9 +32,6 @@ internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transa
 
         builder.HasIndex(x => new { x.UserId, x.TransactionDate });
 
-        // The monthly summary adds up what a user paid in a month
-        builder.HasIndex(x => new { x.UserId, x.PaymentDate });
-
         builder
             .HasOne(x => x.Subcategory)
             .WithMany()
```

`src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs` (cambios):

```diff
@@ -5,7 +5,6 @@ using Aurora.Coinly.Domain.Categories;
 using Aurora.Coinly.Domain.ExpectedIncomes;
 using Aurora.Coinly.Domain.Methods;
 using Aurora.Coinly.Domain.SavingsContributions;
-using Aurora.Coinly.Domain.Summary;
 using Aurora.Coinly.Domain.Transactions;
 using Aurora.Coinly.Domain.Users;
 using Aurora.Coinly.Domain.Wallets;
@@ -23,7 +22,6 @@ public sealed class ApplicationDbContext(
     public DbSet<Category> Categories { get; set; } = null!;
     public DbSet<Subcategory> Subcategories { get; set; } = null!;
     public DbSet<ExpectedIncome> ExpectedIncomes { get; set; } = null!;
-    public DbSet<MonthlySummary> MonthlySummaries { get; set; } = null!;
     public DbSet<PaymentMethod> PaymentMethods { get; set; } = null!;
     public DbSet<SavingsContribution> SavingsContributions { get; set; } = null!;
     public DbSet<Transaction> Transactions { get; set; } = null!;
```

- [x] Generar la migración, sin editarla a mano. EF avisa de una posible pérdida de datos, y es lo esperado:

```bash
dotnet build "Aurora Coinly.slnx"
dotnet ef migrations add RemoveMonthlySummary --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --output-dir Database/Migrations
```

- [x] Revisar que el `Up` solo hace dos cosas, eliminar `coinly.monthly_summaries` y `ix_transactions_user_id_payment_date`, y que el `Down` recrea las dos
- [x] Probarla en una base desechable, sin tocar los contenedores `Aurora.Coinly.*`. Los cuatro `database update` terminan con `Done.`, y la consulta de después de cada uno muestra la tabla y el índice con `RedesignBudgets` y dos huecos con `RemoveMonthlySummary`. En el primero, EF registra un `Failed executing DbCommand` al buscar su tabla de historial, que aún no existe: es normal

```bash
docker run -d --rm --name coinly-plan-check -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=coinlycheck -p 127.0.0.1:55432:5432 postgres:17
sleep 6
export ConnectionStrings__AuroraCoinlyConnection="Host=localhost;Port=55432;Database=coinlycheck;Username=postgres;Password=postgres"
dotnet build "Aurora Coinly.slnx"
for m in RedesignBudgets RemoveMonthlySummary RedesignBudgets RemoveMonthlySummary; do
  dotnet ef database update "$m" --no-build --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --connection "$ConnectionStrings__AuroraCoinlyConnection"
  docker exec coinly-plan-check psql -U postgres -d coinlycheck -Atc "SELECT to_regclass('coinly.monthly_summaries'), to_regclass('coinly.ix_transactions_user_id_payment_date')"
done
```

- [x] `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` → `No changes have been made to the model since the last migration.`
- [x] Ver pasar todos los tests: `dotnet build "Aurora Coinly.slnx"` → 0 errores y 0 warnings; `dotnet test "Aurora Coinly.slnx" --no-build` → 844 tests, 0 fallos
- [x] Commit: `Remove the monthly summary table` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan). Los borrados ya quedaron añadidos con `git rm`

```bash
git add src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs
git add src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs
git add src/Aurora.Coinly.Infrastructure/Database/Migrations/*_RemoveMonthlySummary.Designer.cs
git add src/Aurora.Coinly.Infrastructure/Database/Migrations/*_RemoveMonthlySummary.cs
git add src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs
git add docs/features/2026-006-dashboard-redesign/dashboard-redesign.plan.md
git commit -m "Remove the monthly summary table"
```

### Tarea 9: documentación, rules y skills

**Skill:** —

**Ficheros:**
- Modificar: `.claude/agents/code-reviewer.md`
- Modificar: `.claude/rules/architecture-tests.md`
- Modificar: `.claude/rules/concurrency.md`
- Modificar: `.claude/rules/domain-events-outbox.md`
- Modificar: `.claude/rules/domain-model.md`
- Modificar: `.claude/rules/ef-core-queries.md`
- Modificar: `.claude/rules/unit-tests.md`
- Modificar: `.claude/skills/backlog/SKILL.md`
- Modificar: `.claude/skills/create-feature/SKILL.md`
- Modificar: `.claude/skills/create-feature/references/query-slice.md`
- Modificar: `.claude/skills/domain-entity/SKILL.md`
- Modificar: `.claude/skills/domain-entity/references/aggregate-root.md`
- Modificar: `.claude/skills/domain-entity/references/errors-and-events.md`
- Modificar: `.claude/skills/domain-entity/references/value-objects.md`
- Modificar: `.claude/skills/story/SKILL.md`
- Modificar: `.claude/skills/unit-testing/SKILL.md`
- Modificar: `CLAUDE.md`
- Modificar: `README.md`

Quita lo que describía el resumen mensual, la factoría de contextos y el total en USD, y recoge lo que sirve para lo siguiente: las cifras se calculan al consultar, las consultas van en secuencia y hoy ningún evento tiene manejador.

- [x] Actualizar la documentación. Los `diff` van sin contexto: cada bloque sustituye las líneas con `-` por las líneas con `+`

`.claude/agents/code-reviewer.md` (cambios):

```diff
@@ -38 +38 @@ Dependencies point inward. `test/Aurora.Coinly.ArchitectureTests` already enforc
-- **Domain events**: `sealed class` inheriting `DomainEvent`, suffix `Event` (`TransactionPaidEvent`), one file per event in `{Aggregate}/Events/`, never `sealed record`. Raised by the aggregate (`AddDomainEvent`), never by a handler.
+- **Domain events**: `sealed class` inheriting `DomainEvent`, suffix `Event` (`UserCreatedDomainEvent`), one file per event in `{Aggregate}/Events/`, never `sealed record`. Raised by the aggregate (`AddDomainEvent`), never by a handler.
@@ -54 +54 @@ Dependencies point inward. `test/Aurora.Coinly.ArchitectureTests` already enforc
-- Handlers depend on `ICoinlyDbContext` / `ICoinlyDbContextFactory`, never on `ApplicationDbContext` or `DbContext`.
+- Handlers depend on `ICoinlyDbContext`, never on `ApplicationDbContext` or `DbContext`.
```

`.claude/rules/architecture-tests.md` (cambios):

```diff
@@ -18 +18 @@ What they enforce is listed in `CLAUDE.md` ("Conventions enforced by architectur
-- **A reflection test that selects zero types passes silently.** When adding one, verify the selector actually matches something before trusting the green. In `ApplicationLayerTests`, `SelectImplementations` and `SelectValidators` assert `ShouldNotBeEmpty()` before returning the selection.
+- **A reflection test that selects zero types passes silently.** When adding one, verify the selector actually matches something before trusting the green. In `ApplicationLayerTests`, `SelectImplementations` and `SelectValidators` assert `ShouldNotBeEmpty()` before returning the selection. The two rules for domain event handlers use `SelectConcreteTypes`, which doesn't assert it, because no event has a handler today.
```

`.claude/rules/concurrency.md` (cambios):

```diff
@@ -36 +36 @@ Unique index violations (`23505`: `users.email`, `user_tokens.refresh_token_hash
-`Wallet`, `Transaction`, `Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`, `MonthlySummary`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. It matters most in `Wallet`, whose balance is read, changed in memory and written back. Two simultaneous operations on the same wallet (two transfers, two payments) can lose one update, leaving a balance its `WalletHistory` doesn't explain. In `Transaction`, voiding or undoing the same payment twice at once can put the money back twice. Keep it in mind when adding an operation that moves money, and don't describe the balance as safe under concurrency. Creating two budgets for the same subcategory at once can leave both in the same months, because the overlap is only checked in memory: queries show both, and the spending goes to one of them. The person fixes it by deleting the other.
+`Wallet`, `Transaction`, `Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. It matters most in `Wallet`, whose balance is read, changed in memory and written back. Two simultaneous operations on the same wallet (two transfers, two payments) can lose one update, leaving a balance its `WalletHistory` doesn't explain. In `Transaction`, voiding or undoing the same payment twice at once can put the money back twice. Keep it in mind when adding an operation that moves money, and don't describe the balance as safe under concurrency. Creating two budgets for the same subcategory at once can leave both in the same months, because the overlap is only checked in memory: queries show both, and the spending goes to one of them. The person fixes it by deleting the other.
```

`.claude/rules/domain-events-outbox.md` (cambios):

```diff
@@ -20 +20 @@ paths:
-Side effects on other aggregates are handled this way:
+No event has a handler today, and transactions raise none. The outbox stays for the `Users` events and for side effects to come (reminders and notifications are on the roadmap). Such an effect is **eventually consistent**: it lags the change by up to one job interval (60 s in `appsettings.Development.json`).
@@ -22,8 +22 @@ Side effects on other aggregates are handled this way:
-| Event | Raised when | Recalculates |
-|---|---|---|
-| `TransactionPaidEvent` | A transaction is registered as paid, confirmed or paid | The summary |
-| `TransactionUnpaidEvent` | A paid transaction is voided or its payment undone. Carries the payment date it had | The summary of that month |
-
-Planning, discarding and voiding a pending transaction raise no event, because it counted nowhere. Neither do wallet transfers and balance adjustments, so they never reach the summary. This effect is **eventually consistent**: the monthly summary lags the transaction by up to one job interval (60 s in `appsettings.Development.json`).
-
-Budgets, goals, contributions and the plan of a month use no events: what was spent or set aside is added up on every query, so it is never late or wrong because of a failed message. Prefer this for a figure that can be calculated with one grouped query over a month or a year. Ending a budget when its subcategory is archived isn't an event either: it goes in the same save, because the next request may already depend on it.
+The dashboard, budgets, goals, contributions and the plan of a month use no events: what was spent or set aside is added up on every query, so it is never late or wrong because of a failed message. Prefer this for a figure that can be calculated with one grouped query over a month or a year. Ending a budget when its subcategory is archived isn't an event either: it goes in the same save, because the next request may already depend on it.
@@ -38 +31 @@ The `Users` events (`UserCreatedDomainEvent`, `UserPasswordChangedDomainEvent`,
-- **Recalculate, don't add or subtract.** `RecalculateMonthlySummaryCommand` adds up the paid transactions of the month again, for every currency. It reads the current state, so running it twice, late or out of order (paid and voided within the same minute) gives the same result, and the next event of a month repairs it if one failed. A new effect follows the same shape.
+- **Recalculate, don't add or subtract.** A handler that keeps a figure reads the current state and works it out again. Running it twice, late or out of order then gives the same result, and the next event repairs it if one failed.
@@ -44 +37 @@ The `Users` events (`UserCreatedDomainEvent`, `UserPasswordChangedDomainEvent`,
-- A failed message is therefore a lost side effect: a paid transaction whose summary was never updated. Find them with `SELECT * FROM coinly.outbox_messages WHERE is_processed AND error <> '' ORDER BY occurred_on_utc DESC`. Recovering means fixing the cause and setting `is_processed = false` on those rows, which re-runs **every** handler of the event — so handlers must be idempotent before anyone does that.
+- A failed message is therefore a lost side effect. Find them with `SELECT * FROM coinly.outbox_messages WHERE is_processed AND error <> '' ORDER BY occurred_on_utc DESC`. Recovering means fixing the cause and setting `is_processed = false` on those rows, which re-runs **every** handler of the event — so handlers must be idempotent before anyone does that.
```

`.claude/rules/domain-model.md` (cambios):

```diff
@@ -18 +18 @@ Enums are persisted as strings (`HasConversion<string>().HasMaxLength(40)`), so
-- A factory that validates returns `Result<T>` and never throws: `Color.Create`, `DateRange.Create`, `Email.Create` and `Password.Create` fail with errors from `ColorErrors`, `DateRangeErrors`, `EmailErrors` and `PasswordErrors`. Handlers check `IsSuccessful` and return the error, even when a validator already covers the input: the factory is the invariant, and not every command or query has a validator. Domain code that builds a value from input it controls (`DateRange.OfMonth`, `MonthlySummary`) reads `.Value` directly. Validation lives in the factory, not the private constructor, because EF Core materializes owned types through that constructor. `Login` maps a malformed email, an unknown user, an inactive user and a wrong password all to `AuthenticationErrors.InvalidCredentials` (401), and runs `IPasswordHasher.VerifyDummy` when there's no hash to check, so neither the response nor its timing reveals which one failed.
+- A factory that validates returns `Result<T>` and never throws: `Color.Create`, `DateRange.Create`, `Email.Create` and `Password.Create` fail with errors from `ColorErrors`, `DateRangeErrors`, `EmailErrors` and `PasswordErrors`. Handlers check `IsSuccessful` and return the error, even when a validator already covers the input: the factory is the invariant, and not every command or query has a validator. Domain code that builds a value from input it controls (`DateRange.OfMonth`) reads `.Value` directly. Validation lives in the factory, not the private constructor, because EF Core materializes owned types through that constructor. `Login` maps a malformed email, an unknown user, an inactive user and a wrong password all to `AuthenticationErrors.InvalidCredentials` (401), and runs `IPasswordHasher.VerifyDummy` when there's no hash to check, so neither the response nor its timing reveals which one failed.
@@ -26 +26 @@ Enums are persisted as strings (`HasConversion<string>().HasMaxLength(40)`), so
-- Every amount is a `Money`, never a bare `decimal` on an entity. `MonthlySummary` (`TotalIncome`, `TotalExpense`) is the existing exception; don't copy it. The precision lives in `Money.Precision` and `Money.Scale` (9, 2): EF maps amounts with `.HasMoneyColumnType()` (`numeric(9, 2)`) and validators use `MustBePositiveAmount()` (> 0) or `MustBeNonNegativeAmount()` (>= 0) from `MoneyRuleExtensions`.
+- Every amount is a `Money`, never a bare `decimal` on an entity. The precision lives in `Money.Precision` and `Money.Scale` (9, 2): EF maps amounts with `.HasMoneyColumnType()` (`numeric(9, 2)`) and validators use `MustBePositiveAmount()` (> 0) or `MustBeNonNegativeAmount()` (>= 0) from `MoneyRuleExtensions`.
@@ -28 +28 @@ Enums are persisted as strings (`HasConversion<string>().HasMaxLength(40)`), so
-- The dashboard aggregates in a fixed `USD` (`GetDashboardSummaryHandler.CurrencyCode`). Multi-currency is on the roadmap; until then, a feature that sums across wallets must either filter by currency or say in its spec why it doesn't need to.
+- Amounts of different currencies are never added up or converted. A feature that sums across wallets or transactions groups by currency and returns one figure for each, as the dashboard and the plan of a month do.
```

`.claude/rules/ef-core-queries.md` (cambios):

```diff
@@ -20 +20 @@ Coinly is single-tenant per user: wallets, categories, methods, transactions, bu
-## Parallel queries
+## Several queries in one handler
@@ -22 +22 @@ Coinly is single-tenant per user: wallets, categories, methods, transactions, bu
-`ICoinlyDbContext` is a single `DbContext` and is not thread-safe. A handler that runs several queries concurrently (`Task.WhenAll`) creates one context per query with `ICoinlyDbContextFactory.CreateDbContextAsync` and disposes it (`await using`), as `GetDashboardSummaryHandler` does. Don't start two queries on the injected `ICoinlyDbContext` at once — EF throws "A second operation was started on this context instance".
+`ICoinlyDbContext` is a single `DbContext` and is not thread-safe: starting two queries on it at once (`Task.WhenAll`) throws "A second operation was started on this context instance". Await them one after another, as `GetDashboardHandler` and `GetMonthlyPlanHandler` do. The dashboard used to run them in parallel, with one context each; it was removed because a few small queries of one person don't need several connections. `PerformanceBehavior` warns when a request goes over 500 ms.
@@ -36 +36,2 @@ What was spent and what was set aside is never stored. Use the shared queries, s
-- `GetSpendingAsync` (`Budgets/SpendingExtensions.cs`): paid and pending expenses by **purchase date**, grouped by subcategory and currency. The monthly summary still counts by payment date.
+- `GetPurchases` (`Budgets/SpendingExtensions.cs`): the paid and pending expenses of a date range, by **purchase date**. The dashboard groups them by category, and `GetSpendingAsync` by subcategory.
+- `GetSpendingAsync` (`Budgets/SpendingExtensions.cs`): those purchases, added up by subcategory and currency.
```

`.claude/rules/unit-tests.md` (cambios):

```diff
@@ -22 +22 @@ The `unit-testing` skill covers only the Domain project so far.
-Domain methods take timestamps as parameters, so tests never need a clock. Existing builders pass `DateTime.UtcNow`/`DateTime.Now`; new fixtures and any test that asserts a date, a month or its boundaries (budgets, goals, summaries) use fixed constants on the data class. A test that depends on today's date passes or fails depending on when it runs.
+Domain methods take timestamps as parameters, so tests never need a clock. Existing builders pass `DateTime.UtcNow`/`DateTime.Now`; new fixtures and any test that asserts a date, a month or its boundaries (budgets, goals, the dashboard) use fixed constants on the data class. A test that depends on today's date passes or fails depending on when it runs.
@@ -32 +31,0 @@ In Application tests, substitute `IDateTimeService` and return a fixed `UtcNow`/
-- Handlers that run parallel queries take `ICoinlyDbContextFactory`; substitute `CreateDbContextAsync` to return a seeded context per call.
```

`.claude/skills/backlog/SKILL.md` (cambios):

```diff
@@ -21 +21 @@ El trabajo de Coinly se registra en su proyecto de Flowboard. **No llames a la A
-- Si el feature está en "Under consideration" del roadmap (p. ej. cuentas compartidas o integración bancaria) o rompe algo que hoy es fijo en el producto (cada dato pertenece a un solo usuario, el dashboard suma en USD), dilo explícitamente. No lo reformules en silencio: es una decisión de producto del usuario.
+- Si el feature está en "Under consideration" del roadmap (p. ej. cuentas compartidas o integración bancaria) o rompe algo que hoy es fijo en el producto (cada dato pertenece a un solo usuario, las monedas no se suman ni se convierten), dilo explícitamente. No lo reformules en silencio: es una decisión de producto del usuario.
```

`.claude/skills/create-feature/SKILL.md` (cambios):

```diff
@@ -42 +42 @@ The domain entity must already exist — if it does not, or a business rule has
-- **Data access through `ICoinlyDbContext`.** Use `ICoinlyDbContextFactory` only when a handler runs several queries in parallel (`GetDashboardSummaryHandler`). Application never references Infrastructure.
+- **Data access through `ICoinlyDbContext`.** A handler with several queries awaits them one after another (`GetDashboardHandler`). Application never references Infrastructure.
@@ -61 +61 @@ Logging wraps validation so the log captures the full round-trip, including vali
-A side effect that recalculates another aggregate (the monthly summary) is a domain event handler, not a second write in the command handler. The exception is ending a budget, a goal or a contribution when its subcategory or wallet is archived, which goes in the same save (`RecurringAmountExtensions.EndAsync`). An event handler is named `{Effect}On{Event}EventHandler : IDomainEventHandler<TEvent>` in the folder of the use case that raises the event (`Transactions/Process/UpdateSummaryOnTransactionPaidEventHandler.cs`). It builds a command and calls that command's handler; on failure it throws `AuroraCoinlyException` so the outbox records the error. See `.claude/rules/domain-events-outbox.md`.
+A figure that one grouped query can work out (what was spent, what is left) is never stored, so it needs no event. A side effect that does change another aggregate is a domain event handler, not a second write in the command handler. The exception is ending a budget, a goal or a contribution when its subcategory or wallet is archived, which goes in the same save (`RecurringAmountExtensions.EndAsync`). An event handler is named `{Effect}On{Event}EventHandler : IDomainEventHandler<TEvent>` in the folder of the use case that raises the event. None exists today. It builds a command and calls that command's handler; on failure it throws `AuroraCoinlyException` so the outbox records the error. See `.claude/rules/domain-events-outbox.md`.
@@ -74 +74 @@ A side effect that recalculates another aggregate (the monthly summary) is a dom
-| Event handler | `{Effect}On{Event}EventHandler` | `UpdateSummaryOnTransactionPaidEventHandler` |
+| Event handler | `{Effect}On{Event}EventHandler` | `SendWelcomeEmailOnUserCreatedEventHandler` |
```

`.claude/skills/create-feature/references/query-slice.md` (cambios):

```diff
@@ -17 +17 @@ src/Aurora.Coinly.Application/{Feature}/
-`Users/GetUserById` (`UserProfileResponse`), and `GetById` and `GetList` of Categories, Methods, Wallets, Transactions, Budgets and AnnualGoals (`CategoryResponse`, `CategorySummaryResponse`) follow this shape. Summary and Dashboard still return a `{Entity}Model` shared one level up, with a `ToModel()` extension: move a feature to per-use-case responses when you change its queries, not in an unrelated change.
+`Users/GetUserById` (`UserProfileResponse`), and `GetById` and `GetList` of Categories, Methods, Wallets, Transactions, Budgets and AnnualGoals (`CategoryResponse`, `CategorySummaryResponse`) follow this shape, and so do the queries that aren't about one entity (`Dashboard/Get`, `MonthlyPlan/Get`).
```

`.claude/skills/domain-entity/SKILL.md` (cambios):

```diff
@@ -43 +43 @@ Once the entity exists, continue with the `create-feature` skill for the use cas
-| Domain event | Signals a state change other aggregates react to | `DomainEvent` | `TransactionPaidEvent` |
+| Domain event | Signals a state change other aggregates react to | `DomainEvent` | `UserCreatedDomainEvent` |
```

`.claude/skills/domain-entity/references/aggregate-root.md` (cambios):

```diff
@@ -197 +197 @@ public sealed class {Entity} : BaseEntity
-`User`, `UserToken`, `Category`, `Subcategory`, `PaymentMethod`, `Wallet`, `WalletHistory`, `Transaction` and the aggregates that inherit `RecurringAmount` (`Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`) follow this shape. `MonthlySummary` still builds through the parameterless constructor with an object initializer. Move one to this shape when you change its factory, not in an unrelated change.
+`User`, `UserToken`, `Category`, `Subcategory`, `PaymentMethod`, `Wallet`, `WalletHistory`, `Transaction` and the aggregates that inherit `RecurringAmount` (`Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`) follow this shape.
```

`.claude/skills/domain-entity/references/errors-and-events.md` (cambios):

```diff
@@ -52 +52 @@ public static class {Entity}Errors
-Each event has **its own file** in the `Events/` folder of its aggregate, with the matching namespace (`Transactions/Events/TransactionPaidEvent.cs`). Moving or renaming one breaks its pending outbox messages. Each is a `sealed class` inheriting `DomainEvent`, which supplies `Id` and `OccurredOnUtc`. The name ends with `Event` — the architecture tests check both.
+Each event has **its own file** in the `Events/` folder of its aggregate, with the matching namespace (`Users/Events/UserCreatedDomainEvent.cs`). Moving or renaming one breaks its pending outbox messages. Each is a `sealed class` inheriting `DomainEvent`, which supplies `Id` and `OccurredOnUtc`. The name ends with `Event` — the architecture tests check both.
```

`.claude/skills/domain-entity/references/value-objects.md` (cambios):

```diff
@@ -37 +37 @@ if (!color.IsSuccessful)
-Domain code that builds a value from input it controls (`DateRange.OfMonth`, `MonthlySummary.GetSummaryPeriod`) reads `.Value` directly. Tests do the same with literal input: `Color.Create("#000000").Value`.
+Domain code that builds a value from input it controls (`DateRange.OfMonth`) reads `.Value` directly. Tests do the same with literal input: `Color.Create("#000000").Value`.
```

`.claude/skills/story/SKILL.md` (cambios):

```diff
@@ -35 +35 @@ Presenta en el chat, siguiendo `docs/templates/story.md`:
-   - Si el resultado aparece en otra parte (el resumen mensual, el periodo de un presupuesto), no exijas que sea inmediato: esos efectos llegan unos segundos después.
+   - Las cifras del dashboard, los presupuestos y el plan cambian al momento. Solo si el resultado llega por un evento de dominio (hoy no hay ninguno) no exijas que sea inmediato.
```

`.claude/skills/unit-testing/SKILL.md` (cambios):

```diff
@@ -124 +124 @@ result.Error.Should().Be(WalletErrors.InsufficientFunds);
-var result = transaction.Pay(wallet, paymentDate, updatedOnUtc);
+var user = UserData.GetUser();
@@ -126,4 +126,2 @@ var result = transaction.Pay(wallet, paymentDate, updatedOnUtc);
-result.IsSuccessful.Should().BeTrue();
-
-var domainEvent = AssertDomainEventWasPublished<TransactionPaidEvent>(transaction);
-domainEvent.TransactionId.Should().Be(transaction.Id);
+var domainEvent = AssertDomainEventWasPublished<UserCreatedDomainEvent>(user);
+domainEvent.UserId.Should().Be(user.Id);
```

`CLAUDE.md` (cambios):

```diff
@@ -62 +62 @@ Handlers return `Result` / `Result<T>` (Domain `Abstractions/Result.cs`) instead
-- Domain events derive from `DomainEvent`, are `sealed`, and end with `Event` (e.g. `TransactionPaidEvent`). They go in the `Events/` folder of their aggregate, one file per event, as in `Transactions/Events/`.
+- Domain events derive from `DomainEvent`, are `sealed`, and end with `Event` (e.g. `UserCreatedDomainEvent`). They go in the `Events/` folder of their aggregate, one file per event, as in `Users/Events/`.
@@ -72 +72 @@ Domain events are **not** dispatched in-process on save. Flow:
-Event handlers typically delegate to another command handler (e.g. `UpdateSummaryOnTransactionPaidEventHandler` → `RecalculateMonthlySummaryCommand`), which is how side effects like `MonthlySummary` happen. Budgets use no events: what was spent is added up on every query. They recalculate from the transactions instead of adding and subtracting, so they can run twice or out of order. Changing an event's shape affects already-persisted outbox rows.
+No event has a handler today: only `User` raises events, and the job just marks them as processed. The dashboard, the budgets and the plan of a month use no events: their figures are added up on every query. A new event handler delegates to another command handler and recalculates instead of adding and subtracting, so it can run twice or out of order. Changing an event's shape affects already-persisted outbox rows.
@@ -77 +77 @@ Event handlers typically delegate to another command handler (e.g. `UpdateSummar
-- Application code depends on `ICoinlyDbContext` (scoped, one context per request). For handlers that need parallel queries, use `ICoinlyDbContextFactory.CreateDbContextAsync` to get independent contexts (see `GetDashboardSummaryHandler`).
+- Application code depends on `ICoinlyDbContext` (scoped, one context per request). A handler with several queries awaits them one after another (see `GetDashboardHandler`).
```

`README.md` (cambios):

```diff
@@ -72 +72 @@ The current version is **1.0.0**.
-- **Plan** (`POST /aurora/coinly/transactions/planned`): Write down an income or an expense that is expected to happen. It doesn't change any balance or summary, and doesn't count as spent in a budget.
+- **Plan** (`POST /aurora/coinly/transactions/planned`): Write down an income or an expense that is expected to happen. It doesn't change any balance, and doesn't count as spent in a budget.
@@ -81 +80,0 @@ The current version is **1.0.0**.
-- **Automatic monthly summary**: Paid income and expenses automatically update monthly totals (MonthlySummary), one per currency. Voiding or undoing a payment corrects them.
@@ -112,9 +111,6 @@ Everything here is a monthly amount that repeats until it changes or ends: it is
-- **Unified dashboard** (`GET /aurora/coinly/dashboard`): Summary for the main UI.
-  - Total balance.
-  - Summary cards: current vs previous month income and expenses (with % change).
-  - Monthly trends: last 12 months (income, expenses).
-  - Expenses by category (top categories for the month).
-  - Expenses by category group (top groups for the month).
-  - Recent transactions (pending and paid).
-  - Upcoming pending payments.
-  - List of active wallets with their balance and type.
+- **Dashboard** (`GET /aurora/coinly/dashboard?today=2026-12-29`): Everything the home screen needs in one call. `today` is the person's local date; without it, the UTC one is used.
+  - **What is left**, in each currency: the money in daily wallets minus everything owed on credit, with the debt of each payment method. Savings are shown apart.
+  - **Spending of the month**, in each currency: total and by category, by purchase date, paid or pending.
+  - **What is coming**: planned transactions and credit payments of the next 60 days, with the overdue ones first. The purchases of one payment method due on the same date are a single payment.
+  - **Active wallets**, with their balance, type, and purpose.
+- Nothing is stored: every figure is added up on each query, so it is always up to date.
@@ -130 +126 @@ Everything here is a monthly amount that repeats until it changes or ends: it is
-- **Outbox**: A background job delivers domain events every `Outbox:IntervalInSeconds`, so their effects (the monthly summary) are not immediate. Each event is tried once; a failure is recorded in the `error` column of `coinly.outbox_messages`.
+- **Outbox**: A background job delivers domain events every `Outbox:IntervalInSeconds`, so their effects are not immediate. Only user events exist today, and nothing reacts to them yet. Each event is tried once; a failure is recorded in the `error` column of `coinly.outbox_messages`.
@@ -136 +132 @@ Everything here is a monthly amount that repeats until it changes or ends: it is
-- **Domain events**: For side effects (e.g. updating the monthly summary when a transaction is paid).
+- **Domain events**: For side effects, delivered through the outbox.
@@ -258 +254 @@ Planned features and improvements for future versions:
-- **Extended dashboard API**: More charts and metrics (period comparisons, projections).
+- **Reports**: Income and expenses month by month, period comparisons, and projections.
```

> Desviación: se corrigen también dos menciones que el plan no recogía, en ficheros de esta tarea: la fila de `ef-core-queries.md` en la tabla de rules de `CLAUDE.md` ("parallel queries with the factory") y "summaries" en la lista de datos con `UserId` de `ef-core-queries.md`.

- [x] Comprobar que no quedan nombres antiguos: `grep -rnE 'MonthlySummar|TransactionPaid|TransactionUnpaid|DashboardSummary|ICoinlyDbContextFactory|RecalculateMonth' README.md CLAUDE.md .claude src test --include=*.md --include=*.cs | grep -vE '/obj/|Migrations/'` → sin resultados
- [x] Ver pasar todos los tests: `dotnet build "Aurora Coinly.slnx"` → 0 errores y 0 warnings; `dotnet test "Aurora Coinly.slnx" --no-build` → 844 tests, 0 fallos
- [x] Commit: `Document the dashboard redesign` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add .claude/agents/code-reviewer.md
git add .claude/rules/architecture-tests.md
git add .claude/rules/concurrency.md
git add .claude/rules/domain-events-outbox.md
git add .claude/rules/domain-model.md
git add .claude/rules/ef-core-queries.md
git add .claude/rules/unit-tests.md
git add .claude/skills/backlog/SKILL.md
git add .claude/skills/create-feature/SKILL.md
git add .claude/skills/create-feature/references/query-slice.md
git add .claude/skills/domain-entity/SKILL.md
git add .claude/skills/domain-entity/references/aggregate-root.md
git add .claude/skills/domain-entity/references/errors-and-events.md
git add .claude/skills/domain-entity/references/value-objects.md
git add .claude/skills/story/SKILL.md
git add .claude/skills/unit-testing/SKILL.md
git add CLAUDE.md
git add README.md
git add docs/features/2026-006-dashboard-redesign/dashboard-redesign.plan.md
git commit -m "Document the dashboard redesign"
```

## Verificación final

- [x] `dotnet test "Aurora Coinly.slnx"` sale con 0.
- [x] `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` no informa cambios.
- [x] Agente `code-reviewer` con la lista de ficheros de este plan, el spec y lo que queda fuera de alcance: comparar meses, moneda principal, conversión, otro horizonte que no sea 60 días, y los reintentos del outbox.
- [x] Arrancar la API contra la base desechable de la tarea 8, en un puerto propio. En una terminal de Git Bash, desde la raíz del repo, después de `dotnet build "Aurora Coinly.slnx"`:

```bash
export ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5099 OTEL_SDK_DISABLED=true
export ConnectionStrings__AuroraCoinlyConnection="Host=localhost;Port=55432;Database=coinlycheck;Username=postgres;Password=postgres"
export Jwt__Issuer=check Jwt__Audience=check Jwt__Key=disposable-key-for-local-check-only-0123456789
export Jwt__LifeTimeInMinutes=60 Jwt__RefreshTokenExpirationDays=1
export Encryption__MasterKey=$(node -e 'console.log(Buffer.alloc(32,1).toString("base64"))')
export Outbox__IntervalInSeconds=5 Outbox__BatchSize=100
cd src/Aurora.Coinly.Api && dotnet bin/Debug/net10.0/Aurora.Coinly.Api.dll
```

- [x] Guardar este script como `check.js` en una carpeta temporal, fuera del repo, y ejecutarlo con `node check.js` → `bien 40 mal 0`. Cada ejecución usa dos personas nuevas, con tokens firmados con esa clave desechable, porque la API no permite crear usuarios. Cada comprobación lleva el número de su criterio: `25.1` es COI-25, criterio 1.

```js
const c=require('crypto'),b=o=>Buffer.from(JSON.stringify(o)).toString('base64url');
function tok(id){const n=Math.floor(Date.now()/1000);const h=b({alg:'HS256',typ:'JWT'})+'.'+b({sub:id,sid:id,iss:'check',aud:'check',nbf:n-5,iat:n,exp:n+3600});return h+'.'+c.createHmac('sha256','disposable-key-for-local-check-only-0123456789').update(h).digest('base64url');}
const H='http://localhost:5099/aurora/coinly/',ME=tok(c.randomUUID()),OTHER=tok(c.randomUUID());
async function call(m,p,body,t=ME){const r=await fetch(H+p,{method:m,headers:{...(t?{Authorization:'Bearer '+t}:{}),'Content-Type':'application/json'},body:body?JSON.stringify(body):undefined});const x=await r.text();let j=x;try{j=JSON.parse(x)}catch{}return{s:r.status,j};}
let ok=0,bad=0;function eq(n,a,e){const A=JSON.stringify(a),E=JSON.stringify(e);if(A===E)ok++;else{bad++;console.log('MAL',n,'\n   ',A,'\n   ',E);}}
const add=(d,n)=>{const x=new Date(d+'T00:00:00Z');x.setUTCDate(x.getUTCDate()+n);return x.toISOString().slice(0,10)};
const T=new Date().toISOString().slice(0,10),M1=T.slice(0,8)+'01';
const mk=async(p,body,t)=>{const r=await call('POST',p,body,t);if(r.s!==201&&r.s!==200)throw new Error(p+' '+r.s+' '+JSON.stringify(r.j));return typeof r.j==='string'?r.j:(r.j.id??r.j);};
(async()=>{
 const W=(name,cur,amount,type='Daily',purpose=null)=>mk('wallets',{name,currencyCode:cur,amount,type,purpose,allowNegative:false,icon:'landmark',color:'#1E88E5',notes:null,openedOn:'2024-01-01'});
 const K=(name,wallet,cut=null,pay=null)=>mk('methods',{name,isDefault:false,type:wallet?'Immediate':'Credit',walletId:wallet,statementCutoffDay:cut,suggestedPaymentDay:pay,notes:null});
 const C=async(name,type='Expense')=>{const id=await mk('categories',{name,type,icon:'car',color:'#1E88E5',notes:null,subcategories:[{name:'De '+name,budgetType:type==='Expense'?'Variable':null}]});const d=(await call('GET','categories/'+id)).j;return{id,sub:d.subcategories[0].subcategoryId??d.subcategories[0].id};};
 const X=(cat,method,amount,date=T,cur='USD',desc='Compra')=>mk('transactions',{type:'Expense',subcategoryId:cat.sub,paymentMethodId:method,walletId:null,description:desc,transactionDate:date,currencyCode:cur,amount,notes:null});
 const P=(cat,type,desc,amount,date,method=null)=>mk('transactions/planned',{type,subcategoryId:cat.sub,paymentMethodId:method,walletId:null,description:desc,transactionDate:date,currencyCode:'USD',amount,notes:null});
 const D=async(q='',t=ME)=>{const r=await call('GET','dashboard'+q,null,t);if(r.s!==200)throw new Error('dashboard '+r.s+JSON.stringify(r.j));return r.j;};
 const cur=(d,x)=>d.currencies.find(y=>y.currency===x);
 eq('vacio',await D(),{today:T,currencies:[],upcoming:[],wallets:[]});
 const bank=await W('Banco','USD',800),cash=await W('Efectivo','USD',110),sav=await W('Emergencias','USD',1000,'Savings','EmergencyFund'),old=await W('Antiguo','USD',0);
 eq('archivar',(await call('PUT',`wallets/${old}/archive`)).s,202);
 const visa=await K('Visa',null,20,25),din=await K('Diners',null,20,25),ame=await K('American',null,20,25),deb=await K('Débito',cash);
 const food=await C('Alimentación'),tr=await C('Transporte'),sal=await C('Salario','Income');
 const v1=await X(food,visa,100),v2=await X(food,visa,200),dd=await X(food,din,120),am=await X(tr,ame,80);await X(tr,deb,60);
 let d=await D(),u=cur(d,'USD');
 eq('25.1',[u.balance,u.owed,u.remaining,u.saved,u.debts.map(x=>[x.name,x.amount])],[850,500,350,1000,[['Visa',300],['Diners',120],['American',80]]]);
 eq('26.1',[u.spent,u.categories.map(x=>[x.name,x.amount,x.icon,x.color])],[560,[['Alimentación',420,'car','#1E88E5'],['Transporte',140,'car','#1E88E5']]]);
 eq('25.5',d.wallets.map(x=>[x.name,x.balance,x.type,x.purpose,x.currencyCode,x.icon,x.color]),[['Banco',800,'Daily',null,'USD','landmark','#1E88E5'],['Efectivo',50,'Daily',null,'USD','landmark','#1E88E5'],['Emergencias',1000,'Savings','EmergencyFund','USD','landmark','#1E88E5']]);
 const due=d.upcoming[0].date;
 eq('27.1 pagos',d.upcoming.map(x=>[x.kind,x.date,x.isOverdue,x.paymentMethod.name,x.amounts,x.planned]),['American','Diners','Visa'].map((n,i)=>['CreditPayment',due,false,n,[{currency:'USD',amount:[80,120,300][i]}],null]));
 // archivar tarjeta con deuda
 const arch=await call('PUT',`methods/${ame}/archive`);d=await D();eq('25.2 archivada '+arch.s,cur(d,'USD').owed,500);
 // atrasado
 const oldx=await X(food,visa,90,add(T,-400));d=await D();eq('27.2',[d.upcoming[0].isOverdue,d.upcoming[0].amounts[0].amount,cur(d,'USD').owed,cur(d,'USD').spent],[true,90,590,560]);
 // pagar
 eq('pagar',(await call('PUT','transactions/pay',{transactionIds:[v1,oldx],walletId:bank,paymentDate:T})).s,202);
 d=await D();u=cur(d,'USD');eq('25.3',[u.balance,u.owed,u.remaining,u.spent],[660,400,260,560]);eq('27.5',d.upcoming.find(x=>x.paymentMethod.name==='Visa').amounts,[{currency:'USD',amount:200}]);
 eq('deshacer',(await call('PUT',`transactions/${v1}/undopayment`,{undoneOn:T})).s,202);d=await D();u=cur(d,'USD');eq('26.2',[u.balance,u.owed,u.remaining,u.spent],[760,500,260,560]);
 // anular
 eq('anular',(await call('PUT',`transactions/${dd}/void`,{voidedOn:T})).s,202);d=await D();u=cur(d,'USD');eq('25.3 anular',[u.owed,u.spent,u.remaining],[380,440,380]);
 // monedas
 await X(food,visa,40,T,'EUR');d=await D();let e=cur(d,'EUR');eq('25.4',[e.balance,e.owed,e.remaining,e.saved,e.spent],[0,40,-40,0,40]);eq('orden',d.currencies.map(x=>x.currency),['EUR','USD']);
 eq('27.4',d.upcoming.find(x=>x.paymentMethod.name==='Visa').amounts,[{currency:'EUR',amount:40},{currency:'USD',amount:300}]);
 // planificados
 const s=await P(sal,'Income','Sueldo',1000,add(T,60)),far=await P(sal,'Income','Lejos',1000,add(T,61)),cena=await P(food,'Expense','Cena',30,T,visa),same=await P(food,'Expense','Arriendo',10,due);
 d=await D();const pl=d.upcoming.filter(x=>x.kind==='Planned');eq('27.3',pl.map(x=>[x.planned.description,x.date,x.planned.type,x.planned.category.name,x.isOverdue,x.paymentMethod]).sort(),[['Cena',T,'Expense','Alimentación',false,null],['Arriendo',due,'Expense','Alimentación',false,null],['Sueldo',add(T,60),'Income','Salario',false,null]].sort());
 eq('no cambian',[cur(d,'USD').owed,cur(d,'USD').spent],[380,440]);
 const sd=d.upcoming.filter(x=>x.date===due).map(x=>x.kind);eq('empate',sd,['CreditPayment','CreditPayment','Planned']);
 eq('categoria plan',pl.find(x=>x.planned.description==='Sueldo').planned.category,{categoryId:sal.id,name:'Salario',icon:'car',color:'#1E88E5'});
 // hoy local
 const tomorrow=add(T,1),y=add(T,-1);
 d=await D('?today='+tomorrow);eq('mañana',[d.today,d.upcoming.find(x=>x.planned?.description==='Cena').isOverdue,d.upcoming.some(x=>x.planned?.description==='Lejos')],[tomorrow,true,true]);
 eq('ayer',(await D('?today='+y)).today,y);
 for(const q of [add(T,2),add(T,-2),'abc'])eq('400 '+q,(await call('GET','dashboard?today='+q)).s,400);
 // confirmar
 eq('confirmar',(await call('PUT',`transactions/${cena}/confirm`,{transactionDate:T,amount:50,paymentMethodId:null,walletId:null})).s,202);
 eq('descartar',(await call('DELETE',`transactions/${same}`)).s,202);
 d=await D();eq('27.5 confirmar',[d.upcoming.find(x=>x.paymentMethod?.name==='Visa').amounts[1].amount,d.upcoming.filter(x=>x.kind==='Planned').length,cur(d,'USD').spent],[350,1,490]);
 // mover subcategoria y archivar categoria
 const extra=await C('Ocio');const mv=await call('PUT',`categories/${tr.id}/subcategories/${tr.sub}/move`,{targetCategoryId:extra.id});d=await D();eq('26.3 mover '+mv.s,cur(d,'USD').categories.map(x=>[x.name,x.amount]),[['Alimentación',350],['Ocio',140]]);
 const ac=await call('PUT',`categories/${extra.id}/archive`);d=await D();eq('26.3 archivar '+ac.s,cur(d,'USD').categories.length,2);
 // coincide con plan y presupuestos
 const p=(await call('GET','plan?month='+M1)).j,bu=(await call('GET','budgets?month='+M1)).j;
 for(const k of ['USD','EUR']){const q=p.currencies.find(x=>x.currency===k);eq('plan '+k,q.fixedExpenses.actual+q.variableExpenses.actual+q.unbudgetedSpending+q.occasionalSpending,cur(d,k).spent);eq('presup '+k,bu.unbudgeted.filter(x=>x.currency===k).reduce((a,x)=>a+x.amount,0),cur(d,k).spent);}
 eq('ajeno',await D('',OTHER),{today:T,currencies:[],upcoming:[],wallets:[]});
 eq('401',(await call('GET','dashboard',null,null)).s,401);
 // regla compartida
 eq('tx 400',(await call('GET',`transactions/${s}?today=${add(T,2)}`)).s,400);eq('tx 200',(await call('GET',`transactions/${s}?today=${tomorrow}`)).s,200);
 console.log('bien',ok,'mal',bad);
})().catch(e=>{console.log('ERROR',e.message,'bien',ok,'mal',bad);process.exit(1)});
```

  Lo que no puede comprobar por HTTP lo cubren los tests: el mes de la persona cuando en UTC ya es otro (COI-26.5), porque depende del día en que se ejecute, y las catorce categorías (COI-26.3). Si se ejecuta cerca de fin de mes o de la medianoche UTC y algo falla, repítelo antes de investigar.
- [x] Comprobar los datos. La primera consulta devuelve 0, y la segunda no tiene filas:

```sql
-- Transactions raise no events
SELECT count(*) FROM coinly.outbox_messages WHERE type LIKE 'Transaction%';

-- The history still adds up to the balance
SELECT w.name FROM coinly.wallets w
WHERE w.balance <> (SELECT sum(h.amount) FROM coinly.wallet_history h WHERE h.wallet_id = w.id);
```

- [x] Abrir `http://localhost:5099/swagger` → `GET /aurora/coinly/dashboard` tiene `today` opcional y las respuestas 200, 400 y 500.
- [x] Detener la API que arrancaste y borrar la base desechable: `docker stop coinly-plan-check`.
- [x] Avisar al usuario, antes de fusionar, de tres cosas:
  - **Producción:** la migración se aplica a mano y **después** de desplegar, porque la versión anterior todavía usa `monthly_summaries`. Staging la aplica al arrancar.
  - **Outbox:** conviene que esté vacío al desplegar. Un `TransactionPaidEvent` pendiente falla una vez, queda con su error registrado y no afecta a ninguna cifra (probado).
  - **Web:** según la sesión `cl-web`, la nueva ya está en `staging` y no usa `/dashboard`. La anterior sí lo usa y sigue en producción, así que allí la API y la web nueva tienen que salir juntas.
- [ ] Cuando esté en `staging`, avisar a la sesión de la web (`cl-web`) para que cambie sus cuatro llamadas por `GET /dashboard`.
