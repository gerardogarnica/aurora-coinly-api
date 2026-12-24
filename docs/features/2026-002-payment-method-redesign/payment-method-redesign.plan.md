# Métodos de pago de contado y de crédito — Plan de implementación

**Fecha:** 2026-12-23
**Estado:** Implementado
**Tickets:** COI-5, COI-6, COI-7, COI-8
**Rama:** `feature/payment-method-redesign` · **PR:** #14
**Spec:** `docs/features/2026-002-payment-method-redesign/payment-method-redesign.design.md`

**Objetivo:** que el método de pago diga cuándo sale el dinero, y que un gasto nazca pagado o pendiente según ese método.

**Arquitectura:** `PaymentMethod` gana un tipo (`Immediate`, con wallet; `Credit`, con el value object `BillingCycle`) y se archiva en lugar de eliminarse. `BillingCycle` calcula la fecha máxima de pago. `CreateExpenseTransactionHandler` paga los gastos de contado en el mismo guardado. La migración solo cambia el esquema.

## Restricciones globales

- Reglas de `CLAUDE.md` y de `.claude/rules/` (en especial `domain-model.md`, `ef-core-queries.md`, `unit-tests.md` y `startup-and-migrations.md`): warnings como errores, handlers y validators `internal sealed`, filtro por `UserId`, `IDateTimeService` en lugar de `DateTime.UtcNow`, `Result` en lugar de excepciones.
- Cada tarea se implementa siguiendo la skill indicada en su línea **Skill:**. Invócala (Skill tool) antes de escribir el código de la tarea, aunque empieces sin contexto. La skill `unit-testing` dice que no hay proyecto de tests de Application: está desactualizada; los tests de handlers siguen `.claude/rules/unit-tests.md`.
- Se ejecuta con la skill `execute-plan`. Aprobar el plan (`**Estado:** Aprobado`) autoriza un commit por tarea; nunca push ni PR sin que el usuario lo pida.
- Los commits añaden los ficheros uno por uno (`git add <fichero>`, `git rm <fichero>` para los borrados), nunca `git add -A` ni `git add .`. Los mensajes terminan con las líneas de atribución que indique la sesión.
- **No entran en ningún commit** `docs/reviews/short-term-remediation.md`, `docs/Egresos_clasificados.xlsx` (nunca se versiona), `src/Aurora.Coinly.Api/appsettings.Development.json` ni `.claude/settings.local.json`.
- **Cómo leer el código:** los ficheros nuevos o muy cambiados están completos. Los demás van en bloques `diff` con su contexto: se quitan las líneas con `-` y se añaden las líneas con `+`. Cada `diff` parte del fichero tal como lo dejó la tarea anterior.
- **El código ya se probó** el 2026-12-23 en una copia del repo, desde `staging` en `1e98b2a`. Los números de tests son los de esa copia: si `staging` ha avanzado, pueden ser mayores.
- **La solución completa no compila entre la tarea 2 y la tarea 10.** El cambio de modelo cruza todas las capas. Mientras tanto, cada tarea verifica con el proyecto de su capa: `test/Aurora.Coinly.Domain.UnitTests` (tareas 1 a 3), `test/Aurora.Coinly.Application.UnitTests` (tareas 4 a 8) y `src/Aurora.Coinly.Infrastructure` (tarea 9). Los tests de arquitectura vuelven a funcionar en la tarea 10. No hagas push de la rama antes.
- Los tests nuevos se ven fallar **por compilación**, porque el tipo o el miembro aún no existe. Cada tarea dice qué error esperar; si aparece otro distinto, para.
- Si `dotnet build` falla con `MSB3021`/`MSB3027`, la API está corriendo: pide que la detengan.

## Mapa de ficheros

| Fichero | Acción | Responsabilidad | Tareas |
|---|---|---|---|
| `src/Aurora.Coinly.Domain/Methods/BillingCycle.cs` | Crear | Días de corte y de pago, y cálculo de la fecha máxima | 1 |
| `src/Aurora.Coinly.Domain/Methods/BillingCycleErrors.cs` | Crear | Errores `BillingCycle.*` | 1 |
| `src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs` | Modificar | Agregado: datos por tipo, archivar y reactivar | 2 |
| `src/Aurora.Coinly.Domain/Methods/PaymentMethodErrors.cs` | Modificar | Catálogo de errores nuevo | 2 |
| `src/Aurora.Coinly.Domain/Methods/PaymentMethodType.cs` | Crear | `Immediate` y `Credit` | 2 |
| `src/Aurora.Coinly.Domain/Transactions/Transaction.cs` | Modificar | Rechaza métodos archivados, otra moneda y deshacer un pago de contado | 2, 3 |
| `src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs` | Modificar | `ImmediatePaymentNotReversible` | 3 |
| `src/Aurora.Coinly.Domain/Wallets/Wallet.cs` | Modificar | Solo bloquean su eliminación los métodos no archivados | 2 |
| `src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs` | Modificar | Mensaje de monedas válido también al pagar | 3 |
| `src/Aurora.Coinly.Application/Methods/Archive/ArchivePaymentMethodCommand.cs` | Crear | Archivar | 4 |
| `src/Aurora.Coinly.Application/Methods/Archive/ArchivePaymentMethodHandler.cs` | Crear | Archivar | 4 |
| `src/Aurora.Coinly.Application/Methods/Create/CreatePaymentMethodCommand.cs` | Modificar | Crear por tipo y elegir el predeterminado | 4 |
| `src/Aurora.Coinly.Application/Methods/Create/CreatePaymentMethodHandler.cs` | Modificar | Crear por tipo y elegir el predeterminado | 4 |
| `src/Aurora.Coinly.Application/Methods/Create/CreatePaymentMethodValidator.cs` | Modificar | Crear por tipo y elegir el predeterminado | 4 |
| `src/Aurora.Coinly.Application/Methods/Delete/DeletePaymentMethodCommand.cs` | Borrar | Eliminar se reemplaza por archivar | 4 |
| `src/Aurora.Coinly.Application/Methods/Delete/DeletePaymentMethodHandler.cs` | Borrar | Eliminar se reemplaza por archivar | 4 |
| `src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdHandler.cs` | Modificar | Detalle con su respuesta | 7 |
| `src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdQuery.cs` | Modificar | Detalle con su respuesta | 7 |
| `src/Aurora.Coinly.Application/Methods/GetById/PaymentMethodResponse.cs` | Crear | Detalle con su respuesta | 7 |
| `src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs` | Modificar | Lista con su respuesta y el filtro de archivados | 4, 7 |
| `src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListQuery.cs` | Modificar | Lista con su respuesta y el filtro de archivados | 7 |
| `src/Aurora.Coinly.Application/Methods/GetList/PaymentMethodSummaryResponse.cs` | Crear | Lista con su respuesta y el filtro de archivados | 7 |
| `src/Aurora.Coinly.Application/Methods/PaymentMethodModel.cs` | Borrar | Se divide en una respuesta por consulta | 4, 7 |
| `src/Aurora.Coinly.Application/Methods/Reactivate/ReactivatePaymentMethodCommand.cs` | Crear | Reactivar, con otro wallet si se indica | 5 |
| `src/Aurora.Coinly.Application/Methods/Reactivate/ReactivatePaymentMethodHandler.cs` | Crear | Reactivar, con otro wallet si se indica | 5 |
| `src/Aurora.Coinly.Application/Methods/Reactivate/ReactivatePaymentMethodValidator.cs` | Crear | Reactivar, con otro wallet si se indica | 5 |
| `src/Aurora.Coinly.Application/Methods/SetDefault/SetDefaultPaymentMethodHandler.cs` | Modificar | Ignora los archivados | 4 |
| `src/Aurora.Coinly.Application/Methods/Update/UpdatePaymentMethodCommand.cs` | Modificar | Editar sin cambiar el tipo | 4 |
| `src/Aurora.Coinly.Application/Methods/Update/UpdatePaymentMethodHandler.cs` | Modificar | Editar sin cambiar el tipo | 4 |
| `src/Aurora.Coinly.Application/Methods/Update/UpdatePaymentMethodValidator.cs` | Modificar | Editar sin cambiar el tipo | 4 |
| `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionCommand.cs` | Modificar | Gasto pagado o pendiente según el método | 6 |
| `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionHandler.cs` | Modificar | Gasto pagado o pendiente según el método | 4, 6 |
| `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionValidator.cs` | Modificar | Gasto pagado o pendiente según el método | 6 |
| `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs` | Modificar | Tipo del método en las transacciones | 7 |
| `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs` | Modificar | Tipo del método en las transacciones | 7 |
| `src/Aurora.Coinly.Application/Transactions/TransactionModel.cs` | Modificar | Tipo del método en las transacciones | 7 |
| `src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentHandler.cs` | Modificar | Sin límite de días | 4 |
| `src/Aurora.Coinly.Application/Wallets/Delete/DeleteWalletHandler.cs` | Modificar | Carga los métodos del wallet | 8 |
| `src/Aurora.Coinly.Application/Wallets/WalletModel.cs` | Modificar | `CanDelete` mira los métodos no archivados | 4 |
| `src/Aurora.Coinly.Infrastructure/Configurations/PaymentMethodConfiguration.cs` | Modificar | Tipo, `BillingCycle`, wallet opcional e índice por usuario | 9 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignPaymentMethods.cs` | Crear | Migración de esquema | 11 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignPaymentMethods.Designer.cs` | Crear | Migración de esquema | 11 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs` | Modificar | Migración de esquema | 11 |
| `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` | Modificar | Peticiones de ejemplo | 10 |
| `src/Aurora.Coinly.Api/Endpoints/Methods/ArchivePaymentMethod.cs` | Crear | `PUT methods/{id}/archive` | 10 |
| `src/Aurora.Coinly.Api/Endpoints/Methods/CreatePaymentMethod.cs` | Modificar | `POST methods` | 10 |
| `src/Aurora.Coinly.Api/Endpoints/Methods/DeletePaymentMethod.cs` | Borrar | La ruta desaparece | 10 |
| `src/Aurora.Coinly.Api/Endpoints/Methods/GetPaymentMethodById.cs` | Modificar | `GET methods/{id}` | 10 |
| `src/Aurora.Coinly.Api/Endpoints/Methods/GetPaymentMethods.cs` | Modificar | `GET methods?archived=` | 10 |
| `src/Aurora.Coinly.Api/Endpoints/Methods/ReactivatePaymentMethod.cs` | Crear | `PUT methods/{id}/reactivate` | 10 |
| `src/Aurora.Coinly.Api/Endpoints/Methods/SetDefaultPaymentMethod.cs` | Modificar | Declara el 404 | 10 |
| `src/Aurora.Coinly.Api/Endpoints/Methods/UpdatePaymentMethod.cs` | Modificar | `PUT methods/{id}` | 10 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/CreateExpenseTransaction.cs` | Modificar | Gasto pagado o pendiente según el método | 10 |
| `test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs` | Modificar | Usings de `Methods` y `Wallets` | 4 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/Archive/ArchivePaymentMethodHandlerTests.cs` | Crear | Tests | 4 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/Create/CreatePaymentMethodHandlerTests.cs` | Crear | Tests | 4 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/Create/CreatePaymentMethodValidatorTests.cs` | Crear | Tests | 4 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/GetById/GetPaymentMethodByIdHandlerTests.cs` | Crear | Tests | 7 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/GetList/GetPaymentMethodListHandlerTests.cs` | Crear | Tests | 7 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/PaymentMethodCommandData.cs` | Crear | Datos fijos para tests de handlers | 4 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/Reactivate/ReactivatePaymentMethodHandlerTests.cs` | Crear | Tests | 5 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/Update/UpdatePaymentMethodHandlerTests.cs` | Crear | Tests | 4 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs` | Modificar | Tests | 6 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/Process/ProcessTransactionPaymentHandlerTests.cs` | Crear | Tests | 8 |
| `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs` | Modificar | Firma nueva de `UndoPayment` | 2 |
| `test/Aurora.Coinly.Domain.UnitTests/Methods/BillingCycleTests.cs` | Crear | Tests | 1 |
| `test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodData.cs` | Modificar | Builders | 2 |
| `test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodTests.cs` | Modificar | Tests | 2 |
| `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` | Modificar | Tests | 2, 3 |
| `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletData.cs` | Modificar | Builders | 3 |
| `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs` | Modificar | Tests | 2, 3 |
| `.claude/rules/domain-model.md` | Modificar | Documentación | 12 |
| `.claude/rules/startup-and-migrations.md` | Modificar | Documentación | 12 |
| `.claude/skills/domain-entity/references/aggregate-root.md` | Modificar | Documentación | 12 |
| `CLAUDE.md` | Modificar | Documentación | 12 |
| `README.md` | Modificar | Documentación | 12 |

## Tareas

### Tarea 1: value object `BillingCycle`

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Domain/Methods/BillingCycle.cs`
- Crear: `src/Aurora.Coinly.Domain/Methods/BillingCycleErrors.cs`
- Test (crear): `test/Aurora.Coinly.Domain.UnitTests/Methods/BillingCycleTests.cs`

Los días de corte y de pago van siempre juntos. El corte y el pago se ajustan al último día del mes si ese mes no los tiene.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Methods/BillingCycleTests.cs` (nuevo):

```csharp
using System.Globalization;

namespace Aurora.Coinly.Domain.UnitTests.Methods;

public class BillingCycleTests
{
    [Theory]
    [InlineData(1, 31)]
    [InlineData(31, 1)]
    [InlineData(20, 5)]
    public void Create_Should_SetProperties(int statementCutoffDay, int suggestedPaymentDay)
    {
        // Arrange

        // Act
        Result<BillingCycle> result = BillingCycle.Create(statementCutoffDay, suggestedPaymentDay);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.StatementCutoffDay.Should().Be(statementCutoffDay);
        result.Value.SuggestedPaymentDay.Should().Be(suggestedPaymentDay);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void Create_Should_Fail_WhenStatementCutoffDayIsOutOfRange(int statementCutoffDay)
    {
        // Arrange

        // Act
        Result<BillingCycle> result = BillingCycle.Create(statementCutoffDay, 5);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BillingCycleErrors.InvalidStatementCutoffDay);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void Create_Should_Fail_WhenSuggestedPaymentDayIsOutOfRange(int suggestedPaymentDay)
    {
        // Arrange

        // Act
        Result<BillingCycle> result = BillingCycle.Create(20, suggestedPaymentDay);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BillingCycleErrors.InvalidSuggestedPaymentDay);
    }

    [Theory]
    [InlineData(20, 5, "2026-03-10", "2026-04-05")]
    [InlineData(20, 5, "2026-03-20", "2026-05-05")]
    [InlineData(20, 5, "2026-03-31", "2026-05-05")]
    [InlineData(20, 5, "2026-12-25", "2027-02-05")]
    [InlineData(15, 31, "2026-04-10", "2026-04-30")]
    [InlineData(15, 31, "2027-01-20", "2027-02-28")]
    [InlineData(15, 31, "2028-01-20", "2028-02-29")]
    [InlineData(31, 10, "2026-04-29", "2026-05-10")]
    [InlineData(31, 10, "2026-04-30", "2026-06-10")]
    public void GetMaxPaymentDate_Should_ReturnPaymentDayOfItsStatement(
        int statementCutoffDay,
        int suggestedPaymentDay,
        string transactionDate,
        string expectedDate)
    {
        // Arrange
        BillingCycle billingCycle = BillingCycle.Create(statementCutoffDay, suggestedPaymentDay).Value;

        // Act
        DateOnly maxPaymentDate = billingCycle.GetMaxPaymentDate(
            DateOnly.Parse(transactionDate, CultureInfo.InvariantCulture));

        // Assert
        maxPaymentDate.Should().Be(DateOnly.Parse(expectedDate, CultureInfo.InvariantCulture));
    }
}
```

- [x] Verlos fallar

```bash
dotnet test test/Aurora.Coinly.Domain.UnitTests --filter-class "Aurora.Coinly.Domain.UnitTests.Methods.BillingCycleTests"
```

No compila: `CS0103`/`CS0246` sobre `BillingCycle` y `BillingCycleErrors`.

- [x] Implementar

`src/Aurora.Coinly.Domain/Methods/BillingCycle.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Methods;

public sealed record BillingCycle : IValueObject
{
    public const int MinDay = 1;
    public const int MaxDay = 31;

    public int StatementCutoffDay { get; }
    public int SuggestedPaymentDay { get; }

    private BillingCycle(int statementCutoffDay, int suggestedPaymentDay)
    {
        StatementCutoffDay = statementCutoffDay;
        SuggestedPaymentDay = suggestedPaymentDay;
    }

    public static Result<BillingCycle> Create(int statementCutoffDay, int suggestedPaymentDay)
    {
        if (statementCutoffDay is < MinDay or > MaxDay)
        {
            return Result.Fail<BillingCycle>(BillingCycleErrors.InvalidStatementCutoffDay);
        }

        if (suggestedPaymentDay is < MinDay or > MaxDay)
        {
            return Result.Fail<BillingCycle>(BillingCycleErrors.InvalidSuggestedPaymentDay);
        }

        return new BillingCycle(statementCutoffDay, suggestedPaymentDay);
    }

    public DateOnly GetMaxPaymentDate(DateOnly transactionDate)
    {
        int monthsToPayment = 0;

        // From the cutoff day on, the transaction belongs to the next statement
        if (transactionDate.Day >= ClampToMonth(StatementCutoffDay, transactionDate))
        {
            monthsToPayment++;
        }

        // The statement is paid the month after it closes
        if (StatementCutoffDay > SuggestedPaymentDay)
        {
            monthsToPayment++;
        }

        DateOnly paymentMonth = new DateOnly(transactionDate.Year, transactionDate.Month, 1).AddMonths(monthsToPayment);

        return new DateOnly(
            paymentMonth.Year,
            paymentMonth.Month,
            ClampToMonth(SuggestedPaymentDay, paymentMonth));
    }

    // A day that the month doesn't have becomes its last day
    private static int ClampToMonth(int day, DateOnly month) =>
        Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month));
}
```

`src/Aurora.Coinly.Domain/Methods/BillingCycleErrors.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Methods;

public static class BillingCycleErrors
{
    public static readonly BaseError InvalidStatementCutoffDay = BaseError.Validation(
        "BillingCycle.InvalidStatementCutoffDay",
        $"The statement cutoff day must be between {BillingCycle.MinDay} and {BillingCycle.MaxDay}");

    public static readonly BaseError InvalidSuggestedPaymentDay = BaseError.Validation(
        "BillingCycle.InvalidSuggestedPaymentDay",
        $"The suggested payment day must be between {BillingCycle.MinDay} and {BillingCycle.MaxDay}");
}
```

- [x] Verlo pasar

```bash
dotnet test test/Aurora.Coinly.Domain.UnitTests --filter-class "Aurora.Coinly.Domain.UnitTests.Methods.BillingCycleTests"
```

Esperado: 16 tests en verde.

- [x] Commit: `Add BillingCycle value object` con los ficheros de esta tarea y este plan (autorizado por la aprobación del plan)

### Tarea 2: método de pago con tipo, archivado y reactivación

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Domain/Methods/PaymentMethodType.cs`
- Modificar: `src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs`
- Modificar: `src/Aurora.Coinly.Domain/Methods/PaymentMethodErrors.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/Wallet.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodData.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs`

`PaymentMethod` pasa a la forma de la skill (segundo constructor privado, `Result` en `Create`). `Transaction` y `Wallet` solo cambian lo necesario para compilar: `UndoPayment` pierde `today` y `Wallet.Delete` mira `IsArchived`. Desde aquí hasta la tarea 10 la solución completa no compila.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs` (cambios):

```diff
@@ -180,7 +180,7 @@ public class BudgetTests : BaseTest
         budget.AssignTransaction(transaction);
         var period = budget.Periods.FirstOrDefault(x => x.Period.Contains(transaction.PaymentDate!.Value))!;
 
-        transaction.UndoPayment(DateTime.UtcNow, DateOnly.FromDateTime(DateTime.UtcNow));
+        transaction.UndoPayment(DateTime.UtcNow);
         var operationsCount = period.Transactions.Count;
 
         // Act
```

`test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodData.cs` (contenido completo, reemplaza al actual):

```csharp
using Aurora.Coinly.Domain.UnitTests.Users;
using Aurora.Coinly.Domain.UnitTests.Wallets;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Methods;

internal static class PaymentMethodData
{
    public const string Name = "Test payment method";
    public const bool IsDefault = false;
    public const string? Notes = "Notes of the payment method";
    public static readonly BillingCycle BillingCycle = BillingCycle.Create(20, 5).Value;
    public static readonly DateTime CreatedOnUtc = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    public static PaymentMethod GetPaymentMethod() =>
        CreatePaymentMethod(PaymentMethodType.Credit, null, BillingCycle).Value;

    public static PaymentMethod GetImmediatePaymentMethod() =>
        GetImmediatePaymentMethod(WalletData.GetWallet());

    public static PaymentMethod GetImmediatePaymentMethod(Wallet wallet) =>
        CreatePaymentMethod(PaymentMethodType.Immediate, wallet, null).Value;

    public static Result<PaymentMethod> CreatePaymentMethod(
        PaymentMethodType type,
        Wallet? wallet,
        BillingCycle? billingCycle,
        string name = Name) => PaymentMethod.Create(
            UserData.GetUser().Id,
            name,
            IsDefault,
            type,
            wallet,
            billingCycle,
            Notes,
            CreatedOnUtc);
}
```

`test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodTests.cs` (contenido completo, reemplaza al actual):

```csharp
using Aurora.Coinly.Domain.UnitTests.Wallets;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Methods;

public class PaymentMethodTests : BaseTest
{
    [Fact]
    public void Create_Should_SetProperties_WhenTypeIsImmediate()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(PaymentMethodType.Immediate, wallet, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Name.Should().Be(PaymentMethodData.Name);
        result.Value.IsDefault.Should().Be(PaymentMethodData.IsDefault);
        result.Value.Type.Should().Be(PaymentMethodType.Immediate);
        result.Value.WalletId.Should().Be(wallet.Id);
        result.Value.Wallet.Should().Be(wallet);
        result.Value.BillingCycle.Should().BeNull();
        result.Value.Notes.Should().Be(PaymentMethodData.Notes);
        result.Value.IsArchived.Should().BeFalse();
        result.Value.CreatedOnUtc.Should().Be(PaymentMethodData.CreatedOnUtc);
    }

    [Fact]
    public void Create_Should_SetProperties_WhenTypeIsCredit()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Credit,
            null,
            PaymentMethodData.BillingCycle);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Type.Should().Be(PaymentMethodType.Credit);
        result.Value.WalletId.Should().BeNull();
        result.Value.Wallet.Should().BeNull();
        result.Value.BillingCycle.Should().Be(PaymentMethodData.BillingCycle);
    }

    [Fact]
    public void Create_Should_TrimName()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Credit,
            null,
            PaymentMethodData.BillingCycle,
            "  Visa  ");

        // Assert
        result.Value.Name.Should().Be("Visa");
    }

    [Fact]
    public void Create_Should_Fail_WhenNameIsEmpty()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Credit,
            null,
            PaymentMethodData.BillingCycle,
            "   ");

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NameRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenNameIsTooLong()
    {
        // Arrange
        string name = new('a', PaymentMethod.MaxNameLength + 1);

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Credit,
            null,
            PaymentMethodData.BillingCycle,
            name);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NameTooLong);
    }

    [Fact]
    public void Create_Should_Fail_WhenImmediateHasNoWallet()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(PaymentMethodType.Immediate, null, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.WalletRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenImmediateHasDeletedWallet()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        wallet.Delete(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(PaymentMethodType.Immediate, wallet, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsDeleted);
    }

    [Fact]
    public void Create_Should_Fail_WhenImmediateHasBillingCycle()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Immediate,
            WalletData.GetWallet(),
            PaymentMethodData.BillingCycle);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.BillingCycleNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenCreditHasWallet()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Credit,
            WalletData.GetWallet(),
            PaymentMethodData.BillingCycle);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.WalletNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenCreditHasNoBillingCycle()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(PaymentMethodType.Credit, null, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.BillingCycleRequired);
    }

    [Fact]
    public void Update_Should_ReplaceWallet_WhenTypeIsImmediate()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod();
        var updatedWallet = WalletData.GetWallet();

        // Act
        var result = paymentMethod.Update(
            "Updated Name",
            updatedWallet,
            null,
            "Updated Notes",
            PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.Name.Should().Be("Updated Name");
        paymentMethod.Type.Should().Be(PaymentMethodType.Immediate);
        paymentMethod.WalletId.Should().Be(updatedWallet.Id);
        paymentMethod.Wallet.Should().Be(updatedWallet);
        paymentMethod.Notes.Should().Be("Updated Notes");
        paymentMethod.UpdatedOnUtc.Should().Be(PaymentMethodData.UpdatedOnUtc);
    }

    [Fact]
    public void Update_Should_ReplaceBillingCycle_WhenTypeIsCredit()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        BillingCycle updatedBillingCycle = BillingCycle.Create(10, 25).Value;

        // Act
        var result = paymentMethod.Update(
            "Updated Name",
            null,
            updatedBillingCycle,
            null,
            PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.Type.Should().Be(PaymentMethodType.Credit);
        paymentMethod.BillingCycle.Should().Be(updatedBillingCycle);
        paymentMethod.WalletId.Should().BeNull();
    }

    [Fact]
    public void Update_Should_Fail_WhenImmediateHasNoWallet()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod();

        // Act
        var result = paymentMethod.Update("Updated Name", null, null, null, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.WalletRequired);
        paymentMethod.Name.Should().Be(PaymentMethodData.Name);
    }

    [Fact]
    public void Update_Should_Fail_WhenCreditHasWallet()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();

        // Act
        var result = paymentMethod.Update(
            "Updated Name",
            WalletData.GetWallet(),
            PaymentMethodData.BillingCycle,
            null,
            PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.WalletNotAllowed);
    }

    [Fact]
    public void Update_Should_Fail_WhenIsArchived()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Act
        var result = paymentMethod.Update(
            "Updated Name",
            null,
            PaymentMethodData.BillingCycle,
            null,
            PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void Archive_Should_ArchiveAndRemoveDefaultMark()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.SetAsDefault(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsArchived.Should().BeTrue();
        paymentMethod.IsDefault.Should().BeFalse();
        paymentMethod.ArchivedOnUtc.Should().Be(PaymentMethodData.UpdatedOnUtc);
    }

    [Fact]
    public void Archive_Should_Fail_WhenIsArchived()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Act
        var result = paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void Reactivate_Should_KeepWalletAndNotRestoreDefaultMark()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
        paymentMethod.SetAsDefault(PaymentMethodData.CreatedOnUtc);
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.Reactivate(null, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsArchived.Should().BeFalse();
        paymentMethod.ArchivedOnUtc.Should().BeNull();
        paymentMethod.IsDefault.Should().BeFalse();
        paymentMethod.WalletId.Should().Be(wallet.Id);
        paymentMethod.UpdatedOnUtc.Should().Be(PaymentMethodData.UpdatedOnUtc);
    }

    [Fact]
    public void Reactivate_Should_Succeed_WhenTypeIsCredit()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.Reactivate(null, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsArchived.Should().BeFalse();
        paymentMethod.BillingCycle.Should().Be(PaymentMethodData.BillingCycle);
    }

    [Fact]
    public void Reactivate_Should_Fail_WhenWalletIsDeleted()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);
        wallet.Delete(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.Reactivate(null, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsDeleted);
        paymentMethod.IsArchived.Should().BeTrue();
    }

    [Fact]
    public void Reactivate_Should_ReplaceWallet_WhenWalletIsGiven()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);
        wallet.Delete(PaymentMethodData.CreatedOnUtc);
        var newWallet = WalletData.GetWallet();

        // Act
        var result = paymentMethod.Reactivate(newWallet, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsArchived.Should().BeFalse();
        paymentMethod.WalletId.Should().Be(newWallet.Id);
    }

    [Fact]
    public void Reactivate_Should_Fail_WhenCreditGetsWallet()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.Reactivate(WalletData.GetWallet(), PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.WalletNotAllowed);
    }

    [Fact]
    public void Reactivate_Should_Fail_WhenIsNotArchived()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();

        // Act
        var result = paymentMethod.Reactivate(null, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.IsNotArchived);
    }

    [Fact]
    public void SetAsDefault_Should_SetProperties()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();

        // Act
        var result = paymentMethod.SetAsDefault(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsDefault.Should().BeTrue();
        paymentMethod.UpdatedOnUtc.Should().Be(PaymentMethodData.UpdatedOnUtc);
    }

    [Fact]
    public void SetAsDefault_Should_Fail_WhenIsArchived()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.SetAsDefault(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void SetAsNotDefault_Should_SetProperties()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.SetAsDefault(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.SetAsNotDefault(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsDefault.Should().BeFalse();
        paymentMethod.UpdatedOnUtc.Should().Be(PaymentMethodData.UpdatedOnUtc);
    }

    [Fact]
    public void SetAsNotDefault_Should_Fail_WhenIsArchived()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.SetAsNotDefault(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void GetMaxPaymentDate_Should_UseBillingCycle_WhenTypeIsCredit()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();

        // Act
        DateOnly maxPaymentDate = paymentMethod.GetMaxPaymentDate(new DateOnly(2026, 3, 10));

        // Assert
        maxPaymentDate.Should().Be(new DateOnly(2026, 4, 5));
    }

    [Fact]
    public void GetMaxPaymentDate_Should_ReturnTransactionDate_WhenTypeIsImmediate()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod();
        var transactionDate = new DateOnly(2026, 3, 10);

        // Act
        DateOnly maxPaymentDate = paymentMethod.GetMaxPaymentDate(transactionDate);

        // Assert
        maxPaymentDate.Should().Be(transactionDate);
    }
}
```

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` (cambios):

```diff
@@ -161,71 +161,71 @@ public class TransactionTests : BaseTest
     [Fact]
     public void UndoPayment_Should_SetProperties()
     {
         // Arrange
         var category = CategoryData.GetCategory();
         var paymentMethod = PaymentMethodData.GetPaymentMethod();
         var transaction = TransactionData.GetTransaction(category, paymentMethod);
 
         transaction.Pay(
             WalletData.GetWallet(),
             DateOnly.FromDateTime(DateTime.UtcNow),
             DateTime.UtcNow);
 
         // Act
-        var result = transaction.UndoPayment(DateTime.UtcNow, DateOnly.FromDateTime(DateTime.UtcNow));
+        var result = transaction.UndoPayment(DateTime.UtcNow);
         transaction = result.Value;
 
         // Assert
         transaction.Status.Should().Be(TransactionStatus.Pending);
         transaction.PaymentDate.Should().BeNull();
         transaction.WalletId.Should().BeNull();
         transaction.PaidOnUtc.Should().BeNull();
     }
 
     [Fact]
     public void UndoPayment_Should_RaiseTransactionPaymentUndoneEvent()
     {
         // Arrange
         var category = CategoryData.GetCategory();
         var paymentMethod = PaymentMethodData.GetPaymentMethod();
         var transaction = TransactionData.GetTransaction(category, paymentMethod);
 
         transaction.Pay(
             WalletData.GetWallet(),
             DateOnly.FromDateTime(DateTime.UtcNow),
             DateTime.UtcNow);
 
         // Act
-        var result = transaction.UndoPayment(DateTime.UtcNow, DateOnly.FromDateTime(DateTime.UtcNow));
+        var result = transaction.UndoPayment(DateTime.UtcNow);
         transaction = result.Value;
 
         // Assert
         var domainEvent = AssertDomainEventWasPublished<TransactionUnpaidEvent>(transaction);
         domainEvent.Should().NotBeNull();
         domainEvent.TransactionId.Should().Be(transaction.Id);
     }
 
     [Fact]
     public void UndoPayment_Should_Fail_WhenTransactionIsNotPaid()
     {
         // Arrange
         var category = CategoryData.GetCategory();
         var paymentMethod = PaymentMethodData.GetPaymentMethod();
         var transaction = TransactionData.GetTransaction(category, paymentMethod);
 
         // Act
-        var result = transaction.UndoPayment(DateTime.UtcNow, DateOnly.FromDateTime(DateTime.UtcNow));
+        var result = transaction.UndoPayment(DateTime.UtcNow);
 
         // Assert
         result.IsSuccessful.Should().BeFalse();
         result.Error.Should().Be(TransactionErrors.NotPaid);
     }
 
     [Fact]
     public void Remove_Should_SetProperties_WhenTransactionDateIsOld()
     {
         // Arrange
         var category = CategoryData.GetCategory();
         var transaction = TransactionData.CreateTransaction(
             category.Subcategories.First(),
             PaymentMethodData.GetPaymentMethod(),
```

`test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs` (cambios):

```diff
@@ -563,7 +563,7 @@ public class WalletTests : BaseTest
         var paymentDate = DateOnly.FromDateTime(DateTime.UtcNow);
         transaction.Pay(wallet, paymentDate, DateTime.UtcNow);
         
-        transaction.UndoPayment(DateTime.UtcNow, DateOnly.FromDateTime(DateTime.UtcNow));
+        transaction.UndoPayment(DateTime.UtcNow);
 
         // Act
         var result = wallet.RemoveTransaction(transaction);
@@ -585,7 +585,7 @@ public class WalletTests : BaseTest
         wallet.Withdraw(transaction, DateTime.UtcNow);
         wallet.ClearDomainEvents();
 
-        transaction.UndoPayment(DateTime.UtcNow, DateOnly.FromDateTime(DateTime.UtcNow));
+        transaction.UndoPayment(DateTime.UtcNow);
 
         // Act
         var result = wallet.RemoveTransaction(transaction);
@@ -609,7 +609,7 @@ public class WalletTests : BaseTest
         transaction.Pay(wallet, paymentDate, DateTime.UtcNow);
         wallet.Withdraw(transaction, DateTime.UtcNow);
 
-        transaction.UndoPayment(DateTime.UtcNow, DateOnly.FromDateTime(DateTime.UtcNow));
+        transaction.UndoPayment(DateTime.UtcNow);
 
         wallet.Delete(DateTime.UtcNow);
 
```

- [x] Verlos fallar

```bash
dotnet test test/Aurora.Coinly.Domain.UnitTests
```

No compila: `CS0246` sobre `PaymentMethodType`.

- [x] Implementar

`src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs` (contenido completo, reemplaza al actual):

```csharp
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.Methods;

public sealed class PaymentMethod : BaseEntity
{
    public const int MaxNameLength = 100;
    public const int MaxNotesLength = 1000;

    public Guid UserId { get; private set; }
    public string Name { get; private set; }
    public bool IsDefault { get; private set; }
    public PaymentMethodType Type { get; private set; }
    public Guid? WalletId { get; private set; }
    public BillingCycle? BillingCycle { get; private set; }
    public string? Notes { get; private set; }
    public bool IsArchived { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public DateTime? ArchivedOnUtc { get; private set; }
    public Wallet? Wallet { get; private set; }

    private PaymentMethod() : base(Guid.Empty) { } // EF Core

    private PaymentMethod(
        Guid id,
        Guid userId,
        string name,
        bool isDefault,
        PaymentMethodType type,
        Wallet? wallet,
        BillingCycle? billingCycle,
        string? notes,
        DateTime createdOnUtc) : base(id)
    {
        UserId = userId;
        Name = name;
        IsDefault = isDefault;
        Type = type;
        WalletId = wallet?.Id;
        Wallet = wallet;
        BillingCycle = billingCycle;
        Notes = notes;
        IsArchived = false;
        CreatedOnUtc = createdOnUtc;
    }

    public static Result<PaymentMethod> Create(
        Guid userId,
        string name,
        bool isDefault,
        PaymentMethodType type,
        Wallet? wallet,
        BillingCycle? billingCycle,
        string? notes,
        DateTime createdOnUtc)
    {
        BaseError? error = ValidateName(name) ?? ValidateTypeData(type, wallet, billingCycle);
        if (error is not null)
        {
            return Result.Fail<PaymentMethod>(error);
        }

        return new PaymentMethod(
            Guid.NewGuid(),
            userId,
            name.Trim(),
            isDefault,
            type,
            wallet,
            billingCycle,
            notes,
            createdOnUtc);
    }

    public Result<PaymentMethod> Update(
        string name,
        Wallet? wallet,
        BillingCycle? billingCycle,
        string? notes,
        DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<PaymentMethod>(PaymentMethodErrors.IsArchived);
        }

        BaseError? error = ValidateName(name) ?? ValidateTypeData(Type, wallet, billingCycle);
        if (error is not null)
        {
            return Result.Fail<PaymentMethod>(error);
        }

        Name = name.Trim();
        WalletId = wallet?.Id;
        Wallet = wallet;
        BillingCycle = billingCycle;
        Notes = notes;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<PaymentMethod> Archive(DateTime archivedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<PaymentMethod>(PaymentMethodErrors.IsArchived);
        }

        IsArchived = true;
        IsDefault = false;
        ArchivedOnUtc = archivedOnUtc;
        UpdatedOnUtc = archivedOnUtc;

        return this;
    }

    // The current wallet must be loaded: an immediate method can't come back with a deleted one
    public Result<PaymentMethod> Reactivate(Wallet? wallet, DateTime updatedOnUtc)
    {
        if (!IsArchived)
        {
            return Result.Fail<PaymentMethod>(PaymentMethodErrors.IsNotArchived);
        }

        Wallet? reactivationWallet = wallet ?? Wallet;

        BaseError? walletError = ValidateWallet(Type, reactivationWallet);
        if (walletError is not null)
        {
            return Result.Fail<PaymentMethod>(walletError);
        }

        WalletId = reactivationWallet?.Id;
        Wallet = reactivationWallet;
        IsArchived = false;
        ArchivedOnUtc = null;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<PaymentMethod> SetAsDefault(DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<PaymentMethod>(PaymentMethodErrors.IsArchived);
        }

        IsDefault = true;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<PaymentMethod> SetAsNotDefault(DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<PaymentMethod>(PaymentMethodErrors.IsArchived);
        }

        IsDefault = false;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public DateOnly GetMaxPaymentDate(DateOnly transactionDate) =>
        Type is PaymentMethodType.Credit && BillingCycle is not null
            ? BillingCycle.GetMaxPaymentDate(transactionDate)
            : transactionDate;

    private static BaseError? ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return PaymentMethodErrors.NameRequired;
        }

        return name.Trim().Length > MaxNameLength ? PaymentMethodErrors.NameTooLong : null;
    }

    private static BaseError? ValidateTypeData(
        PaymentMethodType type,
        Wallet? wallet,
        BillingCycle? billingCycle) =>
        ValidateWallet(type, wallet) ?? ValidateBillingCycle(type, billingCycle);

    private static BaseError? ValidateWallet(PaymentMethodType type, Wallet? wallet)
    {
        if (type is PaymentMethodType.Credit)
        {
            return wallet is null ? null : PaymentMethodErrors.WalletNotAllowed;
        }

        if (wallet is null)
        {
            return PaymentMethodErrors.WalletRequired;
        }

        return wallet.IsDeleted ? WalletErrors.IsDeleted : null;
    }

    private static BaseError? ValidateBillingCycle(PaymentMethodType type, BillingCycle? billingCycle)
    {
        if (type is PaymentMethodType.Credit)
        {
            return billingCycle is null ? PaymentMethodErrors.BillingCycleRequired : null;
        }

        return billingCycle is null ? null : PaymentMethodErrors.BillingCycleNotAllowed;
    }
}
```

`src/Aurora.Coinly.Domain/Methods/PaymentMethodErrors.cs` (contenido completo, reemplaza al actual):

```csharp
namespace Aurora.Coinly.Domain.Methods;

public static class PaymentMethodErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "PaymentMethod.NotFound",
        "The payment method with the specified identifier was not found");

    public static readonly BaseError NameRequired = BaseError.Validation(
        "PaymentMethod.NameRequired",
        "The payment method name is required");

    public static readonly BaseError NameTooLong = BaseError.Validation(
        "PaymentMethod.NameTooLong",
        "The payment method name exceeds the maximum length");

    public static readonly BaseError WalletRequired = BaseError.Validation(
        "PaymentMethod.WalletRequired",
        "An immediate payment method requires a wallet");

    public static readonly BaseError WalletNotAllowed = BaseError.Validation(
        "PaymentMethod.WalletNotAllowed",
        "A credit payment method cannot have a wallet");

    public static readonly BaseError BillingCycleRequired = BaseError.Validation(
        "PaymentMethod.BillingCycleRequired",
        "A credit payment method requires a statement cutoff day and a suggested payment day");

    public static readonly BaseError BillingCycleNotAllowed = BaseError.Validation(
        "PaymentMethod.BillingCycleNotAllowed",
        "An immediate payment method cannot have a statement cutoff day or a suggested payment day");

    public static readonly BaseError IsArchived = BaseError.Validation(
        "PaymentMethod.IsArchived",
        "The payment method is archived");

    public static readonly BaseError IsNotArchived = BaseError.Validation(
        "PaymentMethod.IsNotArchived",
        "The payment method is not archived");
}
```

`src/Aurora.Coinly.Domain/Methods/PaymentMethodType.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Methods;

public enum PaymentMethodType
{
    Immediate,
    Credit
}
```

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (cambios):

```diff
@@ -135,7 +135,7 @@ public sealed class Transaction : BaseEntity
         return this;
     }
 
-    public Result<Transaction> UndoPayment(DateTime unpaidOnUtc, DateOnly today)
+    public Result<Transaction> UndoPayment(DateTime unpaidOnUtc)
     {
         if (Status != TransactionStatus.Paid)
         {
@@ -147,11 +147,6 @@ public sealed class Transaction : BaseEntity
             return Result.Fail<Transaction>(WalletErrors.InsufficientFunds);
         }
 
-        if (!PaymentMethodIsAvailableToReverse(today))
-        {
-            return Result.Fail<Transaction>(PaymentMethodErrors.IsUnavailableToReverse);
-        }
-
         var paymentDate = PaymentDate!.Value;
 
         PaymentDate = null;
@@ -184,15 +179,4 @@ public sealed class Transaction : BaseEntity
             _ => false
         };
     }
-
-    private bool PaymentMethodIsAvailableToReverse(DateOnly today)
-    {
-        // Income transactions do not have a payment method to reverse
-        if (Type is TransactionType.Income)
-        {
-            return true;
-        }
-
-        return PaymentMethod?.IsAvailableToReverse(PaymentDate!.Value, today) ?? false;
-    }
 }
```

`src/Aurora.Coinly.Domain/Wallets/Wallet.cs` (cambios):

```diff
@@ -252,7 +252,7 @@ public sealed class Wallet : BaseEntity
             return Result.Fail<Wallet>(WalletErrors.IsDeleted);
         }
 
-        if (_methods.Any(x => !x.IsDeleted))
+        if (_methods.Any(x => !x.IsArchived))
         {
             return Result.Fail<Wallet>(WalletErrors.HasActivePaymentMethods);
         }
```

- [x] Verlo pasar

```bash
dotnet test test/Aurora.Coinly.Domain.UnitTests
```

Esperado: 259 tests en verde.

- [x] Commit: `Give payment methods a type and archive them instead of deleting` con los ficheros de esta tarea y este plan (autorizado por la aprobación del plan)

### Tarea 3: reglas del tipo, la moneda y el archivado en transacciones y wallets

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletData.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs`

`WalletData.AttachPaymentMethod` rellena el campo privado `_methods` con `UnsafeAccessor`, porque en producción solo EF Core lo llena y la reflexión rompe el build (Sonar S3011).

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` (cambios):

```diff
@@ -2,11 +2,14 @@
 using Aurora.Coinly.Domain.UnitTests.Methods;
 using Aurora.Coinly.Domain.UnitTests.Users;
 using Aurora.Coinly.Domain.UnitTests.Wallets;
+using Aurora.Coinly.Domain.Wallets;
 
 namespace Aurora.Coinly.Domain.UnitTests.Transactions;
 
 public class TransactionTests : BaseTest
 {
+    private static readonly DateOnly TransactionDate = new(2026, 3, 10);
+
     [Fact]
     public void Create_Should_SetProperties()
     {
@@ -275,4 +278,144 @@ public class TransactionTests : BaseTest
         result.IsSuccessful.Should().BeFalse();
         result.Error.Should().Be(CategoryErrors.IsArchived);
     }
+
+    [Fact]
+    public void Create_Should_Fail_WhenPaymentMethodIsArchived()
+    {
+        // Arrange
+        var category = CategoryData.GetCategory();
+        var paymentMethod = PaymentMethodData.GetPaymentMethod();
+        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);
+
+        // Act
+        var result = TransactionData.CreateTransaction(
+            category.Subcategories.First(),
+            paymentMethod,
+            TransactionDate);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(PaymentMethodErrors.IsArchived);
+    }
+
+    [Fact]
+    public void Pay_Should_Succeed_WhenPaymentMethodWasArchivedLater()
+    {
+        // Arrange
+        var paymentMethod = PaymentMethodData.GetPaymentMethod();
+        var transaction = GetExpense(paymentMethod);
+        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);
+
+        // Act
+        var result = transaction.Pay(WalletData.GetWallet(), TransactionDate, PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.IsPaid.Should().BeTrue();
+        transaction.PaymentMethodId.Should().Be(paymentMethod.Id);
+    }
+
+    [Fact]
+    public void Pay_Should_Fail_WhenWalletHasOtherCurrency()
+    {
+        // Arrange
+        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
+        var wallet = WalletData.GetWallet(new Money(100.0m, Currency.Eur), false);
+
+        // Act
+        var result = transaction.Pay(wallet, TransactionDate, PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(WalletErrors.CurrenciesNotMatch);
+        transaction.Status.Should().Be(TransactionStatus.Pending);
+    }
+
+    [Fact]
+    public void Pay_Should_Fail_WhenWalletHasInsufficientFunds()
+    {
+        // Arrange
+        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
+        var wallet = WalletData.GetWallet(new Money(5.0m, Currency.Usd), false);
+
+        // Act
+        var result = transaction.Pay(wallet, TransactionDate, PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(WalletErrors.InsufficientFunds);
+        wallet.AvailableAmount.Should().Be(new Money(5.0m, Currency.Usd));
+    }
+
+    [Fact]
+    public void Pay_Should_LeaveNegativeBalance_WhenWalletAllowsNegative()
+    {
+        // Arrange
+        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
+        var wallet = WalletData.GetWallet(new Money(5.0m, Currency.Usd), true);
+
+        // Act
+        var result = transaction.Pay(wallet, TransactionDate, PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        wallet.AvailableAmount.Should().Be(new Money(-5.0m, Currency.Usd));
+    }
+
+    [Fact]
+    public void UndoPayment_Should_Fail_WhenPaymentMethodIsImmediate()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var transaction = GetExpense(PaymentMethodData.GetImmediatePaymentMethod(wallet));
+        transaction.Pay(wallet, TransactionDate, PaymentMethodData.CreatedOnUtc);
+
+        // Act
+        var result = transaction.UndoPayment(PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(TransactionErrors.ImmediatePaymentNotReversible);
+        transaction.IsPaid.Should().BeTrue();
+        transaction.WalletId.Should().Be(wallet.Id);
+    }
+
+    [Fact]
+    public void UndoPayment_Should_Succeed_WhenCreditPaymentIsOld()
+    {
+        // Arrange
+        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
+        transaction.Pay(WalletData.GetWallet(), TransactionDate, PaymentMethodData.CreatedOnUtc);
+
+        // Act
+        var result = transaction.UndoPayment(PaymentMethodData.UpdatedOnUtc.AddYears(1));
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.Status.Should().Be(TransactionStatus.Pending);
+    }
+
+    [Fact]
+    public void UndoPayment_Should_Succeed_WhenTransactionHasNoPaymentMethod()
+    {
+        // Arrange
+        var transaction = TransactionData.CreateTransaction(
+            CategoryData.GetCategory().Subcategories.First(),
+            null,
+            TransactionDate).Value;
+        transaction.Pay(WalletData.GetWallet(), TransactionDate, PaymentMethodData.CreatedOnUtc);
+
+        // Act
+        var result = transaction.UndoPayment(PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.Status.Should().Be(TransactionStatus.Pending);
+    }
+
+    private static Transaction GetExpense(PaymentMethod paymentMethod) =>
+        TransactionData.CreateTransaction(
+            CategoryData.GetCategory().Subcategories.First(),
+            paymentMethod,
+            TransactionDate).Value;
 }
```

`test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletData.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
-using Aurora.Coinly.Domain.UnitTests.Users;
+using System.Runtime.CompilerServices;
+using Aurora.Coinly.Domain.UnitTests.Users;
 using Aurora.Coinly.Domain.Wallets;
 
 namespace Aurora.Coinly.Domain.UnitTests.Wallets;
@@ -12,14 +13,23 @@ internal static class WalletData
     public static readonly Color Color = Color.Create("#000000").Value;
     public const string? Notes = "Notes of the category";
 
-    public static Wallet GetWallet() => Wallet.Create(
+    public static Wallet GetWallet() => GetWallet(AvailableAmount, AllowNegative);
+
+    public static Wallet GetWallet(Money availableAmount, bool allowNegative) => Wallet.Create(
         UserData.GetUser().Id,
         Name,
-        AvailableAmount,
+        availableAmount,
         Type,
-        AllowNegative,
+        allowNegative,
         Color,
         Notes,
         DateOnly.FromDateTime(DateTime.UtcNow),
         DateTime.UtcNow);
-}
+
+    // Only EF Core fills Wallet.Methods, so a test that needs them loaded adds them to the backing field
+    public static void AttachPaymentMethod(Wallet wallet, PaymentMethod paymentMethod) =>
+        GetMethods(wallet).Add(paymentMethod);
+
+    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_methods")]
+    private static extern ref List<PaymentMethod> GetMethods(Wallet wallet);
+}
```

`test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs` (cambios):

```diff
@@ -553,6 +553,39 @@ public class WalletTests : BaseTest
         result.Error.Should().Be(WalletErrors.IsDeleted);
     }
 
+    [Fact]
+    public void Delete_Should_Fail_WhenHasActivePaymentMethod()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        WalletData.AttachPaymentMethod(wallet, PaymentMethodData.GetImmediatePaymentMethod(wallet));
+
+        // Act
+        var result = wallet.Delete(PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(WalletErrors.HasActivePaymentMethods);
+        wallet.IsDeleted.Should().BeFalse();
+    }
+
+    [Fact]
+    public void Delete_Should_Succeed_WhenPaymentMethodsAreArchived()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
+        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);
+        WalletData.AttachPaymentMethod(wallet, paymentMethod);
+
+        // Act
+        var result = wallet.Delete(PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        wallet.IsDeleted.Should().BeTrue();
+    }
+
     [Fact]
     public void RemoveTransaction_Should_SetProperties()
     {
```

- [x] Verlos fallar

```bash
dotnet test test/Aurora.Coinly.Domain.UnitTests
```

No compila: `CS0117` sobre `TransactionErrors.ImmediatePaymentNotReversible`.

- [x] Implementar

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (cambios):

```diff
@@ -54,6 +54,11 @@ public sealed class Transaction : BaseEntity
             return Result.Fail<Transaction>(CategoryErrors.SubcategoryIsArchived);
         }
 
+        if (paymentMethod?.IsArchived is true)
+        {
+            return Result.Fail<Transaction>(PaymentMethodErrors.IsArchived);
+        }
+
         var transaction = new Transaction
         {
             UserId = userId,
@@ -87,6 +92,11 @@ public sealed class Transaction : BaseEntity
             return Result.Fail<Transaction>(WalletErrors.IsDeleted);
         }
 
+        if (wallet.AvailableAmount.Currency != Amount.Currency)
+        {
+            return Result.Fail<Transaction>(WalletErrors.CurrenciesNotMatch);
+        }
+
         if (!WalletIsAvailableForPayment(wallet))
         {
             return Result.Fail<Transaction>(WalletErrors.InsufficientFunds);
@@ -142,6 +152,11 @@ public sealed class Transaction : BaseEntity
             return Result.Fail<Transaction>(TransactionErrors.NotPaid);
         }
 
+        if (PaymentMethod?.Type is PaymentMethodType.Immediate)
+        {
+            return Result.Fail<Transaction>(TransactionErrors.ImmediatePaymentNotReversible);
+        }
+
         if (!WalletIsAvailableForUndoPayment())
         {
             return Result.Fail<Transaction>(WalletErrors.InsufficientFunds);
```

`src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs` (cambios):

```diff
@@ -26,6 +26,10 @@ public static class TransactionErrors
         "Transaction.NotPaid",
         "The transaction is not in paid status");
 
+    public static readonly BaseError ImmediatePaymentNotReversible = BaseError.Validation(
+        "Transaction.ImmediatePaymentNotReversible",
+        "The payment of an expense made with an immediate payment method cannot be undone");
+
     public static readonly BaseError NotPending = BaseError.Validation(
         "Transaction.NotPending",
         "The transaction is not in pending status");
```

`src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs` (cambios):

```diff
@@ -12,7 +12,7 @@ public static class WalletErrors
 
     public static readonly BaseError CurrenciesNotMatch = BaseError.Validation(
         "Wallet.CurrenciesNotMatch",
-        "The currencies of the wallets do not match");
+        "The currencies do not match");
 
     public static readonly BaseError HasActivePaymentMethods = BaseError.Validation(
         "Wallet.HasActivePaymentMethods",
```

- [x] Verlo pasar

```bash
dotnet test test/Aurora.Coinly.Domain.UnitTests
```

Esperado: 269 tests en verde.

- [x] Commit: `Enforce payment method type, currency and archiving in transactions` con los ficheros de esta tarea y este plan (autorizado por la aprobación del plan)

### Tarea 4: comandos de métodos de pago por tipo y archivado

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Methods/Archive/ArchivePaymentMethodCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Methods/Archive/ArchivePaymentMethodHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/Create/CreatePaymentMethodCommand.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/Create/CreatePaymentMethodHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/Create/CreatePaymentMethodValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/PaymentMethodModel.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/SetDefault/SetDefaultPaymentMethodHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/Update/UpdatePaymentMethodCommand.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/Update/UpdatePaymentMethodHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/Update/UpdatePaymentMethodValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/WalletModel.cs`
- Borrar: `src/Aurora.Coinly.Application/Methods/Delete/DeletePaymentMethodCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Methods/Delete/DeletePaymentMethodHandler.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Methods/Archive/ArchivePaymentMethodHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Methods/Create/CreatePaymentMethodHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Methods/Create/CreatePaymentMethodValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Methods/PaymentMethodCommandData.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Methods/Update/UpdatePaymentMethodHandlerTests.cs`

`Archive/` reemplaza a `Delete/`. `PaymentMethodModel`, la lista, `WalletModel`, `CreateExpense` y `UndoPayment` se adaptan aquí solo para que Application compile; las tareas 6 y 7 los terminan.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs` (cambios):

```diff
@@ -4,9 +4,11 @@ global using Aurora.Coinly.Application.Abstractions.Time;
 global using Aurora.Coinly.Application.UnitTests.Abstractions;
 global using Aurora.Coinly.Domain.Abstractions;
 global using Aurora.Coinly.Domain.Categories;
+global using Aurora.Coinly.Domain.Methods;
 global using Aurora.Coinly.Domain.Shared;
 global using Aurora.Coinly.Domain.Transactions;
 global using Aurora.Coinly.Domain.Users;
+global using Aurora.Coinly.Domain.Wallets;
 global using AwesomeAssertions;
 global using Microsoft.EntityFrameworkCore;
 global using NSubstitute;
```

`test/Aurora.Coinly.Application.UnitTests/Methods/Archive/ArchivePaymentMethodHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Methods.Archive;

namespace Aurora.Coinly.Application.UnitTests.Methods.Archive;

public sealed class ArchivePaymentMethodHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ArchivePaymentMethodHandler _handler;

    public ArchivePaymentMethodHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _dateTimeService.UtcNow.Returns(PaymentMethodCommandData.UtcNow);
        _handler = new ArchivePaymentMethodHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ArchiveMethod_When_MethodIsActive()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId, true);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(new ArchivePaymentMethodCommand(method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        method.IsArchived.Should().BeTrue();
        method.IsDefault.Should().BeFalse();
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_MethodBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(new ArchivePaymentMethodCommand(method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NotFound);
        method.IsArchived.Should().BeFalse();
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Methods/Create/CreatePaymentMethodHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Methods.Create;

namespace Aurora.Coinly.Application.UnitTests.Methods.Create;

public sealed class CreatePaymentMethodHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreatePaymentMethodHandler _handler;

    public CreatePaymentMethodHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _dateTimeService.UtcNow.Returns(PaymentMethodCommandData.UtcNow);
        _handler = new CreatePaymentMethodHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_CreateImmediateMethod_When_WalletIsOwn()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        DbSet<PaymentMethod> methods = _dbContext.Seed(c => c.PaymentMethods);

        // Act
        Result<Guid> result = await _handler.Handle(GetImmediateCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        methods.Received(1).Add(Arg.Is<PaymentMethod>(x =>
            x.Type == PaymentMethodType.Immediate &&
            x.WalletId == wallet.Id &&
            x.UserId == PaymentMethodCommandData.UserId));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_CreateCreditMethod_When_DaysAreGiven()
    {
        // Arrange
        DbSet<PaymentMethod> methods = _dbContext.Seed(c => c.PaymentMethods);

        // Act
        Result<Guid> result = await _handler.Handle(GetCreditCommand(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        methods.Received(1).Add(Arg.Is<PaymentMethod>(x =>
            x.Type == PaymentMethodType.Credit &&
            x.WalletId == null &&
            x.BillingCycle!.StatementCutoffDay == PaymentMethodCommandData.StatementCutoffDay &&
            x.BillingCycle.SuggestedPaymentDay == PaymentMethodCommandData.SuggestedPaymentDay));
    }

    [Fact]
    public async Task Should_ReturnWalletNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.PaymentMethods);

        // Act
        Result<Guid> result = await _handler.Handle(GetImmediateCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SetAsDefault_When_MethodIsTheFirst()
    {
        // Arrange
        DbSet<PaymentMethod> methods = _dbContext.Seed(c => c.PaymentMethods);

        // Act
        await _handler.Handle(GetCreditCommand(), CancellationToken.None);

        // Assert
        methods.Received(1).Add(Arg.Is<PaymentMethod>(x => x.IsDefault));
    }

    [Fact]
    public async Task Should_NotSetAsDefault_When_AllMethodsAreArchived()
    {
        // Arrange
        PaymentMethod archived = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId, true);
        archived.Archive(PaymentMethodCommandData.UtcNow);
        DbSet<PaymentMethod> methods = _dbContext.Seed(c => c.PaymentMethods, archived);

        // Act
        await _handler.Handle(GetCreditCommand(), CancellationToken.None);

        // Assert
        methods.Received(1).Add(Arg.Is<PaymentMethod>(x => !x.IsDefault));
    }

    [Fact]
    public async Task Should_ReplaceDefaultMethod_When_DefaultIsRequested()
    {
        // Arrange
        PaymentMethod current = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId, true);
        DbSet<PaymentMethod> methods = _dbContext.Seed(c => c.PaymentMethods, current);

        // Act
        await _handler.Handle(GetCreditCommand(true), CancellationToken.None);

        // Assert
        current.IsDefault.Should().BeFalse();
        methods.Received(1).Add(Arg.Is<PaymentMethod>(x => x.IsDefault));
    }

    private static CreatePaymentMethodCommand GetImmediateCommand(Guid walletId) => new(
        "Débito",
        false,
        PaymentMethodType.Immediate,
        walletId,
        null,
        null,
        null);

    private static CreatePaymentMethodCommand GetCreditCommand(bool isDefault = false) => new(
        "Visa",
        isDefault,
        PaymentMethodType.Credit,
        null,
        PaymentMethodCommandData.StatementCutoffDay,
        PaymentMethodCommandData.SuggestedPaymentDay,
        null);
}
```

`test/Aurora.Coinly.Application.UnitTests/Methods/Create/CreatePaymentMethodValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Methods.Create;
using FluentValidation.Results;

namespace Aurora.Coinly.Application.UnitTests.Methods.Create;

public sealed class CreatePaymentMethodValidatorTests
{
    private readonly CreatePaymentMethodValidator _validator = new();

    [Fact]
    public void Should_BeValid_When_BothDaysAreGiven()
    {
        // Arrange

        // Act
        ValidationResult result = _validator.Validate(GetCommand(PaymentMethodType.Credit, 20, 5));

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Should_Fail_When_TypeIsMissing()
    {
        // Arrange

        // Act
        ValidationResult result = _validator.Validate(GetCommand(null, 20, 5));

        // Assert
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreatePaymentMethodCommand.Type));
    }

    [Theory]
    [InlineData(20, null, nameof(CreatePaymentMethodCommand.SuggestedPaymentDay))]
    [InlineData(null, 5, nameof(CreatePaymentMethodCommand.StatementCutoffDay))]
    [InlineData(32, 5, nameof(CreatePaymentMethodCommand.StatementCutoffDay))]
    [InlineData(20, 0, nameof(CreatePaymentMethodCommand.SuggestedPaymentDay))]
    public void Should_Fail_When_DaysAreIncompleteOrOutOfRange(
        int? statementCutoffDay,
        int? suggestedPaymentDay,
        string propertyName)
    {
        // Arrange

        // Act
        ValidationResult result = _validator.Validate(
            GetCommand(PaymentMethodType.Credit, statementCutoffDay, suggestedPaymentDay));

        // Assert
        result.Errors.Should().Contain(x => x.PropertyName == propertyName);
    }

    private static CreatePaymentMethodCommand GetCommand(
        PaymentMethodType? type,
        int? statementCutoffDay,
        int? suggestedPaymentDay) => new(
            "Visa",
            false,
            type,
            null,
            statementCutoffDay,
            suggestedPaymentDay,
            null);
}
```

`test/Aurora.Coinly.Application.UnitTests/Methods/PaymentMethodCommandData.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.UnitTests.Methods;

internal static class PaymentMethodCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);
    public const int StatementCutoffDay = 20;
    public const int SuggestedPaymentDay = 5;

    public static Wallet GetWallet(
        Guid userId,
        decimal availableAmount = 100m,
        string currencyCode = "USD") => Wallet.Create(
            userId,
            "Banco",
            new Money(availableAmount, Currency.FromCode(currencyCode)),
            WalletType.Bank,
            false,
            Color.Create("#000000").Value,
            null,
            Today,
            UtcNow);

    public static PaymentMethod GetImmediateMethod(Wallet wallet, bool isDefault = false) => PaymentMethod.Create(
        wallet.UserId,
        "Débito",
        isDefault,
        PaymentMethodType.Immediate,
        wallet,
        null,
        null,
        UtcNow).Value;

    public static PaymentMethod GetCreditMethod(Guid userId, bool isDefault = false) => PaymentMethod.Create(
        userId,
        "Visa",
        isDefault,
        PaymentMethodType.Credit,
        null,
        BillingCycle.Create(StatementCutoffDay, SuggestedPaymentDay).Value,
        null,
        UtcNow).Value;
}
```

`test/Aurora.Coinly.Application.UnitTests/Methods/Update/UpdatePaymentMethodHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Methods.Update;

namespace Aurora.Coinly.Application.UnitTests.Methods.Update;

public sealed class UpdatePaymentMethodHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly UpdatePaymentMethodHandler _handler;

    public UpdatePaymentMethodHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _dateTimeService.UtcNow.Returns(PaymentMethodCommandData.UtcNow);
        _handler = new UpdatePaymentMethodHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_UpdateBillingCycle_When_MethodIsCredit()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(
            new UpdatePaymentMethodCommand(method.Id, "Visa Oro", null, 10, 25, null),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        method.Name.Should().Be("Visa Oro");
        method.BillingCycle.Should().Be(BillingCycle.Create(10, 25).Value);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_MethodBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(
            new UpdatePaymentMethodCommand(method.Id, "Visa Oro", null, 10, 25, null),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NotFound);
    }

    [Fact]
    public async Task Should_ReturnWalletNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet ownWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        Wallet otherWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.OtherUserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(ownWallet);
        _dbContext.Seed(c => c.Wallets, ownWallet, otherWallet);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(
            new UpdatePaymentMethodCommand(method.Id, "Débito", otherWallet.Id, null, null, null),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        method.WalletId.Should().Be(ownWallet.Id);
    }
}
```

- [x] Verlos fallar

```bash
dotnet test test/Aurora.Coinly.Application.UnitTests
```

No compila `src/Aurora.Coinly.Application`: `CS1061`, `CS0117`, `CS1501` y `CS1503` por los miembros y firmas que cambió la tarea 2. Los tests ni siquiera llegan a compilarse.

- [x] Implementar

`src/Aurora.Coinly.Application/Methods/Archive/ArchivePaymentMethodCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Methods.Archive;

public sealed record ArchivePaymentMethodCommand(Guid Id) : ICommand;
```

`src/Aurora.Coinly.Application/Methods/Archive/ArchivePaymentMethodHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Methods.Archive;

internal sealed class ArchivePaymentMethodHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ArchivePaymentMethodCommand>
{
    public async Task<Result> Handle(
        ArchivePaymentMethodCommand command,
        CancellationToken cancellationToken)
    {
        // Get payment method
        PaymentMethod? paymentMethod = await dbContext
            .PaymentMethods
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (paymentMethod is null)
        {
            return Result.Fail(PaymentMethodErrors.NotFound);
        }

        // Archive payment method
        Result<PaymentMethod> result = paymentMethod.Archive(dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/Methods/Create/CreatePaymentMethodCommand.cs` (contenido completo, reemplaza al actual):

```csharp
namespace Aurora.Coinly.Application.Methods.Create;

public sealed record CreatePaymentMethodCommand(
    string Name,
    bool IsDefault,
    PaymentMethodType? Type,
    Guid? WalletId,
    int? StatementCutoffDay,
    int? SuggestedPaymentDay,
    string? Notes) : ICommand<Guid>;
```

`src/Aurora.Coinly.Application/Methods/Create/CreatePaymentMethodHandler.cs` (contenido completo, reemplaza al actual):

```csharp
namespace Aurora.Coinly.Application.Methods.Create;

internal sealed class CreatePaymentMethodHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreatePaymentMethodCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreatePaymentMethodCommand command,
        CancellationToken cancellationToken)
    {
        // Get wallet
        Wallet? wallet = null;
        if (command.WalletId is not null)
        {
            wallet = await dbContext
                .Wallets
                .SingleOrDefaultAsync(x => x.Id == command.WalletId.Value && x.UserId == userContext.UserId, cancellationToken);

            if (wallet is null)
            {
                return Result.Fail<Guid>(WalletErrors.NotFound);
            }
        }

        // Get billing cycle
        BillingCycle? billingCycle = null;
        if (command.StatementCutoffDay is int statementCutoffDay && command.SuggestedPaymentDay is int suggestedPaymentDay)
        {
            Result<BillingCycle> billingCycleResult = BillingCycle.Create(statementCutoffDay, suggestedPaymentDay);
            if (!billingCycleResult.IsSuccessful)
            {
                return Result.Fail<Guid>(billingCycleResult.Error);
            }

            billingCycle = billingCycleResult.Value;
        }

        // Get other payment methods: the first one a user creates is the default
        List<PaymentMethod> methods = await dbContext
            .PaymentMethods
            .Where(x => x.UserId == userContext.UserId)
            .ToListAsync(cancellationToken);

        bool isDefault = command.IsDefault || methods.Count == 0;

        // Create payment method
        Result<PaymentMethod> result = PaymentMethod.Create(
            userContext.UserId,
            command.Name,
            isDefault,
            command.Type!.Value,
            wallet,
            billingCycle,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        if (isDefault)
        {
            // Rows deleted before archiving existed can still carry the default mark
            PaymentMethod? defaultMethod = methods.Find(x => x.IsDefault && !x.IsArchived);
            defaultMethod?.SetAsNotDefault(dateTimeService.UtcNow);
        }

        dbContext.PaymentMethods.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
```

`src/Aurora.Coinly.Application/Methods/Create/CreatePaymentMethodValidator.cs` (contenido completo, reemplaza al actual):

```csharp
namespace Aurora.Coinly.Application.Methods.Create;

internal sealed class CreatePaymentMethodValidator : AbstractValidator<CreatePaymentMethodCommand>
{
    public CreatePaymentMethodValidator()
    {
        RuleFor(x => x.Name).MustBeValidName(PaymentMethod.MaxNameLength);

        RuleFor(x => x.Type)
            .NotNull()
            .IsInEnum();

        RuleFor(x => x.WalletId)
            .NotEqual(Guid.Empty)
            .When(x => x.WalletId is not null);

        RuleFor(x => x.StatementCutoffDay)
            .InclusiveBetween(BillingCycle.MinDay, BillingCycle.MaxDay);

        RuleFor(x => x.StatementCutoffDay)
            .NotNull()
            .When(x => x.SuggestedPaymentDay is not null);

        RuleFor(x => x.SuggestedPaymentDay)
            .InclusiveBetween(BillingCycle.MinDay, BillingCycle.MaxDay);

        RuleFor(x => x.SuggestedPaymentDay)
            .NotNull()
            .When(x => x.StatementCutoffDay is not null);

        RuleFor(x => x.Notes).MaximumLength(PaymentMethod.MaxNotesLength);
    }
}
```

`src/Aurora.Coinly.Application/Methods/Delete/DeletePaymentMethodCommand.cs`: borrar con `git rm`.

`src/Aurora.Coinly.Application/Methods/Delete/DeletePaymentMethodHandler.cs`: borrar con `git rm`.

`src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs` (cambios):

```diff
@@ -18,7 +18,7 @@ internal sealed class GetPaymentMethodListHandler(
 
         if (!request.ShowDeleted)
         {
-            query = query.Where(x => !x.IsDeleted);
+            query = query.Where(x => !x.IsArchived);
         }
 
         List<PaymentMethod> paymentMethods = await query.OrderBy(x => x.Name).ToListAsync(cancellationToken);
```

`src/Aurora.Coinly.Application/Methods/PaymentMethodModel.cs` (contenido completo, reemplaza al actual):

```csharp
using Aurora.Coinly.Application.Wallets;

namespace Aurora.Coinly.Application.Methods;

public sealed record PaymentMethodModel(
    Guid PaymentMethodId,
    WalletModel? Wallet,
    string Name,
    bool IsDefault,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    PaymentMethodType Type,
    int? StatementCutoffDay,
    int? SuggestedPaymentDay,
    bool IsArchived,
    string? Notes);

internal static class PaymentMethodModelExtensions
{
    internal static PaymentMethodModel ToModel(this PaymentMethod paymentMethod) => new(
        paymentMethod.Id,
        paymentMethod.Wallet?.ToModel(),
        paymentMethod.Name,
        paymentMethod.IsDefault,
        paymentMethod.Type,
        paymentMethod.BillingCycle?.StatementCutoffDay,
        paymentMethod.BillingCycle?.SuggestedPaymentDay,
        paymentMethod.IsArchived,
        paymentMethod.Notes);
}
```

`src/Aurora.Coinly.Application/Methods/SetDefault/SetDefaultPaymentMethodHandler.cs` (cambios):

```diff
@@ -6,23 +6,23 @@ internal sealed class SetDefaultPaymentMethodHandler(
     IDateTimeService dateTimeService) : ICommandHandler<SetDefaultPaymentMethodCommand>
 {
     public async Task<Result> Handle(
-        SetDefaultPaymentMethodCommand request,
+        SetDefaultPaymentMethodCommand command,
         CancellationToken cancellationToken)
     {
         // Get payment method
         PaymentMethod? paymentMethod = await dbContext
             .PaymentMethods
-            .SingleOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);
+            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);
 
         if (paymentMethod is null)
         {
-            return Result.Fail<Guid>(PaymentMethodErrors.NotFound);
+            return Result.Fail(PaymentMethodErrors.NotFound);
         }
 
         // Get existing default method
         var defaultMethod = await dbContext
             .PaymentMethods
-            .SingleOrDefaultAsync(x => x.UserId == userContext.UserId && x.IsDefault && !x.IsDeleted, cancellationToken);
+            .SingleOrDefaultAsync(x => x.UserId == userContext.UserId && x.IsDefault && !x.IsArchived, cancellationToken);
 
         if (defaultMethod is not null && defaultMethod.Id != paymentMethod.Id)
         {
```

`src/Aurora.Coinly.Application/Methods/Update/UpdatePaymentMethodCommand.cs` (contenido completo, reemplaza al actual):

```csharp
namespace Aurora.Coinly.Application.Methods.Update;

public sealed record UpdatePaymentMethodCommand(
    Guid Id,
    string Name,
    Guid? WalletId,
    int? StatementCutoffDay,
    int? SuggestedPaymentDay,
    string? Notes) : ICommand;
```

`src/Aurora.Coinly.Application/Methods/Update/UpdatePaymentMethodHandler.cs` (contenido completo, reemplaza al actual):

```csharp
namespace Aurora.Coinly.Application.Methods.Update;

internal sealed class UpdatePaymentMethodHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UpdatePaymentMethodCommand>
{
    public async Task<Result> Handle(
        UpdatePaymentMethodCommand command,
        CancellationToken cancellationToken)
    {
        // Get payment method
        PaymentMethod? paymentMethod = await dbContext
            .PaymentMethods
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (paymentMethod is null)
        {
            return Result.Fail(PaymentMethodErrors.NotFound);
        }

        // Get wallet
        Wallet? wallet = null;
        if (command.WalletId is not null)
        {
            wallet = await dbContext
                .Wallets
                .SingleOrDefaultAsync(x => x.Id == command.WalletId.Value && x.UserId == userContext.UserId, cancellationToken);

            if (wallet is null)
            {
                return Result.Fail(WalletErrors.NotFound);
            }
        }

        // Get billing cycle
        BillingCycle? billingCycle = null;
        if (command.StatementCutoffDay is int statementCutoffDay && command.SuggestedPaymentDay is int suggestedPaymentDay)
        {
            Result<BillingCycle> billingCycleResult = BillingCycle.Create(statementCutoffDay, suggestedPaymentDay);
            if (!billingCycleResult.IsSuccessful)
            {
                return Result.Fail(billingCycleResult.Error);
            }

            billingCycle = billingCycleResult.Value;
        }

        // Update payment method
        Result<PaymentMethod> result = paymentMethod.Update(
            command.Name,
            wallet,
            billingCycle,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/Methods/Update/UpdatePaymentMethodValidator.cs` (contenido completo, reemplaza al actual):

```csharp
namespace Aurora.Coinly.Application.Methods.Update;

internal sealed class UpdatePaymentMethodValidator : AbstractValidator<UpdatePaymentMethodCommand>
{
    public UpdatePaymentMethodValidator()
    {
        RuleFor(x => x.Name).MustBeValidName(PaymentMethod.MaxNameLength);

        RuleFor(x => x.WalletId)
            .NotEqual(Guid.Empty)
            .When(x => x.WalletId is not null);

        RuleFor(x => x.StatementCutoffDay)
            .InclusiveBetween(BillingCycle.MinDay, BillingCycle.MaxDay);

        RuleFor(x => x.StatementCutoffDay)
            .NotNull()
            .When(x => x.SuggestedPaymentDay is not null);

        RuleFor(x => x.SuggestedPaymentDay)
            .InclusiveBetween(BillingCycle.MinDay, BillingCycle.MaxDay);

        RuleFor(x => x.SuggestedPaymentDay)
            .NotNull()
            .When(x => x.StatementCutoffDay is not null);

        RuleFor(x => x.Notes).MaximumLength(PaymentMethod.MaxNotesLength);
    }
}
```

`src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionHandler.cs` (cambios):

```diff
@@ -39,18 +39,13 @@ internal sealed class CreateExpenseTransactionHandler(
             return Result.Fail<Guid>(PaymentMethodErrors.NotFound);
         }
 
-        if (method.IsDeleted)
-        {
-            return Result.Fail<Guid>(PaymentMethodErrors.IsDeleted);
-        }
-
         // Create transaction
         var result = Transaction.Create(
             userContext.UserId,
             request.Description,
             subcategory,
             request.TransactionDate,
-            GetMaxPaymentDate(method, request.TransactionDate),
+            method.GetMaxPaymentDate(request.TransactionDate),
             new Money(request.Amount, Currency.FromCode(request.CurrencyCode)),
             method,
             request.Notes,
@@ -94,31 +89,4 @@ internal sealed class CreateExpenseTransactionHandler(
 
         return transaction.Id;
     }
-
-    private DateOnly GetMaxPaymentDate(PaymentMethod method, DateOnly transactionDate)
-    {
-        var maxPaymentDate = transactionDate;
-
-        if (method.AutoMarkAsPaid)
-        {
-            return maxPaymentDate;
-        }
-
-        var suggestedPaymentDay = method.SuggestedPaymentDay ?? 1;
-        var statementCutoffDay = method.StatementCutoffDay ?? 1;
-
-        maxPaymentDate = new DateOnly(transactionDate.Year, transactionDate.Month, suggestedPaymentDay);
-
-        if (transactionDate.Day >= statementCutoffDay)
-        {
-            maxPaymentDate = maxPaymentDate.AddMonths(1);
-        }
-
-        if (statementCutoffDay > suggestedPaymentDay)
-        {
-            maxPaymentDate = maxPaymentDate.AddMonths(1);
-        }
-
-        return maxPaymentDate;
-    }
 }
```

`src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentHandler.cs` (cambios):

```diff
@@ -25,7 +25,7 @@ internal sealed class UndoTransactionPaymentHandler(
         }
 
         // Undo payment
-        var result = transaction.UndoPayment(dateTimeService.UtcNow, dateTimeService.Today);
+        var result = transaction.UndoPayment(dateTimeService.UtcNow);
 
         if (!result.IsSuccessful)
         {
```

`src/Aurora.Coinly.Application/Wallets/WalletModel.cs` (cambios):

```diff
@@ -30,7 +30,7 @@ internal static class WalletModelExtensions
         wallet.Type,
         wallet.AllowNegative,
         wallet.Color,
-        !wallet.Methods.Any(x => !x.IsDeleted) && !wallet.IsDeleted,
+        !wallet.Methods.Any(x => !x.IsArchived) && !wallet.IsDeleted,
         wallet.IsDeleted,
         wallet.Notes,
         wallet.OpenedOn,
```

- [x] Verlo pasar

```bash
dotnet test test/Aurora.Coinly.Application.UnitTests
```

Esperado: 67 tests en verde.

- [x] Commit: `Adapt payment method commands to their type and archiving` con los ficheros de esta tarea y este plan (autorizado por la aprobación del plan)

### Tarea 5: reactivar un método de pago

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Methods/Reactivate/ReactivatePaymentMethodCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Methods/Reactivate/ReactivatePaymentMethodHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Methods/Reactivate/ReactivatePaymentMethodValidator.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Methods/Reactivate/ReactivatePaymentMethodHandlerTests.cs`

El handler carga el wallet actual con `Include`: sin él, un método de contado cuyo wallet sigue activo no se podría reactivar.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Methods/Reactivate/ReactivatePaymentMethodHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Methods.Reactivate;

namespace Aurora.Coinly.Application.UnitTests.Methods.Reactivate;

public sealed class ReactivatePaymentMethodHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ReactivatePaymentMethodHandler _handler;

    public ReactivatePaymentMethodHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _dateTimeService.UtcNow.Returns(PaymentMethodCommandData.UtcNow);
        _handler = new ReactivatePaymentMethodHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ReactivateMethod_When_NoWalletIsGiven()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId);
        method.Archive(PaymentMethodCommandData.UtcNow);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(new ReactivatePaymentMethodCommand(method.Id, null), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        method.IsArchived.Should().BeFalse();
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReplaceDeletedWallet_When_OtherWalletIsGiven()
    {
        // Arrange
        Wallet deletedWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        Wallet newWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(deletedWallet);
        method.Archive(PaymentMethodCommandData.UtcNow);
        deletedWallet.Delete(PaymentMethodCommandData.UtcNow);
        _dbContext.Seed(c => c.Wallets, deletedWallet, newWallet);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(
            new ReactivatePaymentMethodCommand(method.Id, newWallet.Id),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        method.IsArchived.Should().BeFalse();
        method.WalletId.Should().Be(newWallet.Id);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_MethodBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
        method.Archive(PaymentMethodCommandData.UtcNow);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(new ReactivatePaymentMethodCommand(method.Id, null), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NotFound);
        method.IsArchived.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnWalletNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet ownWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        Wallet otherWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.OtherUserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(ownWallet);
        method.Archive(PaymentMethodCommandData.UtcNow);
        _dbContext.Seed(c => c.Wallets, ownWallet, otherWallet);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(
            new ReactivatePaymentMethodCommand(method.Id, otherWallet.Id),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        method.IsArchived.Should().BeTrue();
    }
}
```

- [x] Verlos fallar

```bash
dotnet test test/Aurora.Coinly.Application.UnitTests
```

No compila: `CS0234` y `CS0246` sobre `Aurora.Coinly.Application.Methods.Reactivate` y sus tipos.

- [x] Implementar

`src/Aurora.Coinly.Application/Methods/Reactivate/ReactivatePaymentMethodCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Methods.Reactivate;

public sealed record ReactivatePaymentMethodCommand(Guid Id, Guid? WalletId) : ICommand;
```

`src/Aurora.Coinly.Application/Methods/Reactivate/ReactivatePaymentMethodHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Methods.Reactivate;

internal sealed class ReactivatePaymentMethodHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ReactivatePaymentMethodCommand>
{
    public async Task<Result> Handle(
        ReactivatePaymentMethodCommand command,
        CancellationToken cancellationToken)
    {
        // Get payment method with its wallet, which may have been deleted since
        PaymentMethod? paymentMethod = await dbContext
            .PaymentMethods
            .Include(x => x.Wallet)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (paymentMethod is null)
        {
            return Result.Fail(PaymentMethodErrors.NotFound);
        }

        // Get the new wallet
        Wallet? wallet = null;
        if (command.WalletId is not null)
        {
            wallet = await dbContext
                .Wallets
                .SingleOrDefaultAsync(x => x.Id == command.WalletId.Value && x.UserId == userContext.UserId, cancellationToken);

            if (wallet is null)
            {
                return Result.Fail(WalletErrors.NotFound);
            }
        }

        // Reactivate payment method
        Result<PaymentMethod> result = paymentMethod.Reactivate(wallet, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/Methods/Reactivate/ReactivatePaymentMethodValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Methods.Reactivate;

internal sealed class ReactivatePaymentMethodValidator : AbstractValidator<ReactivatePaymentMethodCommand>
{
    public ReactivatePaymentMethodValidator()
    {
        RuleFor(x => x.WalletId)
            .NotEqual(Guid.Empty)
            .When(x => x.WalletId is not null);
    }
}
```

- [x] Verlo pasar

```bash
dotnet test test/Aurora.Coinly.Application.UnitTests
```

Esperado: 71 tests en verde.

- [x] Commit: `Reactivate archived payment methods` con los ficheros de esta tarea y este plan (autorizado por la aprobación del plan)

### Tarea 6: registrar un gasto según el tipo de su método

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionCommand.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionValidator.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs`

El comando pierde `MakePayment` y `WalletId`. El gasto se añade al contexto solo después de pagarlo, así que un pago fallido no guarda nada.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs` (cambios):

```diff
@@ -1,5 +1,6 @@
 using Aurora.Coinly.Application.Transactions.CreateExpense;
 using Aurora.Coinly.Application.UnitTests.Categories;
+using Aurora.Coinly.Application.UnitTests.Methods;
 
 namespace Aurora.Coinly.Application.UnitTests.Transactions.CreateExpense;
 
@@ -78,17 +79,106 @@ public sealed class CreateExpenseTransactionHandlerTests
         result.Error.Should().Be(CategoryErrors.InvalidType);
     }
 
-    private static CreateExpenseTransactionCommand GetCommand(Guid subcategoryId) => new(
+    [Fact]
+    public async Task Should_PayFromMethodWallet_When_MethodIsImmediate()
+    {
+        // Arrange
+        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
+        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
+        Guid subcategoryId = SeedExpenseSubcategory();
+        _dbContext.Seed(c => c.PaymentMethods, method);
+        DbSet<Transaction> transactions = _dbContext.Seed(c => c.Transactions);
+
+        // Act
+        Result<Guid> result = await _handler.Handle(GetCommand(subcategoryId, method.Id), CancellationToken.None);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transactions.Received(1).Add(Arg.Is<Transaction>(x =>
+            x.IsPaid &&
+            x.WalletId == wallet.Id &&
+            x.PaymentDate == CategoryCommandData.Today &&
+            x.MaxPaymentDate == CategoryCommandData.Today));
+        wallet.AvailableAmount.Should().Be(new Money(75m, Currency.Usd));
+        wallet.Operations.Should().Contain(x => x.Type == WalletHistoryType.Withdrawal);
+        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
+    }
+
+    [Fact]
+    public async Task Should_LeaveExpensePending_When_MethodIsCredit()
+    {
+        // Arrange
+        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId);
+        Guid subcategoryId = SeedExpenseSubcategory();
+        _dbContext.Seed(c => c.PaymentMethods, method);
+        DbSet<Transaction> transactions = _dbContext.Seed(c => c.Transactions);
+
+        // Act
+        Result<Guid> result = await _handler.Handle(GetCommand(subcategoryId, method.Id), CancellationToken.None);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transactions.Received(1).Add(Arg.Is<Transaction>(x =>
+            x.Status == TransactionStatus.Pending &&
+            x.WalletId == null &&
+            x.MaxPaymentDate == new DateOnly(2026, 4, 5)));
+    }
+
+    [Theory]
+    [InlineData(10, "USD")]
+    [InlineData(100, "EUR")]
+    public async Task Should_SaveNothing_When_ImmediatePaymentFails(int availableAmount, string walletCurrency)
+    {
+        // Arrange
+        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId, availableAmount, walletCurrency);
+        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
+        Guid subcategoryId = SeedExpenseSubcategory();
+        _dbContext.Seed(c => c.PaymentMethods, method);
+        DbSet<Transaction> transactions = _dbContext.Seed(c => c.Transactions);
+
+        // Act
+        Result<Guid> result = await _handler.Handle(GetCommand(subcategoryId, method.Id), CancellationToken.None);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(walletCurrency == "USD" ? WalletErrors.InsufficientFunds : WalletErrors.CurrenciesNotMatch);
+        transactions.DidNotReceive().Add(Arg.Any<Transaction>());
+        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
+    }
+
+    [Fact]
+    public async Task Should_ReturnPaymentMethodNotFoundError_When_MethodBelongsToOtherUser()
+    {
+        // Arrange
+        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
+        Guid subcategoryId = SeedExpenseSubcategory();
+        _dbContext.Seed(c => c.PaymentMethods, method);
+
+        // Act
+        Result<Guid> result = await _handler.Handle(GetCommand(subcategoryId, method.Id), CancellationToken.None);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(PaymentMethodErrors.NotFound);
+    }
+
+    private static CreateExpenseTransactionCommand GetCommand(Guid subcategoryId, Guid? paymentMethodId = null) => new(
         subcategoryId,
-        Guid.NewGuid(),
+        paymentMethodId ?? Guid.NewGuid(),
         "Gasolina",
         CategoryCommandData.Today,
         "USD",
         25m,
-        null,
-        false,
         null);
 
+    private Guid SeedExpenseSubcategory()
+    {
+        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible");
+        SeedCategories(category);
+
+        return category.Subcategories.First().Id;
+    }
+
     private void SeedCategories(params Category[] categories)
     {
         _dbContext.Seed(c => c.Categories, categories);
```

- [x] Verlos fallar

```bash
dotnet test test/Aurora.Coinly.Application.UnitTests
```

No compila: `CS7036`, porque el comando aún exige `MakePayment` y `WalletId`.

- [x] Implementar

`src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionCommand.cs` (cambios):

```diff
@@ -1,4 +1,4 @@
-namespace Aurora.Coinly.Application.Transactions.CreateExpense;
+namespace Aurora.Coinly.Application.Transactions.CreateExpense;
 
 public sealed record CreateExpenseTransactionCommand(
     Guid SubcategoryId,
@@ -7,6 +7,4 @@ public sealed record CreateExpenseTransactionCommand(
     DateOnly TransactionDate,
     string CurrencyCode,
     decimal Amount,
-    string? Notes,
-    bool MakePayment,
-    Guid? WalletId) : ICommand<Guid>;
+    string? Notes) : ICommand<Guid>;
```

`src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionHandler.cs` (cambios):

```diff
@@ -1,4 +1,4 @@
-namespace Aurora.Coinly.Application.Transactions.CreateExpense;
+namespace Aurora.Coinly.Application.Transactions.CreateExpense;
 
 internal sealed class CreateExpenseTransactionHandler(
     ICoinlyDbContext dbContext,
@@ -6,20 +6,20 @@ internal sealed class CreateExpenseTransactionHandler(
     IDateTimeService dateTimeService) : ICommandHandler<CreateExpenseTransactionCommand, Guid>
 {
     public async Task<Result<Guid>> Handle(
-        CreateExpenseTransactionCommand request,
+        CreateExpenseTransactionCommand command,
         CancellationToken cancellationToken)
     {
         // Get subcategory
         Subcategory? subcategory = await dbContext
             .Subcategories
             .Include(x => x.Category)
-            .SingleOrDefaultAsync(x => x.Id == request.SubcategoryId && x.Category.UserId == userContext.UserId, cancellationToken);
+            .SingleOrDefaultAsync(x => x.Id == command.SubcategoryId && x.Category.UserId == userContext.UserId, cancellationToken);
 
         if (subcategory is null)
         {
             bool isCategory = await dbContext
                 .Categories
-                .AnyAsync(x => x.Id == request.SubcategoryId && x.UserId == userContext.UserId, cancellationToken);
+                .AnyAsync(x => x.Id == command.SubcategoryId && x.UserId == userContext.UserId, cancellationToken);
 
             return Result.Fail<Guid>(isCategory ? CategoryErrors.SubcategoryRequired : CategoryErrors.SubcategoryNotFound);
         }
@@ -32,7 +32,8 @@ internal sealed class CreateExpenseTransactionHandler(
         // Get payment method
         PaymentMethod? method = await dbContext
             .PaymentMethods
-            .SingleOrDefaultAsync(x => x.Id == request.PaymentMethodId && x.UserId == userContext.UserId, cancellationToken);
+            .Include(x => x.Wallet)
+            .SingleOrDefaultAsync(x => x.Id == command.PaymentMethodId && x.UserId == userContext.UserId, cancellationToken);
 
         if (method is null)
         {
@@ -40,15 +41,15 @@ internal sealed class CreateExpenseTransactionHandler(
         }
 
         // Create transaction
-        var result = Transaction.Create(
+        Result<Transaction> result = Transaction.Create(
             userContext.UserId,
-            request.Description,
+            command.Description,
             subcategory,
-            request.TransactionDate,
-            method.GetMaxPaymentDate(request.TransactionDate),
-            new Money(request.Amount, Currency.FromCode(request.CurrencyCode)),
+            command.TransactionDate,
+            method.GetMaxPaymentDate(command.TransactionDate),
+            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
             method,
-            request.Notes,
+            command.Notes,
             dateTimeService.UtcNow);
 
         if (!result.IsSuccessful)
@@ -56,27 +57,17 @@ internal sealed class CreateExpenseTransactionHandler(
             return Result.Fail<Guid>(result.Error);
         }
 
-        var transaction = result.Value;
+        Transaction transaction = result.Value;
 
-        // Pay transaction when requested from the command
-        if (request.MakePayment)
+        // An immediate method pays the expense from its wallet; a credit one leaves it pending
+        if (method.Type is PaymentMethodType.Immediate)
         {
-            if (request.WalletId is null)
+            if (method.Wallet is null)
             {
-                return Result.Fail<Guid>(WalletErrors.NotFound);
+                return Result.Fail<Guid>(PaymentMethodErrors.WalletRequired);
             }
 
-            Wallet? wallet = await dbContext
-                .Wallets
-                .Include(x => x.Methods)
-                .SingleOrDefaultAsync(x => x.Id == request.WalletId.Value && x.UserId == userContext.UserId, cancellationToken);
-
-            if (wallet is null)
-            {
-                return Result.Fail<Guid>(WalletErrors.NotFound);
-            }
-
-            result = transaction.Pay(wallet, request.TransactionDate, dateTimeService.UtcNow);
+            result = transaction.Pay(method.Wallet, command.TransactionDate, dateTimeService.UtcNow);
             if (!result.IsSuccessful)
             {
                 return Result.Fail<Guid>(result.Error);
```

`src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionValidator.cs` (cambios):

```diff
@@ -25,9 +25,5 @@ internal sealed class CreateExpenseTransactionValidator : AbstractValidator<Crea
             .MustBePositiveAmount();
 
         RuleFor(x => x.Notes).MaximumLength(Transaction.MaxNotesLength);
-
-        RuleFor(x => x.WalletId)
-            .NotNull()
-            .When(x => x.MakePayment);
     }
 }
```

- [x] Verlo pasar

```bash
dotnet test test/Aurora.Coinly.Application.UnitTests
```

Esperado: 76 tests en verde.

- [x] Commit: `Pay expenses according to the payment method type` con los ficheros de esta tarea y este plan (autorizado por la aprobación del plan)

### Tarea 7: respuestas propias de cada consulta

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Methods/GetById/PaymentMethodResponse.cs`
- Crear: `src/Aurora.Coinly.Application/Methods/GetList/PaymentMethodSummaryResponse.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdQuery.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListQuery.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/TransactionModel.cs`
- Borrar: `src/Aurora.Coinly.Application/Methods/PaymentMethodModel.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Methods/GetById/GetPaymentMethodByIdHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Methods/GetList/GetPaymentMethodListHandlerTests.cs`

`PaymentMethodModel` se divide en una respuesta por consulta, sin los saldos del wallet, y las transacciones muestran el tipo de su método.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Methods/GetById/GetPaymentMethodByIdHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Methods.GetById;

namespace Aurora.Coinly.Application.UnitTests.Methods.GetById;

public sealed class GetPaymentMethodByIdHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetPaymentMethodByIdHandler _handler;

    public GetPaymentMethodByIdHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _handler = new GetPaymentMethodByIdHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnMethodWithWallet_When_MethodIsImmediate()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<PaymentMethodResponse> result = await _handler.Handle(new GetPaymentMethodByIdQuery(method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Type.Should().Be(PaymentMethodType.Immediate);
        result.Value.Wallet!.WalletId.Should().Be(wallet.Id);
        result.Value.Wallet.CurrencyCode.Should().Be("USD");
        result.Value.StatementCutoffDay.Should().BeNull();
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_MethodBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<PaymentMethodResponse> result = await _handler.Handle(new GetPaymentMethodByIdQuery(method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NotFound);
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Methods/GetList/GetPaymentMethodListHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Methods.GetList;

namespace Aurora.Coinly.Application.UnitTests.Methods.GetList;

public sealed class GetPaymentMethodListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetPaymentMethodListHandler _handler;

    public GetPaymentMethodListHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _handler = new GetPaymentMethodListHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_HideArchivedMethods_When_ArchivedAreNotRequested()
    {
        // Arrange
        SeedActiveDebitAndArchivedVisa();

        // Act
        Result<IReadOnlyCollection<PaymentMethodSummaryResponse>> result = await _handler.Handle(new GetPaymentMethodListQuery(false), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        PaymentMethodSummaryResponse debit = result.Value.Should().ContainSingle().Subject;
        debit.Name.Should().Be("Débito");
        debit.Type.Should().Be(PaymentMethodType.Immediate);
        debit.Wallet!.Name.Should().Be("Banco");
    }

    [Fact]
    public async Task Should_ReturnArchivedMethods_When_ArchivedAreRequested()
    {
        // Arrange
        SeedActiveDebitAndArchivedVisa();

        // Act
        Result<IReadOnlyCollection<PaymentMethodSummaryResponse>> result = await _handler.Handle(new GetPaymentMethodListQuery(true), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Should().HaveCount(2);

        PaymentMethodSummaryResponse visa = result.Value.Single(x => x.Name == "Visa");
        visa.IsArchived.Should().BeTrue();
        visa.Wallet.Should().BeNull();
        visa.StatementCutoffDay.Should().Be(PaymentMethodCommandData.StatementCutoffDay);
        visa.SuggestedPaymentDay.Should().Be(PaymentMethodCommandData.SuggestedPaymentDay);
    }

    [Fact]
    public async Task Should_ExcludeMethodsOfOtherUsers()
    {
        // Arrange
        PaymentMethod other = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, other);

        // Act
        Result<IReadOnlyCollection<PaymentMethodSummaryResponse>> result = await _handler.Handle(new GetPaymentMethodListQuery(true), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    private void SeedActiveDebitAndArchivedVisa()
    {
        PaymentMethod debit = PaymentMethodCommandData.GetImmediateMethod(
            PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId));
        PaymentMethod visa = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId);
        visa.Archive(PaymentMethodCommandData.UtcNow);

        _dbContext.Seed(c => c.PaymentMethods, debit, visa);
    }
}
```

- [x] Verlos fallar

```bash
dotnet test test/Aurora.Coinly.Application.UnitTests
```

No compila: `CS0246` sobre `PaymentMethodResponse` y `PaymentMethodSummaryResponse`. Puede aparecer también `S8969`, que desaparece al implementar.

- [x] Implementar

`src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdHandler.cs` (contenido completo, reemplaza al actual):

```csharp
namespace Aurora.Coinly.Application.Methods.GetById;

internal sealed class GetPaymentMethodByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetPaymentMethodByIdQuery, PaymentMethodResponse>
{
    public async Task<Result<PaymentMethodResponse>> Handle(
        GetPaymentMethodByIdQuery query,
        CancellationToken cancellationToken)
    {
        // Get payment method
        PaymentMethod? paymentMethod = await dbContext
            .PaymentMethods
            .Include(x => x.Wallet)
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        if (paymentMethod is null)
        {
            return Result.Fail<PaymentMethodResponse>(PaymentMethodErrors.NotFound);
        }

        // Return payment method response
        return new PaymentMethodResponse(
            paymentMethod.Id,
            paymentMethod.Name,
            paymentMethod.Type,
            paymentMethod.IsDefault,
            ToWalletResponse(paymentMethod.Wallet),
            paymentMethod.BillingCycle?.StatementCutoffDay,
            paymentMethod.BillingCycle?.SuggestedPaymentDay,
            paymentMethod.IsArchived,
            paymentMethod.Notes);
    }

    private static PaymentMethodWalletResponse? ToWalletResponse(Wallet? wallet) => wallet is null
        ? null
        : new PaymentMethodWalletResponse(
            wallet.Id,
            wallet.Name,
            wallet.Type,
            wallet.Color,
            wallet.AvailableAmount.Currency.Code);
}
```

`src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdQuery.cs` (contenido completo, reemplaza al actual):

```csharp
namespace Aurora.Coinly.Application.Methods.GetById;

public sealed record GetPaymentMethodByIdQuery(Guid Id) : IQuery<PaymentMethodResponse>;
```

`src/Aurora.Coinly.Application/Methods/GetById/PaymentMethodResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Methods.GetById;

public sealed record PaymentMethodResponse(
    Guid PaymentMethodId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    PaymentMethodType Type,
    bool IsDefault,
    PaymentMethodWalletResponse? Wallet,
    int? StatementCutoffDay,
    int? SuggestedPaymentDay,
    bool IsArchived,
    string? Notes);

public sealed record PaymentMethodWalletResponse(
    Guid WalletId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    string Color,
    string CurrencyCode);
```

`src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs` (contenido completo, reemplaza al actual):

```csharp
namespace Aurora.Coinly.Application.Methods.GetList;

internal sealed class GetPaymentMethodListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetPaymentMethodListQuery, IReadOnlyCollection<PaymentMethodSummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<PaymentMethodSummaryResponse>>> Handle(
        GetPaymentMethodListQuery query,
        CancellationToken cancellationToken)
    {
        // Get payment methods
        IQueryable<PaymentMethod> methodsQuery = dbContext
            .PaymentMethods
            .Include(x => x.Wallet)
            .Where(x => x.UserId == userContext.UserId)
            .AsNoTracking();

        if (!query.ShowArchived)
        {
            methodsQuery = methodsQuery.Where(x => !x.IsArchived);
        }

        List<PaymentMethod> methods = await methodsQuery
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        // Return payment method summaries
        return methods.Select(ToResponse).ToList();
    }

    private static PaymentMethodSummaryResponse ToResponse(PaymentMethod paymentMethod) => new(
        paymentMethod.Id,
        paymentMethod.Name,
        paymentMethod.Type,
        paymentMethod.IsDefault,
        ToWalletResponse(paymentMethod.Wallet),
        paymentMethod.BillingCycle?.StatementCutoffDay,
        paymentMethod.BillingCycle?.SuggestedPaymentDay,
        paymentMethod.IsArchived,
        paymentMethod.Notes);

    private static PaymentMethodWalletSummaryResponse? ToWalletResponse(Wallet? wallet) => wallet is null
        ? null
        : new PaymentMethodWalletSummaryResponse(
            wallet.Id,
            wallet.Name,
            wallet.Type,
            wallet.Color,
            wallet.AvailableAmount.Currency.Code);
}
```

`src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListQuery.cs` (contenido completo, reemplaza al actual):

```csharp
namespace Aurora.Coinly.Application.Methods.GetList;

public sealed record GetPaymentMethodListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<PaymentMethodSummaryResponse>>;
```

`src/Aurora.Coinly.Application/Methods/GetList/PaymentMethodSummaryResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Methods.GetList;

public sealed record PaymentMethodSummaryResponse(
    Guid PaymentMethodId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    PaymentMethodType Type,
    bool IsDefault,
    PaymentMethodWalletSummaryResponse? Wallet,
    int? StatementCutoffDay,
    int? SuggestedPaymentDay,
    bool IsArchived,
    string? Notes);

public sealed record PaymentMethodWalletSummaryResponse(
    Guid WalletId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    string Color,
    string CurrencyCode);
```

`src/Aurora.Coinly.Application/Methods/PaymentMethodModel.cs`: borrar con `git rm`.

`src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs` (cambios):

```diff
@@ -42,7 +42,8 @@ internal sealed class GetTransactionByIdHandler(
                     ? null
                     : new TransactionPaymentMethodModel(
                         x.PaymentMethod.Id,
-                        x.PaymentMethod.Name),
+                        x.PaymentMethod.Name,
+                        x.PaymentMethod.Type),
                 x.Wallet == null
                     ? null
                     : new TransactionWalletModel(
```

`src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs` (cambios):

```diff
@@ -76,7 +76,8 @@ internal sealed class GetTransactionListHandler(
                     ? null
                     : new TransactionPaymentMethodModel(
                         x.PaymentMethod.Id,
-                        x.PaymentMethod.Name),
+                        x.PaymentMethod.Name,
+                        x.PaymentMethod.Type),
                 x.Wallet == null
                     ? null
                     : new TransactionWalletModel(
```

`src/Aurora.Coinly.Application/Transactions/TransactionModel.cs` (cambios):

```diff
@@ -35,7 +35,9 @@ public sealed record TransactionCategoryModel(
 
 public sealed record TransactionPaymentMethodModel(
     Guid PaymentMethodId,
-    string Name);
+    string Name,
+    [property: JsonConverter(typeof(JsonStringEnumConverter))]
+    PaymentMethodType Type);
 
 public sealed record TransactionWalletModel(
     Guid WalletId,
```

- [x] Verlo pasar

```bash
dotnet test test/Aurora.Coinly.Application.UnitTests
```

Esperado: 81 tests en verde.

- [x] Commit: `Return payment method type, billing days and wallet summary` con los ficheros de esta tarea y este plan (autorizado por la aprobación del plan)

### Tarea 8: eliminar un wallet comprobando sus métodos activos

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Wallets/Delete/DeleteWalletHandler.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/Process/ProcessTransactionPaymentHandlerTests.cs`

Hoy el handler no carga `Wallet.Methods`, así que la regla no se aplica. Los dobles no detectan un `Include` que falte: este cambio se comprueba en la verificación final (COI-5.4). Los tests de `ProcessTransactionPaymentHandler` son cobertura nueva de lo que ya hace la tarea 3.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Transactions/Process/ProcessTransactionPaymentHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Process;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Process;

public sealed class ProcessTransactionPaymentHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ProcessTransactionPaymentHandler _handler;

    public ProcessTransactionPaymentHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _dateTimeService.UtcNow.Returns(PaymentMethodCommandData.UtcNow);
        _handler = new ProcessTransactionPaymentHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_PayCreditExpense_When_WalletIsOwn()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        Transaction transaction = GetCreditExpense(PaymentMethodCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(GetCommand(transaction, wallet), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.IsPaid.Should().BeTrue();
        wallet.AvailableAmount.Should().Be(new Money(75m, Currency.Usd));
    }

    [Fact]
    public async Task Should_SaveNothing_When_WalletHasOtherCurrency()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId, 100m, "EUR");
        Transaction transaction = GetCreditExpense(PaymentMethodCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(GetCommand(transaction, wallet), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.CurrenciesNotMatch);
        transaction.IsPaid.Should().BeFalse();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_TransactionBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        Transaction transaction = GetCreditExpense(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(GetCommand(transaction, wallet), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotFound);
    }

    [Fact]
    public async Task Should_ReturnWalletNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.OtherUserId);
        Transaction transaction = GetCreditExpense(PaymentMethodCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(GetCommand(transaction, wallet), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        transaction.IsPaid.Should().BeFalse();
    }

    private static ProcessTransactionPaymentCommand GetCommand(Transaction transaction, Wallet wallet) =>
        new([transaction.Id], wallet.Id, PaymentMethodCommandData.Today);

    private static Transaction GetCreditExpense(Guid userId) => Transaction.Create(
        userId,
        "Gasolina",
        CategoryCommandData.GetCategory(userId, "Transporte", TransactionType.Expense, "Combustible").Subcategories.First(),
        PaymentMethodCommandData.Today,
        new DateOnly(2026, 4, 5),
        new Money(25m, Currency.Usd),
        PaymentMethodCommandData.GetCreditMethod(userId),
        null,
        PaymentMethodCommandData.UtcNow).Value;
}
```

- [x] Ejecutarlos

```bash
dotnet test test/Aurora.Coinly.Application.UnitTests --filter-class "Aurora.Coinly.Application.UnitTests.Transactions.Process.ProcessTransactionPaymentHandlerTests"
```

**No fallan:** los 4 pasan ya, porque el handler no cambia y la comprobación de moneda llegó con la tarea 3. Si alguno falla, para.

- [x] Implementar

`src/Aurora.Coinly.Application/Wallets/Delete/DeleteWalletHandler.cs` (cambios):

```diff
@@ -6,20 +6,21 @@ internal sealed class DeleteWalletHandler(
     IDateTimeService dateTimeService) : ICommandHandler<DeleteWalletCommand>
 {
     public async Task<Result> Handle(
-        DeleteWalletCommand request,
+        DeleteWalletCommand command,
         CancellationToken cancellationToken)
     {
         // Get wallet
         Wallet? wallet = await dbContext
             .Wallets
-            .SingleOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);
+            .Include(x => x.Methods)
+            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);
 
         if (wallet is null)
         {
             return Result.Fail(WalletErrors.NotFound);
         }
 
-        // Update wallet
+        // Delete wallet
         var result = wallet.Delete(dateTimeService.UtcNow);
 
         if (!result.IsSuccessful)
```

- [x] Verlo pasar

```bash
dotnet test test/Aurora.Coinly.Application.UnitTests
```

Esperado: 85 tests en verde.

- [x] Commit: `Check active payment methods before deleting a wallet` con los ficheros de esta tarea y este plan (autorizado por la aprobación del plan)

### Tarea 9: mapear el tipo y los días en EF Core

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/PaymentMethodConfiguration.cs`

`BillingCycle` es opcional: EF Core lo lee como `null` cuando sus dos columnas son `null`. Las dos propiedades se mapean de forma explícita para conservar los nombres de columna actuales. No hay tests de Infrastructure: lo comprueban la migración (tarea 11) y la verificación final.

- [x] Implementar

`src/Aurora.Coinly.Infrastructure/Configurations/PaymentMethodConfiguration.cs` (cambios):

```diff
@@ -1,4 +1,4 @@
-using Aurora.Coinly.Domain.Methods;
+using Aurora.Coinly.Domain.Methods;
 
 namespace Aurora.Coinly.Infrastructure.Configurations;
 
@@ -12,12 +12,23 @@ internal sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<Paym
 
         builder.Property(x => x.Name).HasMaxLength(PaymentMethod.MaxNameLength);
 
+        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);
+
+        // Optional: only credit methods have it. EF reads it as null when its columns are null
+        builder.OwnsOne(x => x.BillingCycle, y =>
+        {
+            y.Property(x => x.StatementCutoffDay).HasColumnName("statement_cutoff_day");
+            y.Property(x => x.SuggestedPaymentDay).HasColumnName("suggested_payment_day");
+        });
+
         builder.Property(x => x.Notes).HasMaxLength(PaymentMethod.MaxNotesLength);
 
         builder
             .HasOne(x => x.Wallet)
             .WithMany(x => x.Methods)
             .HasForeignKey(x => x.WalletId)
-            .IsRequired();
+            .IsRequired(false);
+
+        builder.HasIndex(x => x.UserId);
     }
-}
+}
```

- [x] Verlo pasar

```bash
dotnet build src/Aurora.Coinly.Infrastructure
```

Esperado: 0 errores y 0 avisos.

- [x] Commit: `Map payment method type and billing cycle` con los ficheros de esta tarea y este plan (autorizado por la aprobación del plan)

### Tarea 10: endpoints de métodos de pago y de gastos

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Api/Endpoints/Methods/ArchivePaymentMethod.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Methods/ReactivatePaymentMethod.cs`
- Modificar: `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Methods/CreatePaymentMethod.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Methods/GetPaymentMethodById.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Methods/GetPaymentMethods.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Methods/SetDefaultPaymentMethod.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Methods/UpdatePaymentMethod.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/CreateExpenseTransaction.cs`
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Methods/DeletePaymentMethod.cs`

Desde aquí la solución completa vuelve a compilar. `DELETE methods/{id}` desaparece y el cuerpo de `reactivate` es opcional.

- [x] Implementar

`src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (cambios):

```diff
@@ -3,6 +3,9 @@
 @categoryId = <id de una categoría de gasto>
 @subcategoryId = <id de una subcategoría de esa categoría>
 @targetCategoryId = <id de otra categoría de gasto>
+@walletId = <id de un wallet>
+@methodId = <id de un método de pago>
+@transactionId = <id de una transacción>
 
 ### Login
 POST {{host}}/auth/login
@@ -102,6 +105,112 @@ Authorization: Bearer {{token}}
 GET {{host}}/transactions?from=2026-12-01&to=2026-12-31&sid={{subcategoryId}}
 Authorization: Bearer {{token}}
 
+### Create an immediate payment method
+POST {{host}}/methods
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "name": "Débito",
+  "isDefault": true,
+  "type": "Immediate",
+  "walletId": "{{walletId}}",
+  "statementCutoffDay": null,
+  "suggestedPaymentDay": null,
+  "notes": null
+}
+
+### Create a credit payment method
+POST {{host}}/methods
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "name": "Visa",
+  "isDefault": false,
+  "type": "Credit",
+  "walletId": null,
+  "statementCutoffDay": 20,
+  "suggestedPaymentDay": 5,
+  "notes": null
+}
+
+### List active payment methods
+GET {{host}}/methods
+Authorization: Bearer {{token}}
+
+### List payment methods, archived included
+GET {{host}}/methods?archived=true
+Authorization: Bearer {{token}}
+
+### Get a payment method
+GET {{host}}/methods/{{methodId}}
+Authorization: Bearer {{token}}
+
+### Update a credit payment method
+PUT {{host}}/methods/{{methodId}}
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "name": "Visa Oro",
+  "walletId": null,
+  "statementCutoffDay": 10,
+  "suggestedPaymentDay": 25,
+  "notes": null
+}
+
+### Set the default payment method
+PUT {{host}}/methods/{{methodId}}/default
+Authorization: Bearer {{token}}
+
+### Archive a payment method
+PUT {{host}}/methods/{{methodId}}/archive
+Authorization: Bearer {{token}}
+
+### Reactivate a payment method
+PUT {{host}}/methods/{{methodId}}/reactivate
+Authorization: Bearer {{token}}
+
+### Reactivate a payment method with another wallet
+PUT {{host}}/methods/{{methodId}}/reactivate
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "walletId": "{{walletId}}"
+}
+
+### Record an expense (paid at once or left pending, depending on the method)
+POST {{host}}/transactions/expense
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "subcategoryId": "{{subcategoryId}}",
+  "paymentMethodId": "{{methodId}}",
+  "description": "Gasolina",
+  "transactionDate": "2026-12-10",
+  "currencyCode": "USD",
+  "amount": 30,
+  "notes": null
+}
+
+### Pay a credit expense
+PUT {{host}}/transactions/pay
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "transactionIds": ["{{transactionId}}"],
+  "walletId": "{{walletId}}",
+  "paymentDate": "2026-12-20"
+}
+
+### Undo a payment (400 for an immediate expense)
+PUT {{host}}/transactions/{{transactionId}}/undopayment
+Authorization: Bearer {{token}}
+
 ### Dashboard
 GET {{host}}/dashboard
 Authorization: Bearer {{token}}
```

`src/Aurora.Coinly.Api/Endpoints/Methods/ArchivePaymentMethod.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Methods.Archive;

namespace Aurora.Coinly.Api.Endpoints.Methods;

public sealed class ArchivePaymentMethod : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "methods/{id}/archive",
            async (
                Guid id,
                ICommandHandler<ArchivePaymentMethodCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ArchivePaymentMethodCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ArchivePaymentMethod")
            .WithTags(EndpointTags.PaymentMethods)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/Methods/CreatePaymentMethod.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 using Aurora.Coinly.Application.Methods.Create;
+using Aurora.Coinly.Domain.Methods;
 
 namespace Aurora.Coinly.Api.Endpoints.Methods;
 
@@ -16,12 +17,10 @@ public sealed class CreatePaymentMethod : IBaseEndpoint
                 var command = new CreatePaymentMethodCommand(
                     request.Name,
                     request.IsDefault,
-                    request.AllowRecurring,
-                    request.AutoMarkAsPaid,
-                    request.RelatedWalletId,
-                    request.MaxDaysToReverse,
-                    request.SuggestedPaymentDay,
+                    request.Type,
+                    request.WalletId,
                     request.StatementCutoffDay,
+                    request.SuggestedPaymentDay,
                     request.Notes);
 
                 Result<Guid> result = await handler.Handle(command, cancellationToken);
@@ -35,17 +34,17 @@ public sealed class CreatePaymentMethod : IBaseEndpoint
             .WithTags(EndpointTags.PaymentMethods)
             .Produces<Guid>(StatusCodes.Status201Created)
             .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
+            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 
     internal sealed record CreatePaymentMethodRequest(
         string Name,
         bool IsDefault,
-        bool AllowRecurring,
-        bool AutoMarkAsPaid,
-        Guid RelatedWalletId,
-        int MaxDaysToReverse,
-        int? SuggestedPaymentDay,
+        [property: JsonConverter(typeof(JsonStringEnumConverter))]
+        PaymentMethodType? Type,
+        Guid? WalletId,
         int? StatementCutoffDay,
+        int? SuggestedPaymentDay,
         string? Notes);
 }
```

`src/Aurora.Coinly.Api/Endpoints/Methods/DeletePaymentMethod.cs`: borrar con `git rm`.

`src/Aurora.Coinly.Api/Endpoints/Methods/GetPaymentMethodById.cs` (cambios):

```diff
@@ -1,5 +1,4 @@
-using Aurora.Coinly.Application.Methods;
-using Aurora.Coinly.Application.Methods.GetById;
+using Aurora.Coinly.Application.Methods.GetById;
 
 namespace Aurora.Coinly.Api.Endpoints.Methods;
 
@@ -11,20 +10,20 @@ public sealed class GetPaymentMethodById : IBaseEndpoint
             "methods/{id}",
             async (
                 Guid id,
-                IQueryHandler<GetPaymentMethodByIdQuery, PaymentMethodModel> handler,
+                IQueryHandler<GetPaymentMethodByIdQuery, PaymentMethodResponse> handler,
                 CancellationToken cancellationToken) =>
             {
                 var query = new GetPaymentMethodByIdQuery(id);
 
-                Result<PaymentMethodModel> result = await handler.Handle(query, cancellationToken);
+                Result<PaymentMethodResponse> result = await handler.Handle(query, cancellationToken);
 
                 return result.Match(Results.Ok, ApiResponses.Problem);
             })
             .RequireAuthorization()
             .WithName("GetPaymentMethodById")
             .WithTags(EndpointTags.PaymentMethods)
-            .Produces<PaymentMethodModel>(StatusCodes.Status200OK)
-            .Produces<ProblemDetails>(StatusCodes.Status204NoContent)
+            .Produces<PaymentMethodResponse>(StatusCodes.Status200OK)
+            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 }
```

`src/Aurora.Coinly.Api/Endpoints/Methods/GetPaymentMethods.cs` (cambios):

```diff
@@ -1,5 +1,4 @@
-using Aurora.Coinly.Application.Methods;
-using Aurora.Coinly.Application.Methods.GetList;
+using Aurora.Coinly.Application.Methods.GetList;
 
 namespace Aurora.Coinly.Api.Endpoints.Methods;
 
@@ -10,20 +9,20 @@ public sealed class GetPaymentMethods : IBaseEndpoint
         app.MapGet(
             "methods",
             async (
-                [FromQuery(Name = "deleted")] bool showDeleted,
-                IQueryHandler<GetPaymentMethodListQuery, IReadOnlyCollection<PaymentMethodModel>> handler,
-                CancellationToken cancellationToken) =>
+                IQueryHandler<GetPaymentMethodListQuery, IReadOnlyCollection<PaymentMethodSummaryResponse>> handler,
+                CancellationToken cancellationToken,
+                [FromQuery(Name = "archived")] bool showArchived = false) =>
             {
-                var query = new GetPaymentMethodListQuery(showDeleted);
+                var query = new GetPaymentMethodListQuery(showArchived);
 
-                Result<IReadOnlyCollection<PaymentMethodModel>> result = await handler.Handle(query, cancellationToken);
+                Result<IReadOnlyCollection<PaymentMethodSummaryResponse>> result = await handler.Handle(query, cancellationToken);
 
                 return result.Match(Results.Ok, ApiResponses.Problem);
             })
             .RequireAuthorization()
             .WithName("GetPaymentMethods")
             .WithTags(EndpointTags.PaymentMethods)
-            .Produces<IReadOnlyCollection<PaymentMethodModel>>(StatusCodes.Status200OK)
+            .Produces<IReadOnlyCollection<PaymentMethodSummaryResponse>>(StatusCodes.Status200OK)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 }
```

`src/Aurora.Coinly.Api/Endpoints/Methods/ReactivatePaymentMethod.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Methods.Reactivate;

namespace Aurora.Coinly.Api.Endpoints.Methods;

public sealed class ReactivatePaymentMethod : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "methods/{id}/reactivate",
            async (
                Guid id,
                [FromBody] ReactivatePaymentMethodRequest? request,
                ICommandHandler<ReactivatePaymentMethodCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ReactivatePaymentMethodCommand(id, request?.WalletId);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ReactivatePaymentMethod")
            .WithTags(EndpointTags.PaymentMethods)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    // The body is optional: it is only needed to give the method another wallet
    internal sealed record ReactivatePaymentMethodRequest(Guid? WalletId);
}
```

`src/Aurora.Coinly.Api/Endpoints/Methods/SetDefaultPaymentMethod.cs` (cambios):

```diff
@@ -26,6 +26,7 @@ public sealed class SetDefaultPaymentMethod : IBaseEndpoint
             .WithTags(EndpointTags.PaymentMethods)
             .Produces(StatusCodes.Status202Accepted)
             .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
+            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 }
```

`src/Aurora.Coinly.Api/Endpoints/Methods/UpdatePaymentMethod.cs` (cambios):

```diff
@@ -17,12 +17,9 @@ public sealed class UpdatePaymentMethod : IBaseEndpoint
                 var command = new UpdatePaymentMethodCommand(
                     id,
                     request.Name,
-                    request.AllowRecurring,
-                    request.AutoMarkAsPaid,
-                    request.RelatedWalletId,
-                    request.MaxDaysToReverse,
-                    request.SuggestedPaymentDay,
+                    request.WalletId,
                     request.StatementCutoffDay,
+                    request.SuggestedPaymentDay,
                     request.Notes);
 
                 Result result = await handler.Handle(command, cancellationToken);
@@ -36,16 +33,14 @@ public sealed class UpdatePaymentMethod : IBaseEndpoint
             .WithTags(EndpointTags.PaymentMethods)
             .Produces(StatusCodes.Status202Accepted)
             .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
+            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 
     internal sealed record UpdatePaymentMethodRequest(
         string Name,
-        bool AllowRecurring,
-        bool AutoMarkAsPaid,
-        Guid RelatedWalletId,
-        int MaxDaysToReverse,
-        int? SuggestedPaymentDay,
+        Guid? WalletId,
         int? StatementCutoffDay,
+        int? SuggestedPaymentDay,
         string? Notes);
 }
```

`src/Aurora.Coinly.Api/Endpoints/Transactions/CreateExpenseTransaction.cs` (cambios):

```diff
@@ -20,9 +20,7 @@ public sealed class CreateExpenseTransaction : IBaseEndpoint
                     request.TransactionDate,
                     request.CurrencyCode,
                     request.Amount,
-                    request.Notes,
-                    request.MakePayment,
-                    request.WalletId);
+                    request.Notes);
 
                 Result<Guid> result = await handler.Handle(command, cancellationToken);
 
@@ -46,7 +44,5 @@ public sealed class CreateExpenseTransaction : IBaseEndpoint
         DateOnly TransactionDate,
         string CurrencyCode,
         decimal Amount,
-        string? Notes,
-        bool MakePayment,
-        Guid? WalletId);
+        string? Notes);
 }
```

- [x] Verlo pasar

```bash
dotnet test "Aurora Coinly.slnx"
```

Esperado: 397 tests en verde, incluidos los de arquitectura, que comprueban por primera vez los tipos nuevos de las tareas 4 a 8.

- [x] Commit: `Expose payment method types and archiving in the API` con los ficheros de esta tarea y este plan (autorizado por la aprobación del plan)

### Tarea 11: migración `RedesignPaymentMethods`

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignPaymentMethods.Designer.cs`
- Crear: `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignPaymentMethods.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs`

Solo cambia el esquema, sin SQL de conversión: las filas que ya existan quedan como `Immediate`, válidas porque todas tienen wallet. Staging la aplica al arrancar.

- [x] Generar la migración

```bash
dotnet ef migrations add RedesignPaymentMethods --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --output-dir Database/Migrations
```

EF Core avisa de una posible pérdida de datos: es lo esperado, porque se quitan tres columnas.

- [x] Hacer los dos ajustes a mano en `<fecha>_RedesignPaymentMethods.cs` (el `Designer` y el snapshot no se tocan)

1. En `Up`, el valor inicial de `type`. EF propone una cadena vacía, que no es un `PaymentMethodType` y rompería la lectura de las filas existentes:

```diff
                 maxLength: 40,
                 nullable: false,
-                defaultValue: "");
+                defaultValue: "Immediate");
```

2. En `Down`, el valor por defecto de `wallet_id`. EF propone un `Guid` de ceros, que rompe el build (Sonar S4581) y apuntaría a un wallet inexistente:

```diff
                 type: "uuid",
                 nullable: false,
-                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                 oldClrType: typeof(Guid),
```

- [x] Comparar con el resultado esperado. `is_deleted` y `deleted_on_utc` deben ser `RenameColumn`, no borrar y crear, o se perdería qué métodos estaban eliminados

```csharp
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aurora.Coinly.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class RedesignPaymentMethods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_payment_methods_wallets_wallet_id",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "allow_recurring",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "auto_mark_as_paid",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "max_days_to_reverse",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.RenameColumn(
                name: "is_deleted",
                schema: "coinly",
                table: "payment_methods",
                newName: "is_archived");

            migrationBuilder.RenameColumn(
                name: "deleted_on_utc",
                schema: "coinly",
                table: "payment_methods",
                newName: "archived_on_utc");

            migrationBuilder.AlterColumn<Guid>(
                name: "wallet_id",
                schema: "coinly",
                table: "payment_methods",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "type",
                schema: "coinly",
                table: "payment_methods",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Immediate");

            migrationBuilder.CreateIndex(
                name: "ix_payment_methods_user_id",
                schema: "coinly",
                table: "payment_methods",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_payment_methods_wallets_wallet_id",
                schema: "coinly",
                table: "payment_methods",
                column: "wallet_id",
                principalSchema: "coinly",
                principalTable: "wallets",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_payment_methods_wallets_wallet_id",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "ix_payment_methods_user_id",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "type",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.RenameColumn(
                name: "is_archived",
                schema: "coinly",
                table: "payment_methods",
                newName: "is_deleted");

            migrationBuilder.RenameColumn(
                name: "archived_on_utc",
                schema: "coinly",
                table: "payment_methods",
                newName: "deleted_on_utc");

            migrationBuilder.AlterColumn<Guid>(
                name: "wallet_id",
                schema: "coinly",
                table: "payment_methods",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "allow_recurring",
                schema: "coinly",
                table: "payment_methods",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "auto_mark_as_paid",
                schema: "coinly",
                table: "payment_methods",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "max_days_to_reverse",
                schema: "coinly",
                table: "payment_methods",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddForeignKey(
                name: "fk_payment_methods_wallets_wallet_id",
                schema: "coinly",
                table: "payment_methods",
                column: "wallet_id",
                principalSchema: "coinly",
                principalTable: "wallets",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
```

- [x] Comprobar

```bash
dotnet test "Aurora Coinly.slnx"
dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api
```

Esperado: 397 tests en verde y `No changes have been made to the model since the last migration.`

- [x] Commit: `Add RedesignPaymentMethods migration` con la migración, su `Designer`, el snapshot y este plan (autorizado por la aprobación del plan)

### Tarea 12: documentar el tipo y el archivado

**Skill:** —

**Ficheros:**
- Modificar: `.claude/rules/domain-model.md`
- Modificar: `.claude/rules/startup-and-migrations.md`
- Modificar: `.claude/skills/domain-entity/references/aggregate-root.md`
- Modificar: `CLAUDE.md`
- Modificar: `README.md`

Solo documentación.

- [x] Actualizar los documentos

`.claude/rules/domain-model.md` (cambios):

```diff
@@ -8,7 +8,7 @@ paths:
 
 ## Enums live in their owning aggregate folder
 
-Place enum types in `src/Aurora.Coinly.Domain/{Aggregate}/` next to the entity that owns them (`WalletType`, `WalletHistoryType`, `TransactionStatus`, `BudgetFrequency`), never in `Shared/`. `Shared/` is only for cross-aggregate value objects (`Money`, `Currency`, `Color`, `DateRange`).
+Place enum types in `src/Aurora.Coinly.Domain/{Aggregate}/` next to the entity that owns them (`WalletType`, `WalletHistoryType`, `TransactionStatus`, `BudgetFrequency`, `PaymentMethodType`), never in `Shared/`. `Shared/` is only for cross-aggregate value objects (`Money`, `Currency`, `Color`, `DateRange`).
 
 Enums are persisted as strings (`HasConversion<string>().HasMaxLength(40)`), so renaming a member is a data migration, and reordering is free. Adding a member needs no migration.
 
@@ -29,10 +29,18 @@ Enums are persisted as strings (`HasConversion<string>().HasMaxLength(40)`), so
 
 ## Soft delete
 
-Wallets and payment methods are soft-deleted (`IsDeleted`, `DeletedOnUtc`, a `Delete(DateTime)` method that fails with `{Entity}Errors.IsDeleted` when repeated). Lists hide deleted rows unless the query asks for them (`ShowDeleted`). Other mutators refuse to act on a deleted entity with the same error. Transactions are not deleted but move to `TransactionStatus.Removed`.
+Wallets are soft-deleted (`IsDeleted`, `DeletedOnUtc`, a `Delete(DateTime)` method that fails with `{Entity}Errors.IsDeleted` when repeated). Lists hide deleted rows unless the query asks for them (`ShowDeleted`). Other mutators refuse to act on a deleted entity with the same error. Transactions are not deleted but move to `TransactionStatus.Removed`.
 
 Categories are archived instead (`IsArchived`, `ArchivedOnUtc`, `Archive`/`Reactivate`), and so are their subcategories (`ArchiveSubcategory`/`ReactivateSubcategory`). A subcategory is unavailable when it or its category is archived (`Subcategory.IsAvailable`): archiving a category writes nothing to its subcategories, so reactivating it brings back exactly the ones not archived on their own. Transactions keep pointing to archived subcategories; only new transactions are refused.
 
+Payment methods are archived too (`IsArchived`, `ArchivedOnUtc`, `Archive`/`Reactivate`). Archiving removes the default mark, and reactivating doesn't restore it. An archived method can't be edited, set as default or used in a new expense, but the pending expenses that point to it can still be paid. A wallet can't be deleted while a non-archived method uses it, so `DeleteWalletHandler` must load `Wallet.Methods`.
+
+## Payment method types
+
+- `PaymentMethodType` says when the money leaves, and it can't change after creation. An `Immediate` method requires a wallet and has no billing cycle; a `Credit` one requires a `BillingCycle` and has no wallet. `PaymentMethod` checks these combinations; the validators only check formats and ranges.
+- `CreateExpenseTransactionHandler` pays an `Immediate` expense from the method's wallet in the same save, and leaves a `Credit` one pending. The client doesn't say whether an expense is paid. Undoing the payment of an `Immediate` expense is refused (`TransactionErrors.ImmediatePaymentNotReversible`).
+- `BillingCycle.GetMaxPaymentDate` calculates the max payment date of a credit expense: both days move to the last day of a shorter month, and a purchase on the cutoff day belongs to the next period.
+
 ## Wallet balances
 
 A wallet holds two balances, `AvailableAmount` and `SavingsAmount`; `TotalAmount` is computed (and `Ignore`d by EF). Every balance change goes through a `Wallet` method that also appends a `WalletHistory` operation, so the history explains the balance. Never change a balance without its history entry.
```

`.claude/rules/startup-and-migrations.md` (cambios):

```diff
@@ -16,7 +16,7 @@ paths:
 - `Program.cs` calls `ApplyMigrationsAsync` (`Api/Extensions/MigrationServiceExtensions.cs`) only when the environment is Development or Staging. **Production does not migrate on startup**: a release with a migration needs it applied by hand (`dotnet ef database update`, or a generated script) before or with the deploy.
 - Because Staging migrates on startup, a broken migration takes the staging deploy down on its first request. Review migrations with the `code-reviewer` agent before merging into `staging`.
 - Migrations live in `Infrastructure/Database/Migrations/` (pass `--output-dir Database/Migrations`). The history table is `coinly.__EFMigrationsHistory`.
-- Migrations so far: `InitialMigration`, `IncreaseColorMaxLength`, `IncreaseEmailMaxLength`, `ReworkUsersAggregate` and `RedesignCategories`. `ReworkUsersAggregate` deletes every row of `user_tokens` (their raw tokens can't become hashes), so everyone logs in again after it runs. `RedesignCategories` is hand-edited with SQL: it creates a "General" subcategory per existing category and points every transaction to it, so staging keeps its data. Don't edit an applied migration; add a new one.
+- Migrations so far: `InitialMigration`, `IncreaseColorMaxLength`, `IncreaseEmailMaxLength`, `ReworkUsersAggregate`, `RedesignCategories` and `RedesignPaymentMethods`. `ReworkUsersAggregate` deletes every row of `user_tokens` (their raw tokens can't become hashes), so everyone logs in again after it runs. `RedesignCategories` is hand-edited with SQL: it creates a "General" subcategory per existing category and points every transaction to it, so staging keeps its data. `RedesignPaymentMethods` only changes the schema: existing payment methods become `Immediate`, through a hand-set default value, and its `Down` fails if there is any credit method, because `wallet_id` becomes required again. Don't edit an applied migration; add a new one.
 - Generated migrations are committed as scaffolded. The `[**/Migrations/*.cs]` section at the end of `.editorconfig` turns off IDE0161 (block-scoped namespace) and CA1861 (constant arrays in `InsertData` and composite indexes) for them, so don't hand-edit a new migration to satisfy the analyzers.
 
 ## Configuration
```

`.claude/skills/domain-entity/references/aggregate-root.md` (cambios):

```diff
@@ -180,7 +180,7 @@ public sealed class {Entity} : BaseEntity
 
 ### Existing entities
 
-`User`, `UserToken`, `Category` and `Subcategory` follow this shape. `Wallet`, `Budget`, `Transaction`, `PaymentMethod`, `MonthlySummary` and their children still build through the parameterless constructor with an object initializer. Move one to this shape when you change its factory, not in an unrelated change.
+`User`, `UserToken`, `Category`, `Subcategory` and `PaymentMethod` follow this shape. `Wallet`, `Budget`, `Transaction`, `MonthlySummary` and their children still build through the parameterless constructor with an object initializer. Move one to this shape when you change its factory, not in an unrelated change.
 
 ## Child entity
 
```

`CLAUDE.md` (cambios):

```diff
@@ -58,7 +58,7 @@ Handlers return `Result` / `Result<T>` (Domain `Abstractions/Result.cs`) instead
 ### Domain model
 
 - Entities inherit `BaseEntity` (Guid `Id`, domain event list), are `sealed`, have a private parameterless ctor (for EF), and are constructed only through a `public static Create(...)` factory. Behavior lives on the entity and returns `Result`.
-- Value objects are `sealed record`s that implement the marker `IValueObject`: `Money`, `Currency`, `Color`, `DateRange` in `Domain/Shared`, `Icon` in `Domain/Categories`, and `Email` and `Password` in `Domain/Users`.
+- Value objects are `sealed record`s that implement the marker `IValueObject`: `Money`, `Currency`, `Color`, `DateRange` in `Domain/Shared`, `Icon` in `Domain/Categories`, `BillingCycle` in `Domain/Methods`, and `Email` and `Password` in `Domain/Users`.
 - Domain events derive from `DomainEvent`, are `sealed`, and end with `Event` (e.g. `WalletSavingsUpdatedEvent`, defined in `XxxDomainEvents.cs`; `Users` keeps one file per event in `Users/Events/`).
 - `BudgetPeriodService` is a domain service registered in Application DI.
 
```

`README.md` (cambios):

```diff
@@ -68,10 +68,10 @@ The current version is **1.0.0**.
 ### Transactions
 
 - **Income** (`POST /aurora/coinly/transactions/income`): Record income with a category and a wallet. It is paid into the wallet when created.
-- **Expense** (`POST /aurora/coinly/transactions/expense`): Record expenses with a category and a payment method, which determines the max payment date. It can be paid from a wallet when created.
+- **Expense** (`POST /aurora/coinly/transactions/expense`): Record expenses with a category and a payment method, whose type decides the rest: an immediate method pays it at once from its wallet, and a credit method leaves it pending with its max payment date.
 - **Statuses**: Pending, Paid, Removed.
 - **Pay transactions** (`PUT /aurora/coinly/transactions/pay`): Pay one or more transactions from a wallet.
-- **Undo payment** (`PUT /aurora/coinly/transactions/{id}/undopayment`): Return a paid transaction to Pending.
+- **Undo payment** (`PUT /aurora/coinly/transactions/{id}/undopayment`): Return a paid transaction to Pending. Not available for expenses paid with an immediate method.
 - **Remove** (`DELETE /aurora/coinly/transactions/{id}`): Mark a pending transaction as Removed.
 - **Filtered listing**: By date range, status, category, payment method, and date type (transaction or payment).
 - **Automatic monthly summary**: Paid income and expenses automatically update monthly totals (MonthlySummary).
@@ -92,9 +92,10 @@ The current version is **1.0.0**.
 
 ### Payment Methods
 
-- **Payment method CRUD**: Create, list, get by ID, update, and delete.
+- **Payment method management**: Create, list, get by ID, update, archive, and reactivate.
+- **Payment method type**: Immediate (linked to a wallet, the expense is paid when recorded) or Credit (no wallet, with a statement cutoff day and a payment day).
 - **Default method**: Endpoint to set a method as default (`PUT /aurora/coinly/methods/{id}/default`).
-- Used in expenses, and linked to a wallet.
+- Archived methods are kept in past expenses but can't be used in new ones.
 
 ### Dashboard and Insights
 
```

- [x] Comprobar que todo sigue en verde

```bash
dotnet test "Aurora Coinly.slnx"
```

Esperado: 397 tests en verde.

- [x] Commit: `Document payment method types and archiving` con los ficheros de esta tarea y este plan (autorizado por la aprobación del plan)

## Verificación final

- [x] `dotnet test "Aurora Coinly.slnx"` sale con 0.
- [x] `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` no informa cambios.
- [x] Agente `code-reviewer` con la lista de ficheros de este plan, el spec y lo que queda fuera de alcance (anular gastos de contado, el error de "deshacer pago" en crédito e ingresos, cuotas, multimoneda y concurrencia en `Wallet`).
- [x] Migración, sobre una base **desechable** en la versión `RedesignCategories` con dos métodos, uno de ellos con `is_deleted = true`:
  - `dotnet ef database update` → los dos quedan con `type = 'Immediate'`, y el eliminado con `is_archived = true` y su `archived_on_utc`:

    ```sql
    SELECT name, type, wallet_id, is_archived, archived_on_utc FROM coinly.payment_methods;
    ```

  - `dotnet ef database update RedesignCategories` revierte sin error mientras no haya métodos de crédito. Vuelve a aplicarla después.
- [ ] Verificación manual con `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`, la API en marcha y el token de `auth/login`. Los efectos en el resumen y el presupuesto llegan cuando corre `ProcessOutboxJob` (`Outbox:IntervalInSeconds`, 60 s en desarrollo):
  - **COI-5.1 y COI-5.2:** crear "Débito" (`Immediate`, con wallet) y "Visa" (`Credit`, 20 y 5) → 201, y `GET methods` los muestra con su tipo. Contado sin wallet → 400 `PaymentMethod.WalletRequired`; contado con días → 400 `PaymentMethod.BillingCycleNotAllowed`; crédito con wallet → 400 `PaymentMethod.WalletNotAllowed`; crédito sin días → 400 `PaymentMethod.BillingCycleRequired`; un solo día, o un día 32 → 400 de validación.
  - **COI-5.3:** editar el nombre y los días de "Visa" → 202, y `GET methods/{id}` devuelve los nuevos.
  - **COI-5.4:** `DELETE wallets/{id}` del wallet de "Débito" → 400 `Wallet.HasActivePaymentMethods`. Con "Débito" archivado o con otro wallet → 202. Ningún test unitario cubre el `Include`: no te saltes este paso.
  - **COI-5.5 y COI-6.5:** con el token de otro usuario, `GET`, `PUT`, `archive` y `reactivate` sobre "Visa" → 404. Crear o reactivar un método con un wallet ajeno → 404 `Wallet.NotFound`.
  - **COI-6.1:** archivar "Visa" → desaparece de `GET methods` y aparece en `GET methods?archived=true`. Registrar un gasto con ella, editarla, marcarla como predeterminada o archivarla otra vez → 400 `PaymentMethod.IsArchived`.
  - **COI-6.2:** con "Visa" archivada, un gasto pendiente suyo sigue mostrándola y se puede pagar → 202.
  - **COI-6.3:** archivar el método predeterminado le quita la marca, y reactivarlo no se la devuelve.
  - **COI-6.4:** `PUT methods/{id}/reactivate` sin cuerpo → 202. Si es de contado y su wallet se eliminó → 400 `Wallet.IsDeleted`; con `{ "walletId": "<otro>" }` → 202.
  - **COI-7.1:** gasto de 30 USD con "Débito" y 100 USD en el wallet → 201, `Paid`, con 70 USD disponibles y el retiro en `GET wallets/{id}/history`. `PUT transactions/{id}/undopayment` → 400 `Transaction.ImmediatePaymentNotReversible`.
  - **COI-7.2 y COI-7.3:** gasto mayor que el saldo → 400 `Wallet.InsufficientFunds`; en otra moneda → 400 `Wallet.CurrenciesNotMatch`. En ambos casos el saldo no cambia y no aparece ningún gasto. Con un wallet que permite saldo negativo → 201 y saldo negativo.
  - **COI-7.5 y COI-8.5:** registrar un gasto con un método ajeno, usando una subcategoría propia → 404 `PaymentMethod.NotFound`. Pagar un gasto ajeno, o el propio desde un wallet ajeno → 404.
  - **COI-8.1 y COI-8.2:** gastos con "Visa" (20 y 5) del 10 y del 20 de marzo → `Pending`, con fecha máxima 5 de abril y 5 de mayo. Con corte 15 y pago 31, un gasto del 10 de abril → 30 de abril.
  - **COI-8.3:** pagar un gasto a crédito desde un wallet en otra moneda → 400 y sigue `Pending`; desde uno válido → 202, `Paid`, y el saldo baja.
  - **COI-7.4 y COI-8.4:** el gasto de contado cuenta en el resumen y el presupuesto de su fecha. El de crédito no cuenta mientras está pendiente y, una vez pagado, cuenta en la fecha de pago:

    ```sql
    SELECT year, month, total_expense FROM coinly.monthly_summaries ORDER BY year, month;
    SELECT count(*) FROM coinly.budget_transactions;
    SELECT type, is_processed, error FROM coinly.outbox_messages ORDER BY occurred_on_utc DESC;
    ```

    `error` queda vacío cuando el evento se procesó bien.
