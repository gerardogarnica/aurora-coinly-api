# Reingeniería de transacciones — Plan de implementación

**Fecha:** 2026-12-25
**Estado:** Implementado
**Tickets:** COI-13, COI-14, COI-15, COI-16, COI-17, COI-18
**Rama:** `feature/transaction-redesign` · **PR:** #16
**Spec:** `docs/features/2026-004-transaction-redesign/transaction-redesign.design.md`

**Objetivo:** planificar, confirmar, corregir, anular y deshacer el pago de una transacción sin que se descuadren los saldos, el resumen mensual ni los presupuestos.

**Arquitectura:** `Transaction` concentra las reglas de cada estado (`Planned`, `Pending`, `Paid`, `Voided`), y el dinero vuelve con `Wallet.Revert`, que añade una operación al historial en lugar de borrar la original. El resumen y los presupuestos dejan de sumar y restar: cada evento los recalcula desde las transacciones, así que da igual el orden y se puede repetir. Una migración generada por EF, sin SQL a mano, porque las tablas de transacciones empiezan vacías.

## Restricciones globales

- Reglas de `CLAUDE.md` y de `.claude/rules/` (en especial `domain-model.md`, `domain-events-outbox.md`, `ef-core-queries.md` y `unit-tests.md`): warnings como errores, handlers y validators `internal sealed`, filtro por `UserId`, `IDateTimeService` en lugar de `DateTime.UtcNow`, `Result` en lugar de excepciones.
- Cada tarea se implementa siguiendo la skill indicada en su línea **Skill:**. Invócala (Skill tool) antes de escribir el código de la tarea, aunque empieces sin contexto. Los tests de Application siguen `.claude/rules/unit-tests.md`, porque la skill `unit-testing` solo cubre Domain.
- Las skills y las rules aún describen las transacciones antiguas (`Removed`, un solo `{Entity}DomainEvents.cs`, `TransactionModel`) hasta la tarea 21. Si contradicen este plan, manda el plan.
- Se ejecuta con la skill `execute-plan`. Aprobar el plan (`**Estado:** Aprobado`) autoriza un commit por tarea; nunca push ni PR sin que el usuario lo pida.
- Los commits añaden los ficheros uno por uno (`git add <fichero>`, `git rm <fichero>` para los borrados), nunca `git add -A` ni `git add .`. Los mensajes terminan con las líneas de atribución que indique la sesión.
- **No entran en ningún commit** `docs/reviews/short-term-remediation.md`, `docs/Egresos_clasificados.xlsx` (nunca se versiona), `src/Aurora.Coinly.Api/appsettings.Development.json` ni `.claude/settings.local.json`.
- **Cómo leer el código:** los ficheros nuevos o muy cambiados están completos. Los demás van en bloques `diff` con su contexto: se quitan las líneas con `-` y se añaden las líneas con `+`. Cada `diff` parte del fichero tal como lo dejó la tarea anterior.
- **El código ya se probó** el 2026-12-25 en una copia del repo, desde `staging` en `bacfe6d`: tests, migración sobre una base desechable y los 30 criterios por HTTP. Los números de tests son los de esa copia: si `staging` ha avanzado, pueden ser mayores.
- **La solución completa no compila entre la tarea 7 y la tarea 18**, porque el cambio de `Transaction` cruza todas las capas. Mientras tanto, cada tarea verifica con el proyecto de su capa: `test/Aurora.Coinly.Domain.UnitTests` (tareas 7 a 10), `test/Aurora.Coinly.Application.UnitTests` (tareas 11 a 17) y `src/Aurora.Coinly.Infrastructure` (tarea 18). Vuelve a compilar en la tarea 19. No hagas push de la rama antes.
- **No arranques la API entre la tarea 7 y la 20:** el modelo no coincide con la última migración, y `MigrateAsync` falla.
- **Un cambio que el spec no pide (tarea 19):** en `GET transactions`, el parámetro `dt` pasa a ser opcional. El código ya le daba un valor por defecto, pero ASP.NET Core lo ignora con `[AsParameters]` y respondía 400 si faltaba.
- Cada tarea dice cómo fallan sus tests antes de implementar. Si el fallo es otro, para.
- Si `dotnet build` falla con `MSB3021`/`MSB3027`, la API está corriendo: pide que la detengan. No pares los contenedores `Aurora.Coinly.*` del usuario; las pruebas de este plan usan una base y un puerto propios.

## Mapa de ficheros

| Fichero | Acción | Responsabilidad | Tareas |
|---|---|---|---|
| `src/Aurora.Coinly.Domain/Budgets/Budget.cs` | Modificar | Acepta por categoría, año y moneda; asigna y quita por id | 3 |
| `src/Aurora.Coinly.Domain/Budgets/BudgetDomainEvents.cs` | Borrar | `BudgetUpdatedEvent` desaparece | 1 |
| `src/Aurora.Coinly.Domain/Budgets/BudgetErrors.cs` | Modificar | Sin los errores que dejan de usarse | 3 |
| `src/Aurora.Coinly.Domain/Budgets/BudgetPeriod.cs` | Modificar | Suma en la moneda del límite | 3 |
| `src/Aurora.Coinly.Domain/Budgets/BudgetTransaction.cs` | Modificar | Sin copia de la descripción | 3, 17 |
| `src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs` | Modificar | `SetTotals` en lugar de sumar y restar | 5, 6 |
| `src/Aurora.Coinly.Domain/Summary/SummaryErrors.cs` | Borrar | Queda sin uso | 6 |
| `src/Aurora.Coinly.Domain/Transactions/Events/TransactionPaidEvent.cs` | Crear | Una transacción cuenta como pagada | 1 |
| `src/Aurora.Coinly.Domain/Transactions/Events/TransactionRecategorizedEvent.cs` | Crear | Una pagada cambió de categoría | 10 |
| `src/Aurora.Coinly.Domain/Transactions/Events/TransactionUnpaidEvent.cs` | Crear | Dejó de estar pagada, con la fecha que tenía | 1 |
| `src/Aurora.Coinly.Domain/Transactions/Transaction.cs` | Modificar | Agregado: registrar, planificar, confirmar, pagar, editar, anular y deshacer | 1, 7, 8, 9, 10 |
| `src/Aurora.Coinly.Domain/Transactions/TransactionDomainEvents.cs` | Borrar | Se reparte en `Events/` | 1 |
| `src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs` | Modificar | Catálogo de errores nuevo | 7, 8, 9, 10 |
| `src/Aurora.Coinly.Domain/Transactions/TransactionStatus.cs` | Modificar | `Planned`, `Pending`, `Paid`, `Voided` | 7 |
| `src/Aurora.Coinly.Domain/Wallets/Wallet.cs` | Modificar | `Revert` | 2 |
| `src/Aurora.Coinly.Domain/Wallets/WalletHistoryType.cs` | Modificar | `Voided` y `PaymentUndone` | 2 |
| `src/Aurora.Coinly.Application/Budgets/AddTransaction/AddTransactionToBudgetCommand.cs` | Borrar | Lo sustituye `ReassignTransaction` | 4 |
| `src/Aurora.Coinly.Application/Budgets/AddTransaction/AddTransactionToBudgetHandler.cs` | Borrar | Lo sustituye `ReassignTransaction` | 3, 4 |
| `src/Aurora.Coinly.Application/Budgets/BudgetModel.cs` | Modificar | Descripción actual en el presupuesto | 17 |
| `src/Aurora.Coinly.Application/Budgets/BudgetPeriodModel.cs` | Modificar | Descripción actual en el presupuesto | 17 |
| `src/Aurora.Coinly.Application/Budgets/BudgetTransactionModel.cs` | Modificar | Descripción actual en el presupuesto | 17 |
| `src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdHandler.cs` | Modificar | Descripción actual en el presupuesto | 17 |
| `src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs` | Modificar | Descripción actual en el presupuesto | 17 |
| `src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetCommand.cs` | Crear | Recolocar una transacción en su presupuesto | 4 |
| `src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetHandler.cs` | Crear | Recolocar una transacción en su presupuesto | 4 |
| `src/Aurora.Coinly.Application/Budgets/RemoveTransaction/RemoveTransactionFromBudgetCommand.cs` | Borrar | Lo sustituye `ReassignTransaction` | 3 |
| `src/Aurora.Coinly.Application/Budgets/RemoveTransaction/RemoveTransactionFromBudgetHandler.cs` | Borrar | Lo sustituye `ReassignTransaction` | 3 |
| `src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs` | Modificar | Solo pendientes y pagadas | 11 |
| `src/Aurora.Coinly.Application/GlobalUsings.cs` | Modificar | Namespace de los eventos | 1 |
| `src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionCommand.cs` | Borrar | Lo sustituye `RecalculateMonth` | 6 |
| `src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionHandler.cs` | Borrar | Lo sustituye `RecalculateMonth` | 6 |
| `src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryCommand.cs` | Crear | Recalcular el resumen de un mes | 6 |
| `src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryHandler.cs` | Crear | Recalcular el resumen de un mes | 6 |
| `src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionCommand.cs` | Crear | Confirmar | 13 |
| `src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionHandler.cs` | Crear | Confirmar | 13 |
| `src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionValidator.cs` | Crear | Confirmar | 13 |
| `src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionCommand.cs` | Crear | Registrar | 11 |
| `src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionHandler.cs` | Crear | Registrar | 11 |
| `src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionValidator.cs` | Crear | Registrar | 11 |
| `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionCommand.cs` | Borrar | Lo sustituye `CreateTransactionCommand` | 11 |
| `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionHandler.cs` | Borrar | Lo sustituye `CreateTransactionCommand` | 11 |
| `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionValidator.cs` | Borrar | Lo sustituye `CreateTransactionCommand` | 11 |
| `src/Aurora.Coinly.Application/Transactions/CreateIncome/CreateIncomeTransactionCommand.cs` | Borrar | Lo sustituye `CreateTransactionCommand` | 11 |
| `src/Aurora.Coinly.Application/Transactions/CreateIncome/CreateIncomeTransactionHandler.cs` | Borrar | Lo sustituye `CreateTransactionCommand` | 11 |
| `src/Aurora.Coinly.Application/Transactions/CreateIncome/CreateIncomeTransactionValidator.cs` | Borrar | Lo sustituye `CreateTransactionCommand` | 11 |
| `src/Aurora.Coinly.Application/Transactions/Discard/DiscardTransactionCommand.cs` | Crear | Descartar | 13 |
| `src/Aurora.Coinly.Application/Transactions/Discard/DiscardTransactionHandler.cs` | Crear | Descartar | 13 |
| `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs` | Modificar | Detalle con su respuesta | 11, 16 |
| `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdQuery.cs` | Modificar | Detalle con su respuesta | 16 |
| `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdValidator.cs` | Crear | Detalle con su respuesta | 16 |
| `src/Aurora.Coinly.Application/Transactions/GetById/TransactionResponse.cs` | Crear | Detalle con su respuesta | 16 |
| `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs` | Modificar | Lista con filtros y vencidas | 11, 16 |
| `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListQuery.cs` | Modificar | Lista con filtros y vencidas | 16 |
| `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListValidator.cs` | Crear | Lista con filtros y vencidas | 16 |
| `src/Aurora.Coinly.Application/Transactions/GetList/TransactionSummaryResponse.cs` | Crear | Lista con filtros y vencidas | 16 |
| `src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionCommand.cs` | Crear | Planificar | 12 |
| `src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionHandler.cs` | Crear | Planificar | 12 |
| `src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionValidator.cs` | Crear | Planificar | 12 |
| `src/Aurora.Coinly.Application/Transactions/Process/UpdateBudgetOnTransactionPaidEventHandler.cs` | Modificar | Efecto en el presupuesto | 4 |
| `src/Aurora.Coinly.Application/Transactions/Process/UpdateSummaryOnTransactionPaidEventHandler.cs` | Modificar | Efecto en el resumen | 6 |
| `src/Aurora.Coinly.Application/Transactions/Remove/RemoveTransactionCommand.cs` | Borrar | Lo sustituyen anular y descartar | 11 |
| `src/Aurora.Coinly.Application/Transactions/Remove/RemoveTransactionHandler.cs` | Borrar | Lo sustituyen anular y descartar | 11 |
| `src/Aurora.Coinly.Application/Transactions/TransactionModel.cs` | Borrar | Se divide en una respuesta por consulta | 11, 16 |
| `src/Aurora.Coinly.Application/Transactions/TransactionReferenceExtensions.cs` | Crear | Carga subcategoría, método y wallet del dueño | 11 |
| `src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentCommand.cs` | Modificar | Deshacer un pago | 11 |
| `src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentHandler.cs` | Modificar | Deshacer un pago | 11 |
| `src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentValidator.cs` | Crear | Deshacer un pago | 11 |
| `src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateBudgetOnTransactionUnpaidEventHandler.cs` | Crear | Efecto en el presupuesto | 4 |
| `src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateSummaryOnTransactionUnpaidEventHandler.cs` | Crear | Efecto en el resumen | 6 |
| `src/Aurora.Coinly.Application/Transactions/Update/UpdateBudgetOnTransactionRecategorizedEventHandler.cs` | Crear | Efecto en el presupuesto | 14 |
| `src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionCommand.cs` | Crear | Editar | 14 |
| `src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionHandler.cs` | Crear | Editar | 14 |
| `src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionValidator.cs` | Crear | Editar | 14 |
| `src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionCommand.cs` | Crear | Anular | 15 |
| `src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionHandler.cs` | Crear | Anular | 15 |
| `src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionValidator.cs` | Crear | Anular | 15 |
| `src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryHandler.cs` | Modificar | Descripción actual en el historial | 17 |
| `src/Aurora.Coinly.Infrastructure/Configurations/BudgetTransactionConfiguration.cs` | Modificar | Índices y columnas | 18 |
| `src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs` | Modificar | Índices y columnas | 18 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignTransactions.cs` | Crear | Migración generada por EF | 20 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignTransactions.Designer.cs` | Crear | Migración generada por EF | 20 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs` | Modificar | Snapshot generado por EF | 20 |
| `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` | Modificar | Peticiones de ejemplo | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/ConfirmTransaction.cs` | Crear | `PUT transactions/{id}/confirm` | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/CreateExpenseTransaction.cs` | Borrar | La ruta desaparece | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/CreateIncomeTransaction.cs` | Borrar | La ruta desaparece | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/CreateTransaction.cs` | Crear | `POST transactions` | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/DiscardTransaction.cs` | Crear | `DELETE transactions/{id}` | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/GetTransactionById.cs` | Modificar | `GET transactions/{id}?today=` | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/GetTransactions.cs` | Modificar | `GET transactions` con los filtros nuevos | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/PayTransaction.cs` | Modificar | `PUT transactions/pay`, documenta el 404 | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/PlanTransaction.cs` | Crear | `POST transactions/planned` | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/RemoveTransaction.cs` | Borrar | La sustituye `DiscardTransaction` | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/UndoTransactionPayment.cs` | Modificar | `PUT transactions/{id}/undopayment` con la fecha | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/UpdateTransaction.cs` | Crear | `PUT transactions/{id}` | 19 |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/VoidTransaction.cs` | Crear | `PUT transactions/{id}/void` | 19 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdHandlerTests.cs` | Crear | Tests | 17 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/ReassignTransaction/ReassignTransactionBudgetHandlerTests.cs` | Crear | Tests | 4, 11 |
| `test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs` | Modificar | Tests | 11 |
| `test/Aurora.Coinly.Application.UnitTests/Summary/RecalculateMonth/RecalculateMonthlySummaryHandlerTests.cs` | Crear | Tests | 6, 11 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/Confirm/ConfirmTransactionHandlerTests.cs` | Crear | Tests | 13 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/Create/CreateTransactionHandlerTests.cs` | Crear | Tests | 11 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/Create/CreateTransactionValidatorTests.cs` | Crear | Tests | 11 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs` | Borrar | Tests | 11 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/CreateIncome/CreateIncomeTransactionHandlerTests.cs` | Borrar | Tests | 11 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/Discard/DiscardTransactionHandlerTests.cs` | Crear | Tests | 13 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/GetById/GetTransactionByIdHandlerTests.cs` | Crear | Tests | 16 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/GetList/GetTransactionListHandlerTests.cs` | Crear | Tests | 16 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/Plan/PlanTransactionHandlerTests.cs` | Crear | Tests | 12 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/Plan/PlanTransactionValidatorTests.cs` | Crear | Tests | 12 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/Process/ProcessTransactionPaymentHandlerTests.cs` | Modificar | Tests | 11 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionCommandData.cs` | Crear | Datos para los tests | 4, 11, 12 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionQueryValidatorTests.cs` | Crear | Tests | 16 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/UndoPayment/UndoTransactionPaymentHandlerTests.cs` | Crear | Tests | 11 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/Update/UpdateTransactionHandlerTests.cs` | Crear | Tests | 14 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/Void/VoidTransactionHandlerTests.cs` | Crear | Tests | 15 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/GetHistory/GetWalletHistoryHandlerTests.cs` | Modificar | Tests | 17 |
| `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetData.cs` | Modificar | Datos para los tests | 3 |
| `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs` | Modificar | Tests | 3 |
| `test/Aurora.Coinly.Domain.UnitTests/Summary/MonthlySummaryTests.cs` | Crear | Tests | 5 |
| `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs` | Modificar | Datos para los tests | 2, 3, 7, 9 |
| `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` | Modificar | Tests | 1, 7, 8, 9, 10 |
| `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs` | Modificar | Tests | 2, 7 |
| `.claude/agents/code-reviewer.md` | Modificar | Documentación | 21 |
| `.claude/rules/concurrency.md` | Modificar | Documentación | 21 |
| `.claude/rules/domain-events-outbox.md` | Modificar | Documentación | 21 |
| `.claude/rules/domain-model.md` | Modificar | Documentación | 21 |
| `.claude/rules/ef-core-queries.md` | Modificar | Documentación | 21 |
| `.claude/rules/startup-and-migrations.md` | Modificar | Documentación | 21 |
| `.claude/skills/create-feature/references/command-slice.md` | Modificar | Documentación | 21 |
| `.claude/skills/create-feature/references/query-slice.md` | Modificar | Documentación | 21 |
| `.claude/skills/domain-entity/references/aggregate-root.md` | Modificar | Documentación | 21 |
| `.claude/skills/domain-entity/references/errors-and-events.md` | Modificar | Documentación | 21 |
| `.claude/skills/domain-entity/SKILL.md` | Modificar | Documentación | 21 |
| `CLAUDE.md` | Modificar | Documentación | 21 |
| `README.md` | Modificar | Documentación | 21 |

## Tareas

### Tarea 1: mover los eventos de `Transactions` a `Events/`

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/GlobalUsings.cs`
- Borrar: `src/Aurora.Coinly.Domain/Budgets/BudgetDomainEvents.cs`
- Crear: `src/Aurora.Coinly.Domain/Transactions/Events/TransactionPaidEvent.cs`
- Crear: `src/Aurora.Coinly.Domain/Transactions/Events/TransactionUnpaidEvent.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Borrar: `src/Aurora.Coinly.Domain/Transactions/TransactionDomainEvents.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`

Un fichero por evento, como en `Users`. `BudgetUpdatedEvent` desaparece porque nada lo lanza.. No hay test que falle antes, porque no cambia el comportamiento.

- [x] Adaptar los tests al namespace nuevo

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
-using Aurora.Coinly.Domain.UnitTests.Categories;
+using Aurora.Coinly.Domain.Transactions.Events;
+using Aurora.Coinly.Domain.UnitTests.Categories;
 using Aurora.Coinly.Domain.UnitTests.Methods;
 using Aurora.Coinly.Domain.UnitTests.Users;
 using Aurora.Coinly.Domain.UnitTests.Wallets;
```

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Domain/Budgets/BudgetDomainEvents.cs
git rm src/Aurora.Coinly.Domain/Transactions/TransactionDomainEvents.cs
```

`src/Aurora.Coinly.Application/GlobalUsings.cs` (cambios):

```diff
@@ -11,6 +11,7 @@
 global using Aurora.Coinly.Domain.Shared;
 global using Aurora.Coinly.Domain.Summary;
 global using Aurora.Coinly.Domain.Transactions;
+global using Aurora.Coinly.Domain.Transactions.Events;
 global using Aurora.Coinly.Domain.Users;
 global using Aurora.Coinly.Domain.Wallets;
 global using FluentValidation;
```

`src/Aurora.Coinly.Domain/Transactions/Events/TransactionPaidEvent.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Transactions.Events;

public sealed class TransactionPaidEvent(Guid transactionId) : DomainEvent
{
    public Guid TransactionId { get; init; } = transactionId;
}
```

`src/Aurora.Coinly.Domain/Transactions/Events/TransactionUnpaidEvent.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Transactions.Events;

// PaymentDate is the one the transaction had: the month it no longer counts in
public sealed class TransactionUnpaidEvent(Guid transactionId, DateOnly paymentDate) : DomainEvent
{
    public Guid TransactionId { get; init; } = transactionId;
    public DateOnly PaymentDate { get; init; } = paymentDate;
}
```

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (cambios):

```diff
@@ -1,5 +1,6 @@
 using Aurora.Coinly.Domain.Categories;
 using Aurora.Coinly.Domain.Methods;
+using Aurora.Coinly.Domain.Transactions.Events;
 using Aurora.Coinly.Domain.Wallets;
 
 namespace Aurora.Coinly.Domain.Transactions;
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 483 tests, 0 fallos

- [x] Commit: `Move the transaction events to their own folder` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Application/GlobalUsings.cs
git add src/Aurora.Coinly.Domain/Transactions/Events/TransactionPaidEvent.cs
git add src/Aurora.Coinly.Domain/Transactions/Events/TransactionUnpaidEvent.cs
git add src/Aurora.Coinly.Domain/Transactions/Transaction.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Move the transaction events to their own folder"
```

### Tarea 2: devolver al wallet el movimiento de una transacción

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Wallets/Wallet.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletHistoryType.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs`

`Wallet.Revert` hace el movimiento contrario y añade una operación al historial, sin tocar la original: la suma del historial sigue siendo el saldo. No mira si el wallet es de ahorro, porque también se puede anular un ingreso que entró en uno.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs` (cambios):

```diff
@@ -1,4 +1,6 @@
+using Aurora.Coinly.Domain.UnitTests.Categories;
 using Aurora.Coinly.Domain.UnitTests.Users;
+using Aurora.Coinly.Domain.Wallets;
 
 namespace Aurora.Coinly.Domain.UnitTests.Transactions;
 
@@ -7,6 +9,9 @@
     public const string Description = "Description of the transaction";
     public static readonly Money Amount = new(10.0m, Currency.Usd);
     public const string? Notes = "Notes of the category";
+    public static readonly DateOnly TransactionDate = new(2026, 3, 10);
+    public static readonly DateTime CreatedOnUtc = new(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc);
+    public static readonly DateTime UpdatedOnUtc = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
 
     public static Transaction GetTransaction(Category category, PaymentMethod paymentMethod) =>
         GetTransaction(category.Subcategories.First(), paymentMethod);
@@ -14,6 +19,19 @@
     public static Transaction GetTransaction(Subcategory subcategory, PaymentMethod paymentMethod) =>
         CreateTransaction(subcategory, paymentMethod, DateOnly.FromDateTime(DateTime.UtcNow)).Value;
 
+    // A paid transaction with TransactionDate as its payment date, already applied to the wallet
+    public static Transaction GetPaidTransaction(TransactionType type, Wallet wallet)
+    {
+        Transaction transaction = CreateTransaction(
+            CategoryData.GetCategory(type).Subcategories.First(),
+            null,
+            TransactionDate).Value;
+
+        transaction.Pay(wallet, TransactionDate, CreatedOnUtc);
+
+        return transaction;
+    }
+
     public static Result<Transaction> CreateTransaction(
         Subcategory subcategory,
         PaymentMethod? paymentMethod,
```

`test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs` (cambios):

```diff
@@ -8,6 +8,7 @@
 public class WalletTests : BaseTest
 {
     private static readonly DateOnly OperationDate = new(2026, 3, 10);
+    private static readonly DateOnly RevertedOn = new(2026, 3, 15);
 
     [Theory]
     [InlineData(true)]
@@ -337,6 +338,105 @@
         result.Error.Should().Be(TransactionErrors.NotPaid);
     }
 
+    [Theory]
+    [InlineData(WalletHistoryType.Voided)]
+    [InlineData(WalletHistoryType.PaymentUndone)]
+    public void Revert_Should_ReturnTheMoney_WhenExpenseWasPaid(WalletHistoryType type)
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);
+
+        // Act
+        var result = wallet.Revert(transaction, type, RevertedOn, WalletData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        wallet.Balance.Should().Be(WalletData.InitialBalance);
+        wallet.LastOperationOn.Should().Be(RevertedOn);
+        wallet.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
+        wallet.Operations.Should().HaveCount(3);
+        var operation = wallet.Operations.Single(x => x.Type == type);
+        operation.Amount.Should().Be(TransactionData.Amount);
+        operation.TransactionId.Should().Be(transaction.Id);
+        operation.Description.Should().Be(TransactionData.Description);
+        operation.Date.Should().Be(RevertedOn);
+        AssertHistoryAddsUpToBalance(wallet);
+    }
+
+    [Theory]
+    [InlineData(WalletType.Daily)]
+    [InlineData(WalletType.Savings)]
+    public void Revert_Should_TakeTheMoneyOut_WhenIncomeWasPaid(WalletType walletType)
+    {
+        // Arrange
+        var wallet = GetWallet(walletType);
+        var transaction = TransactionData.GetPaidTransaction(TransactionType.Income, wallet);
+
+        // Act
+        var result = wallet.Revert(transaction, WalletHistoryType.Voided, RevertedOn, WalletData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        wallet.Balance.Should().Be(WalletData.InitialBalance);
+        wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.Voided && x.Amount.Amount == -10m);
+        AssertHistoryAddsUpToBalance(wallet);
+    }
+
+    [Theory]
+    [InlineData(false)]
+    [InlineData(true)]
+    public void Revert_Should_CheckTheBalance_WhenIncomeWasAlreadySpent(bool allowNegative)
+    {
+        // Arrange: 10 USD come in and 5 USD are left
+        var wallet = WalletData.GetWallet(Money.Zero(Currency.Usd), allowNegative);
+        var transaction = TransactionData.GetPaidTransaction(TransactionType.Income, wallet);
+        wallet.AdjustBalance(new Money(5m, Currency.Usd), null, OperationDate, WalletData.UpdatedOnUtc);
+
+        // Act
+        var result = wallet.Revert(transaction, WalletHistoryType.Voided, RevertedOn, WalletData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().Be(allowNegative);
+        wallet.Balance.Should().Be(new Money(allowNegative ? -5m : 5m, Currency.Usd));
+        result.Error.Should().Be(allowNegative ? BaseError.None : WalletErrors.InsufficientFunds);
+        AssertHistoryAddsUpToBalance(wallet);
+    }
+
+    [Fact]
+    public void Revert_Should_Fail_WhenWalletIsArchived()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet(TransactionData.Amount, false);
+        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);
+        wallet.Archive(WalletData.UpdatedOnUtc);
+
+        // Act
+        var result = wallet.Revert(transaction, WalletHistoryType.Voided, RevertedOn, WalletData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(WalletErrors.IsArchived);
+        wallet.Balance.IsZero().Should().BeTrue();
+        wallet.Operations.Should().HaveCount(2);
+    }
+
+    [Fact]
+    public void Revert_Should_Fail_WhenTransactionIsNotPaid()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var transaction = TransactionData.GetTransaction(CategoryData.GetCategory(), PaymentMethodData.GetPaymentMethod());
+
+        // Act
+        var result = wallet.Revert(transaction, WalletHistoryType.Voided, RevertedOn, WalletData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(TransactionErrors.NotPaid);
+        wallet.Operations.Should().ContainSingle();
+    }
+
     [Fact]
     public void LastOperationOn_Should_NotGoBack_WhenOperationIsOlder()
     {
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → errores de compilación `CS0117` (`WalletHistoryType.Voided`, `WalletHistoryType.PaymentUndone`)

- [x] Implementar

`src/Aurora.Coinly.Domain/Wallets/Wallet.cs` (cambios):

```diff
@@ -191,6 +191,35 @@
         return this;
     }
 
+    // Puts back what the transaction moved. It isn't a payment, so it also takes money out of a savings wallet
+    public Result<Wallet> Revert(
+        Transaction transaction,
+        WalletHistoryType type,
+        DateOnly revertedOn,
+        DateTime updatedOnUtc)
+    {
+        BaseError? error = transaction.IsPaid
+            ? ValidateReversal(transaction)
+            : TransactionErrors.NotPaid;
+
+        if (error is not null)
+        {
+            return Result.Fail<Wallet>(error);
+        }
+
+        ApplyOperation(
+            type,
+            transaction.Description,
+            transaction.Type is TransactionType.Income ? -transaction.Amount.Amount : transaction.Amount.Amount,
+            revertedOn,
+            updatedOnUtc,
+            transaction.Id);
+
+        UpdatedOnUtc = updatedOnUtc;
+
+        return this;
+    }
+
     // Changes both wallets, so a transfer can't be left halfway
     public Result<Wallet> TransferTo(
         Wallet destination,
@@ -342,6 +371,18 @@
             createdOnUtc));
     }
 
+    private BaseError? ValidateReversal(Transaction transaction)
+    {
+        if (IsArchived)
+        {
+            return WalletErrors.IsArchived;
+        }
+
+        return transaction.Type is TransactionType.Expense || HasSufficientFunds(transaction.Amount)
+            ? null
+            : WalletErrors.InsufficientFunds;
+    }
+
     private BaseError? ValidateTransfer(Wallet destination, Money amount)
     {
         if (amount.Amount <= 0)
```

`src/Aurora.Coinly.Domain/Wallets/WalletHistoryType.cs` (cambios):

```diff
@@ -6,5 +6,7 @@
     Income,
     Expense,
     Transfer,
-    Adjustment
+    Adjustment,
+    Voided,
+    PaymentUndone
 }
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 491 tests, 0 fallos

- [x] Commit: `Let a wallet revert the movement of a transaction` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Wallets/Wallet.cs
git add src/Aurora.Coinly.Domain/Wallets/WalletHistoryType.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs
git add test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Let a wallet revert the movement of a transaction"
```

### Tarea 3: encajar una transacción en su presupuesto

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Budgets/AddTransaction/AddTransactionToBudgetHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/RemoveTransaction/RemoveTransactionFromBudgetCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/RemoveTransaction/RemoveTransactionFromBudgetHandler.cs`
- Modificar: `src/Aurora.Coinly.Domain/Budgets/Budget.cs`
- Modificar: `src/Aurora.Coinly.Domain/Budgets/BudgetErrors.cs`
- Modificar: `src/Aurora.Coinly.Domain/Budgets/BudgetPeriod.cs`
- Modificar: `src/Aurora.Coinly.Domain/Budgets/BudgetTransaction.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetData.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs`

Que un presupuesto no acepte una transacción (otra categoría, otro año u otra moneda) no es un error: simplemente no cuenta ahí. Por eso `AssignTransaction` y `RemoveTransaction` devuelven `bool`. El gasto se suma en la moneda del límite, y ya no en USD.

> Desviación: `Budget.Accepts` se quitó después de la revisión final, porque nada lo usaba: `AssignTransaction` ya hace esa comprobación.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetData.cs` (cambios):

```diff
@@ -4,16 +4,18 @@
 
 internal static class BudgetData
 {
-    public static readonly int Year = DateTime.UtcNow.Year;
+    public const int Year = 2026;
     public const BudgetFrequency Frequency = BudgetFrequency.Monthly;
     public static readonly Money AmountLimit = new(10.0m, Currency.Usd);
 
-    public static Budget GetBudget(Category category) => Budget.Create(
+    public static Budget GetBudget(Category category) => GetBudget(category, AmountLimit);
+
+    public static Budget GetBudget(Category category, Money limit) => Budget.Create(
         UserData.GetUser().Id,
         category,
         Year,
         Frequency,
-        AmountLimit,
+        limit,
         DateTime.UtcNow,
         new BudgetPeriodService());
 }
```

`test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs` (completo):

```csharp
using Aurora.Coinly.Domain.UnitTests.Categories;
using Aurora.Coinly.Domain.UnitTests.Methods;
using Aurora.Coinly.Domain.UnitTests.Transactions;
using Aurora.Coinly.Domain.UnitTests.Users;

namespace Aurora.Coinly.Domain.UnitTests.Budgets;

public class BudgetTests : BaseTest
{
    private static readonly DateOnly PaymentDate = new(2026, 3, 10);

    [Fact]
    public void Create_Should_SetProperties()
    {
        // Arrange
        var category = CategoryData.GetCategory();

        // Act
        var budget = Budget.Create(
            UserData.GetUser().Id,
            category,
            BudgetData.Year,
            BudgetData.Frequency,
            BudgetData.AmountLimit,
            DateTime.UtcNow,
            new BudgetPeriodService());

        // Assert
        budget.CategoryId.Should().Be(category.Id);
        budget.Year.Should().Be(BudgetData.Year);
        budget.Frequency.Should().Be(BudgetData.Frequency);
    }

    [Fact]
    public void Create_Should_GeneratePeriods()
    {
        // Arrange
        var category = CategoryData.GetCategory();

        // Act
        var budget = Budget.Create(
            UserData.GetUser().Id,
            category,
            BudgetData.Year,
            BudgetData.Frequency,
            BudgetData.AmountLimit,
            DateTime.UtcNow,
            new BudgetPeriodService());

        // Assert
        budget.Periods.Should().NotBeEmpty();
        budget.Periods.Should().HaveCount(12);
        budget.Periods.Should().AllSatisfy(p =>
        {
            p.Period.Should().BeOfType<DateRange>();
            p.Limit.Should().Be(BudgetData.AmountLimit);
        });
    }

    [Fact]
    public void UpdateLimit_Should_SetProperties()
    {
        // Arrange
        var budget = BudgetData.GetBudget(CategoryData.GetCategory());
        var updatedAmountLimit = new Money(200.0m, Currency.Usd);
        var period = budget.Periods.First();

        // Act
        var result = budget.UpdateLimit(
            period.Id,
            updatedAmountLimit,
            DateTime.UtcNow);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        period.Should().NotBeNull();
        period.Limit.Should().Be(updatedAmountLimit);
        period.UpdatedOnUtc.Should().NotBeNull();
    }

    [Fact]
    public void Update_Should_Fail_WhenPeriodIdIsInvalid()
    {
        // Arrange
        var budget = BudgetData.GetBudget(CategoryData.GetCategory());
        var updatedAmountLimit = new Money(100.0m, Currency.Usd);

        // Act
        var result = budget.UpdateLimit(
            Guid.NewGuid(),
            updatedAmountLimit,
            DateTime.UtcNow);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.PeriodNotFound);
    }

    [Fact]
    public void AssignTransaction_Should_AddItToThePeriodOfItsPaymentDate()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);
        var transaction = TransactionData.GetPaidExpense(category.Subcategories.First(), PaymentDate);

        // Act
        var isAssigned = budget.AssignTransaction(transaction);

        // Assert
        isAssigned.Should().BeTrue();
        var period = budget.Periods.Single(x => x.Transactions.Count > 0);
        period.Period.Contains(PaymentDate).Should().BeTrue();
        var budgetTransaction = period.Transactions.Single();
        budgetTransaction.TransactionId.Should().Be(transaction.Id);
        budgetTransaction.TransactionDate.Should().Be(PaymentDate);
        budgetTransaction.Amount.Should().Be(TransactionData.Amount);
    }

    [Fact]
    public void AssignTransaction_Should_AddIt_WhenItIsInAnySubcategoryOfTheCategory()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);
        var subcategory = category.Subcategories.Single(x => x.Name == CategoryData.SecondSubcategoryName);

        // Act
        var isAssigned = budget.AssignTransaction(TransactionData.GetPaidExpense(subcategory, PaymentDate));

        // Assert
        isAssigned.Should().BeTrue();
    }

    [Fact]
    public void AssignTransaction_Should_IgnoreIt_WhenItIsInOtherCategory()
    {
        // Arrange
        var budget = BudgetData.GetBudget(CategoryData.GetCategory());
        var other = CategoryData.GetCategory();

        // Act & Assert
        AssertIsIgnored(budget, TransactionData.GetPaidExpense(other.Subcategories.First(), PaymentDate));
    }

    [Fact]
    public void AssignTransaction_Should_IgnoreIt_WhenItIsNotPaid()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);

        // Act & Assert
        AssertIsIgnored(budget, TransactionData.GetTransaction(category, PaymentMethodData.GetPaymentMethod()));
    }

    [Fact]
    public void AssignTransaction_Should_IgnoreIt_WhenItWasPaidInOtherYear()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);

        // Act & Assert
        AssertIsIgnored(budget, TransactionData.GetPaidExpense(category.Subcategories.First(), PaymentDate.AddYears(1)));
    }

    [Fact]
    public void AssignTransaction_Should_IgnoreIt_WhenCurrencyIsNotTheOneOfTheLimit()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);

        // Act & Assert
        AssertIsIgnored(budget, TransactionData.GetPaidExpense(
            category.Subcategories.First(),
            PaymentDate,
            new Money(10m, Currency.Eur)));
    }

    [Fact]
    public void RemoveTransaction_Should_TakeItOutOfAnyPeriod()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);
        var january = TransactionData.GetPaidExpense(category.Subcategories.First(), new DateOnly(2026, 1, 31));
        var december = TransactionData.GetPaidExpense(category.Subcategories.First(), new DateOnly(2026, 12, 1));
        budget.AssignTransaction(january);
        budget.AssignTransaction(december);

        // Act
        var isRemoved = budget.RemoveTransaction(january.Id);

        // Assert
        isRemoved.Should().BeTrue();
        budget.Periods.SelectMany(x => x.Transactions).Should().ContainSingle(x => x.TransactionId == december.Id);
    }

    [Fact]
    public void RemoveTransaction_Should_ChangeNothing_WhenItIsNotInTheBudget()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);
        budget.AssignTransaction(TransactionData.GetPaidExpense(category.Subcategories.First(), PaymentDate));

        // Act
        var isRemoved = budget.RemoveTransaction(Guid.NewGuid());

        // Assert
        isRemoved.Should().BeFalse();
        budget.Periods.SelectMany(x => x.Transactions).Should().ContainSingle();
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    public void GetSpentAmount_Should_AddUpInTheCurrencyOfTheLimit(string currencyCode)
    {
        // Arrange
        var currency = Currency.FromCode(currencyCode);
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category, new Money(15m, currency));
        var amount = new Money(10m, currency);
        budget.AssignTransaction(TransactionData.GetPaidExpense(category.Subcategories.First(), PaymentDate, amount));
        budget.AssignTransaction(TransactionData.GetPaidExpense(category.Subcategories.Last(), PaymentDate, amount));

        // Act
        var period = budget.Periods.Single(x => x.Period.Contains(PaymentDate));

        // Assert
        period.GetSpentAmount().Should().Be(new Money(20m, currency));
        period.IsExceeded().Should().BeTrue();
    }

    [Fact]
    public void GetSpentAmount_Should_BeZero_WhenTheLimitChangedToOtherCurrency()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);
        budget.AssignTransaction(TransactionData.GetPaidExpense(category.Subcategories.First(), PaymentDate));
        var period = budget.Periods.Single(x => x.Period.Contains(PaymentDate));

        // Act
        budget.UpdateLimit(period.Id, new Money(15m, Currency.Eur), TransactionData.UpdatedOnUtc);

        // Assert
        period.GetSpentAmount().Should().Be(Money.Zero(Currency.Eur));
        period.IsExceeded().Should().BeFalse();
    }

    private static void AssertIsIgnored(Budget budget, Transaction transaction)
    {
        budget.AssignTransaction(transaction).Should().BeFalse();
        budget.Periods.Should().OnlyContain(x => x.Transactions.Count == 0);
    }
}
```

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs` (cambios):

```diff
@@ -1,5 +1,6 @@
 using Aurora.Coinly.Domain.UnitTests.Categories;
 using Aurora.Coinly.Domain.UnitTests.Users;
+using Aurora.Coinly.Domain.UnitTests.Wallets;
 using Aurora.Coinly.Domain.Wallets;
 
 namespace Aurora.Coinly.Domain.UnitTests.Transactions;
@@ -32,16 +33,27 @@
         return transaction;
     }
 
+    public static Transaction GetPaidExpense(Subcategory subcategory, DateOnly paymentDate, Money? amount = null)
+    {
+        Money paidAmount = amount ?? Amount;
+        Transaction transaction = CreateTransaction(subcategory, null, paymentDate, paidAmount).Value;
+
+        transaction.Pay(WalletData.GetWallet(paidAmount, false), paymentDate, CreatedOnUtc);
+
+        return transaction;
+    }
+
     public static Result<Transaction> CreateTransaction(
         Subcategory subcategory,
         PaymentMethod? paymentMethod,
-        DateOnly transactionDate) => Transaction.Create(
+        DateOnly transactionDate,
+        Money? amount = null) => Transaction.Create(
             UserData.GetUser().Id,
             Description,
             subcategory,
             transactionDate,
             transactionDate,
-            Amount,
+            amount ?? Amount,
             paymentMethod,
             Notes,
             DateTime.UtcNow);
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → errores de compilación `CS1061` (`BeTrue`/`BeFalse` sobre el resultado de `AssignTransaction`) y `CS7036` (`RemoveTransaction`)

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Application/Budgets/RemoveTransaction/RemoveTransactionFromBudgetCommand.cs
git rm src/Aurora.Coinly.Application/Budgets/RemoveTransaction/RemoveTransactionFromBudgetHandler.cs
```

`src/Aurora.Coinly.Application/Budgets/AddTransaction/AddTransactionToBudgetHandler.cs` (cambios):

```diff
@@ -39,14 +39,7 @@
         }
 
         // Add transaction to budget
-        var result = budget.AssignTransaction(transaction);
-
-        if (!result.IsSuccessful)
-        {
-            return Result.Fail(result.Error);
-        }
-
-        dbContext.BudgetTransactions.Add(result.Value);
+        budget.AssignTransaction(transaction);
 
         await dbContext.SaveChangesAsync(cancellationToken);
 
```

`src/Aurora.Coinly.Domain/Budgets/Budget.cs` (cambios):

```diff
@@ -72,47 +72,45 @@
         return this;
     }
 
-    public Result<BudgetTransaction> AssignTransaction(Transaction transaction)
-    {
-        if (transaction.Subcategory.CategoryId != CategoryId)
-        {
-            return Result.Fail<BudgetTransaction>(BudgetErrors.TransactionCategoryMismatch);
-        }
-
-        if (!transaction.IsPaid)
-        {
-            return Result.Fail<BudgetTransaction>(BudgetErrors.TransactionNotPaid);
-        }
+    // A transaction the budget doesn't accept is not an error: it just doesn't count here
+    public bool Accepts(Transaction transaction) => FindPeriodFor(transaction) is not null;
 
-        var period = _periods.FirstOrDefault(p => p.Period.Contains(transaction.PaymentDate!.Value));
+    public bool AssignTransaction(Transaction transaction)
+    {
+        BudgetPeriod? period = FindPeriodFor(transaction);
         if (period is null)
         {
-            return Result.Fail<BudgetTransaction>(BudgetErrors.TransactionPaymentDateOutOfRange);
+            return false;
         }
 
-        return period.AssignTransaction(transaction);
+        period.AssignTransaction(transaction);
+
+        return true;
     }
 
-    public Result<Budget> RemoveTransaction(Transaction transaction, DateOnly originalPaymentDate)
+    // Looks in every period: the transaction may have changed its payment date or its category since it was added
+    public bool RemoveTransaction(Guid transactionId)
     {
-        var period = _periods.FirstOrDefault(p => p.Period.Contains(originalPaymentDate));
+        BudgetPeriod? period = _periods.Find(x => x.Transactions.Any(t => t.TransactionId == transactionId));
         if (period is null)
         {
-            return Result.Fail<Budget>(BudgetErrors.TransactionPaymentDateOutOfRange);
+            return false;
         }
 
-        if (!period.Transactions.Any(t => t.TransactionId == transaction.Id))
-        {
-            return Result.Fail<Budget>(BudgetErrors.TransactionNotBelongs);
-        }
+        period.RemoveTransaction(transactionId);
+
+        return true;
+    }
 
-        if (transaction.IsPaid)
+    private BudgetPeriod? FindPeriodFor(Transaction transaction)
+    {
+        if (!transaction.IsPaid || transaction.Subcategory.CategoryId != CategoryId)
         {
-            return Result.Fail<Budget>(BudgetErrors.TransactionAlreadyIsPaid);
+            return null;
         }
 
-        period.RemoveTransaction(transaction);
-
-        return this;
+        return _periods.Find(x =>
+            x.Period.Contains(transaction.PaymentDate!.Value) &&
+            x.Limit.Currency == transaction.Amount.Currency);
     }
 }
```

`src/Aurora.Coinly.Domain/Budgets/BudgetErrors.cs` (completo):

```csharp
namespace Aurora.Coinly.Domain.Budgets;

public static class BudgetErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "Budget.NotFound",
        "The budget with the specified identifier was not found");

    public static readonly BaseError BudgetAlreadyExists = BaseError.Conflict(
        "Budget.BudgetAlreadyExists",
        "The budget already exists for the specified category and year");

    public static readonly BaseError IsClosed = BaseError.Validation(
        "Budget.IsClosed",
        "The budget is closed");

    public static readonly BaseError PeriodNotFound = BaseError.NotFound(
        "Budget.PeriodNotFound",
        "The budget period with the specified identifier was not found");
}
```

`src/Aurora.Coinly.Domain/Budgets/BudgetPeriod.cs` (cambios):

```diff
@@ -48,22 +48,16 @@
 
     public Money GetSpentAmount()
     {
-        return Transactions
+        // The limit can change to other currency after the transactions were added
+        return _transactions
             .Select(t => t.Amount)
-            .Aggregate(Money.Zero(Currency.Usd), (acc, amount) => acc + amount);
+            .Where(amount => amount.Currency == Limit.Currency)
+            .Aggregate(Money.Zero(Limit.Currency), (acc, amount) => acc + amount);
     }
 
-    internal BudgetTransaction AssignTransaction(Transaction transaction)
-    {
-        var budgetTransaction = BudgetTransaction.Create(this, transaction);
-
-        _transactions.Add(budgetTransaction);
-
-        return budgetTransaction;
-    }
+    internal void AssignTransaction(Transaction transaction) =>
+        _transactions.Add(BudgetTransaction.Create(this, transaction));
 
-    internal void RemoveTransaction(Transaction transaction)
-    {
-        _transactions.Remove(_transactions.First(t => t.TransactionId == transaction.Id));
-    }
+    internal void RemoveTransaction(Guid transactionId) =>
+        _transactions.RemoveAll(x => x.TransactionId == transactionId);
 }
```

`src/Aurora.Coinly.Domain/Budgets/BudgetTransaction.cs` (cambios):

```diff
@@ -26,7 +26,8 @@
             TransactionId = transaction.Id,
             Description = transaction.Description,
             TransactionDate = transaction.PaymentDate!.Value,
-            Amount = transaction.Amount
+            // A new instance: EF Core doesn't let two entities share an owned value
+            Amount = new Money(transaction.Amount.Amount, transaction.Amount.Currency)
         };
     }
 }
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 494 tests, 0 fallos

- [x] Commit: `Match budget transactions by category, year and currency` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Application/Budgets/AddTransaction/AddTransactionToBudgetHandler.cs
git add src/Aurora.Coinly.Domain/Budgets/Budget.cs
git add src/Aurora.Coinly.Domain/Budgets/BudgetErrors.cs
git add src/Aurora.Coinly.Domain/Budgets/BudgetPeriod.cs
git add src/Aurora.Coinly.Domain/Budgets/BudgetTransaction.cs
git add test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetData.cs
git add test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Match budget transactions by category, year and currency"
```

### Tarea 4: recolocar una transacción en lugar de sumarla y restarla

**Skill:** `create-feature`

**Ficheros:**
- Borrar: `src/Aurora.Coinly.Application/Budgets/AddTransaction/AddTransactionToBudgetCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/AddTransaction/AddTransactionToBudgetHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/Process/UpdateBudgetOnTransactionPaidEventHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateBudgetOnTransactionUnpaidEventHandler.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/ReassignTransaction/ReassignTransactionBudgetHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionCommandData.cs`

`ReassignTransactionBudgetCommand` la quita de donde estuviera y, si sigue pagada, la pone en el presupuesto de su categoría actual. Lo usan el pago y, desde ahora, el pago deshecho. Repetirlo o cambiar el orden da el mismo resultado.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Budgets/ReassignTransaction/ReassignTransactionBudgetHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.ReassignTransaction;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Transactions;
using Aurora.Coinly.Domain.Budgets;

namespace Aurora.Coinly.Application.UnitTests.Budgets.ReassignTransaction;

public sealed class ReassignTransactionBudgetHandlerTests
{
    private static readonly DateOnly PaymentDate = new(2026, 3, 10);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly ReassignTransactionBudgetHandler _handler;

    public ReassignTransactionBudgetHandlerTests() => _handler = new ReassignTransactionBudgetHandler(_dbContext);

    [Fact]
    public async Task Should_AddItToTheBudgetOfItsCategory_When_TransactionIsPaid()
    {
        // Arrange
        Category transport = GetCategory("Transporte");
        Budget budget = GetBudget(transport);
        Budget otherBudget = GetBudget(GetCategory("Vehículo"));
        Transaction transaction = TransactionCommandData.GetPaidTransaction(transport.Subcategories.First(), PaymentDate);
        Seed(transaction, budget, otherBudget);

        // Act
        Result result = await Reassign(transaction);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CountIn(budget, transaction).Should().Be(1);
        CountIn(otherBudget, transaction).Should().Be(0);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_CountItOnce_When_TheEventIsRepeated()
    {
        // Arrange
        Category transport = GetCategory("Transporte");
        Budget budget = GetBudget(transport);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(transport.Subcategories.First(), PaymentDate);
        Seed(transaction, budget);
        await Reassign(transaction);
        Seed(transaction, budget);

        // Act
        Result result = await Reassign(transaction);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CountIn(budget, transaction).Should().Be(1);
    }

    [Fact]
    public async Task Should_MoveItToTheOtherBudget_When_SubcategoryWasMovedToOtherCategory()
    {
        // Arrange
        Category transport = GetCategory("Transporte");
        Category vehicle = GetCategory("Vehículo", "Mantenimiento");
        Subcategory tolls = transport.Subcategories.First();
        Budget transportBudget = GetBudget(transport);
        Budget vehicleBudget = GetBudget(vehicle);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(tolls, PaymentDate);
        transportBudget.AssignTransaction(transaction);
        transport.MoveSubcategory(tolls.Id, vehicle, TransactionCommandData.UtcNow);
        Seed(transaction, transportBudget, vehicleBudget);

        // Act
        await Reassign(transaction);

        // Assert
        CountIn(transportBudget, transaction).Should().Be(0);
        CountIn(vehicleBudget, transaction).Should().Be(1);
    }

    [Fact]
    public async Task Should_TakeItOutOfItsBudget_When_TransactionIsNoLongerPaid()
    {
        // Arrange: the budget counted a payment that was undone later
        Category transport = GetCategory("Transporte");
        Budget budget = GetBudget(transport);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(transport.Subcategories.First(), PaymentDate);
        budget.AssignTransaction(transaction);
        transaction.UndoPayment(TransactionCommandData.UtcNow);
        Seed(transaction, budget);

        // Act
        Result result = await Reassign(transaction);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CountIn(budget, transaction).Should().Be(0);
    }

    [Fact]
    public async Task Should_NotCountIt_When_CurrencyIsNotTheOneOfTheBudget()
    {
        // Arrange
        Category transport = GetCategory("Transporte");
        Budget budget = GetBudget(transport);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(
            transport.Subcategories.First(),
            PaymentDate,
            currencyCode: "EUR");
        Seed(transaction, budget);

        // Act
        Result result = await Reassign(transaction);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CountIn(budget, transaction).Should().Be(0);
    }

    [Fact]
    public async Task Should_Succeed_When_ThereIsNoBudget()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPaidTransaction(
            GetCategory("Transporte").Subcategories.First(),
            PaymentDate);
        Seed(transaction);

        // Act
        Result result = await Reassign(transaction);

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public async Task Should_NotUseTheBudgetOfOtherUser_When_ItHasTheSameCategory()
    {
        // Arrange
        Category transport = GetCategory("Transporte");
        Budget budget = GetBudget(transport, TransactionCommandData.OtherUserId);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(transport.Subcategories.First(), PaymentDate);
        Seed(transaction, budget);

        // Act
        await Reassign(transaction);

        // Assert
        CountIn(budget, transaction).Should().Be(0);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_TransactionDoesNotExist()
    {
        // Arrange
        _dbContext.Seed(c => c.Transactions);

        // Act
        Result result = await _handler.Handle(new ReassignTransactionBudgetCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotFound);
    }

    private Task<Result> Reassign(Transaction transaction) =>
        _handler.Handle(new ReassignTransactionBudgetCommand(transaction.Id), CancellationToken.None);

    private void Seed(Transaction transaction, params Budget[] budgets)
    {
        _dbContext.Seed(c => c.Transactions, transaction);
        _dbContext.Seed(c => c.Budgets, budgets);
    }

    private static int CountIn(Budget budget, Transaction transaction) =>
        budget.Periods.SelectMany(x => x.Transactions).Count(x => x.TransactionId == transaction.Id);

    private static Category GetCategory(string name, string subcategoryName = "Peajes") =>
        CategoryCommandData.GetCategory(TransactionCommandData.UserId, name, TransactionType.Expense, subcategoryName);

    private static Budget GetBudget(Category category, Guid? userId = null) => Budget.Create(
        userId ?? category.UserId,
        category,
        PaymentDate.Year,
        BudgetFrequency.Monthly,
        new Money(100m, Currency.Usd),
        TransactionCommandData.UtcNow,
        new BudgetPeriodService());
}
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionCommandData.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions;

internal static class TransactionCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);
    public const string Description = "Movement";

    public static Wallet GetWallet(Guid userId, string currencyCode = "USD", decimal initialBalance = 1000m) =>
        PaymentMethodCommandData.GetWallet(userId, initialBalance, currencyCode);

    // A credit expense, still pending
    public static Transaction GetPendingExpense(
        Subcategory subcategory,
        DateOnly transactionDate,
        decimal amount = 10m,
        string currencyCode = "USD") => Transaction.Create(
            subcategory.Category.UserId,
            Description,
            subcategory,
            transactionDate,
            transactionDate,
            new Money(amount, Currency.FromCode(currencyCode)),
            PaymentMethodCommandData.GetCreditMethod(subcategory.Category.UserId),
            null,
            UtcNow).Value;

    // Paid on its own date: a credit expense, or an income
    public static Transaction GetPaidTransaction(
        Subcategory subcategory,
        DateOnly paymentDate,
        decimal amount = 10m,
        string currencyCode = "USD")
    {
        Transaction transaction = GetPendingExpense(subcategory, paymentDate, amount, currencyCode);
        transaction.Pay(GetWallet(subcategory.Category.UserId, currencyCode), paymentDate, UtcNow);

        return transaction;
    }
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → errores de compilación `CS0234` y `CS0246` (`Budgets.ReassignTransaction`, `ReassignTransactionBudgetHandler`)

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Application/Budgets/AddTransaction/AddTransactionToBudgetCommand.cs
git rm src/Aurora.Coinly.Application/Budgets/AddTransaction/AddTransactionToBudgetHandler.cs
```

`src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.ReassignTransaction;

public sealed record ReassignTransactionBudgetCommand(Guid TransactionId) : ICommand;
```

`src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.ReassignTransaction;

// Leaves the transaction in the budget it belongs to now, or in none. Running it again, or in other order, gives the same result
internal sealed class ReassignTransactionBudgetHandler(
    ICoinlyDbContext dbContext) : ICommandHandler<ReassignTransactionBudgetCommand>
{
    public async Task<Result> Handle(
        ReassignTransactionBudgetCommand command,
        CancellationToken cancellationToken)
    {
        // Get transaction
        Transaction? transaction = await dbContext
            .Transactions
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .SingleOrDefaultAsync(x => x.Id == command.TransactionId, cancellationToken);

        if (transaction is null)
        {
            return Result.Fail(TransactionErrors.NotFound);
        }

        // Get the budgets that count it now and the one of its current category, if it is paid
        Guid categoryId = transaction.Subcategory.CategoryId;
        int? paymentYear = transaction.IsPaid ? transaction.PaymentDate!.Value.Year : null;

        List<Budget> budgets = await dbContext
            .Budgets
            .Include(x => x.Periods)
            .ThenInclude(x => x.Transactions)
            .AsSplitQuery()
            .Where(x =>
                x.UserId == transaction.UserId &&
                ((x.CategoryId == categoryId && x.Year == paymentYear) ||
                x.Periods.Any(p => p.Transactions.Any(t => t.TransactionId == transaction.Id))))
            .ToListAsync(cancellationToken);

        // Take it out of every budget; only the one of its category accepts it
        foreach (Budget budget in budgets)
        {
            budget.RemoveTransaction(transaction.Id);
            budget.AssignTransaction(transaction);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/Transactions/Process/UpdateBudgetOnTransactionPaidEventHandler.cs` (cambios):

```diff
@@ -1,21 +1,21 @@
-using Aurora.Coinly.Application.Budgets.AddTransaction;
+using Aurora.Coinly.Application.Budgets.ReassignTransaction;
 
 namespace Aurora.Coinly.Application.Transactions.Process;
 
 internal sealed class UpdateBudgetOnTransactionPaidEventHandler(
-    ICommandHandler<AddTransactionToBudgetCommand> handler) : IDomainEventHandler<TransactionPaidEvent>
+    ICommandHandler<ReassignTransactionBudgetCommand> handler) : IDomainEventHandler<TransactionPaidEvent>
 {
     public async Task Handle(
         TransactionPaidEvent notification,
         CancellationToken cancellationToken)
     {
-        var command = new AddTransactionToBudgetCommand(notification.TransactionId);
+        var command = new ReassignTransactionBudgetCommand(notification.TransactionId);
 
         Result result = await handler.Handle(command, cancellationToken);
 
         if (!result.IsSuccessful)
         {
-            throw new AuroraCoinlyException(nameof(AddTransactionToBudgetCommand), result.Error);
+            throw new AuroraCoinlyException(nameof(ReassignTransactionBudgetCommand), result.Error);
         }
     }
 }
```

`src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateBudgetOnTransactionUnpaidEventHandler.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.ReassignTransaction;

namespace Aurora.Coinly.Application.Transactions.UndoPayment;

internal sealed class UpdateBudgetOnTransactionUnpaidEventHandler(
    ICommandHandler<ReassignTransactionBudgetCommand> handler) : IDomainEventHandler<TransactionUnpaidEvent>
{
    public async Task Handle(
        TransactionUnpaidEvent notification,
        CancellationToken cancellationToken)
    {
        var command = new ReassignTransactionBudgetCommand(notification.TransactionId);

        Result result = await handler.Handle(command, cancellationToken);

        if (!result.IsSuccessful)
        {
            throw new AuroraCoinlyException(nameof(ReassignTransactionBudgetCommand), result.Error);
        }
    }
}
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 502 tests, 0 fallos

- [x] Commit: `Reassign a transaction to its budget instead of adding and removing it` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetCommand.cs
git add src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetHandler.cs
git add src/Aurora.Coinly.Application/Transactions/Process/UpdateBudgetOnTransactionPaidEventHandler.cs
git add src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateBudgetOnTransactionUnpaidEventHandler.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/ReassignTransaction/ReassignTransactionBudgetHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionCommandData.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Reassign a transaction to its budget instead of adding and removing it"
```

### Tarea 5: reemplazar los totales de un mes

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs`
- Test (crear): `test/Aurora.Coinly.Domain.UnitTests/Summary/MonthlySummaryTests.cs`

El resumen gana `SetTotals`. Sumar y restar se quitan en la tarea siguiente, cuando nadie los use.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Summary/MonthlySummaryTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.Summary;
using Aurora.Coinly.Domain.UnitTests.Users;

namespace Aurora.Coinly.Domain.UnitTests.Summary;

public class MonthlySummaryTests : BaseTest
{
    private const int Year = 2026;

    [Fact]
    public void Create_Should_ReturnTheTwelveMonthsInZero()
    {
        // Arrange
        var userId = UserData.GetUser().Id;

        // Act
        var summaries = MonthlySummary.Create(userId, Year, Currency.Eur.Code);

        // Assert
        summaries.Select(x => x.Month).Should().Equal(Enumerable.Range(1, 12));
        summaries.Should().OnlyContain(x =>
            x.UserId == userId &&
            x.Year == Year &&
            x.CurrencyCode == Currency.Eur.Code &&
            x.TotalIncome == 0m &&
            x.TotalExpense == 0m);
    }

    [Fact]
    public void SetTotals_Should_ReplaceThePreviousTotals()
    {
        // Arrange
        var summary = MonthlySummary.Create(UserData.GetUser().Id, Year, Currency.Usd.Code)[0];
        summary.SetTotals(500m, 100m);

        // Act
        summary.SetTotals(300m, 120.5m);

        // Assert
        summary.TotalIncome.Should().Be(300m);
        summary.TotalExpense.Should().Be(120.5m);
        summary.Balance.Should().Be(179.5m);
    }
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → errores de compilación `CS1061` (`MonthlySummary.SetTotals`)

- [x] Implementar

`src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs` (cambios):

```diff
@@ -39,6 +39,13 @@
         return summaries;
     }
 
+    // The totals are always the sum of what was paid that month, never a running count
+    public void SetTotals(decimal totalIncome, decimal totalExpense)
+    {
+        TotalIncome = totalIncome;
+        TotalExpense = totalExpense;
+    }
+
     public Result<MonthlySummary> ApplyTransaction(Transaction transaction)
     {
         if (!transaction.IsPaid)
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 504 tests, 0 fallos

- [x] Commit: `Let a monthly summary replace its totals` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs
git add test/Aurora.Coinly.Domain.UnitTests/Summary/MonthlySummaryTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Let a monthly summary replace its totals"
```

### Tarea 6: recalcular el resumen mensual desde lo pagado

**Skill:** `create-feature`

**Ficheros:**
- Borrar: `src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/Process/UpdateSummaryOnTransactionPaidEventHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateSummaryOnTransactionUnpaidEventHandler.cs`
- Modificar: `src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs`
- Borrar: `src/Aurora.Coinly.Domain/Summary/SummaryErrors.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Summary/RecalculateMonth/RecalculateMonthlySummaryHandlerTests.cs`

Vuelve a sumar en SQL lo pagado en el mes, una vez por moneda, y crea los meses que falten. Con `PreviousPaymentDate` recalcula también el mes del que salió (COI-13.2, COI-14.2).

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Summary/RecalculateMonth/RecalculateMonthlySummaryHandlerTests.cs` (nuevo):

```csharp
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
        expense.UndoPayment(TransactionCommandData.UtcNow);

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
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → errores de compilación `CS0234` y `CS0246` (`Summary.RecalculateMonth`, `RecalculateMonthlySummaryHandler`)

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionCommand.cs
git rm src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionHandler.cs
git rm src/Aurora.Coinly.Domain/Summary/SummaryErrors.cs
```

`src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Summary.RecalculateMonth;

public sealed record RecalculateMonthlySummaryCommand(
    Guid TransactionId,
    DateOnly? PreviousPaymentDate) : ICommand;
```

`src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Summary.RecalculateMonth;

// Adds up again the months a transaction touched. Running it again, or in other order, gives the same result
internal sealed class RecalculateMonthlySummaryHandler(
    ICoinlyDbContext dbContext) : ICommandHandler<RecalculateMonthlySummaryCommand>
{
    public async Task<Result> Handle(
        RecalculateMonthlySummaryCommand command,
        CancellationToken cancellationToken)
    {
        // Get transaction
        Transaction? transaction = await dbContext
            .Transactions
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == command.TransactionId, cancellationToken);

        if (transaction is null)
        {
            return Result.Fail(TransactionErrors.NotFound);
        }

        // Get the first day of the month it counts in now and of the one it counted in before
        DateOnly?[] paymentDates =
        [
            command.PreviousPaymentDate,
            transaction.IsPaid ? transaction.PaymentDate : null
        ];

        IEnumerable<IGrouping<int, DateOnly>> monthsByYear = paymentDates
            .OfType<DateOnly>()
            .Select(x => new DateOnly(x.Year, x.Month, 1))
            .Distinct()
            .GroupBy(x => x.Year);

        foreach (IGrouping<int, DateOnly> months in monthsByYear)
        {
            await RecalculateYear(transaction.UserId, months.Key, [.. months], cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }

    private async Task RecalculateYear(
        Guid userId,
        int year,
        List<DateOnly> months,
        CancellationToken cancellationToken)
    {
        List<MonthlySummary> summaries = await dbContext
            .MonthlySummaries
            .Where(x => x.UserId == userId && x.Year == year)
            .ToListAsync(cancellationToken);

        foreach (DateOnly month in months)
        {
            List<MonthTotal> totals = await GetMonthTotals(userId, month, cancellationToken);

            // A currency used for the first time in the year gets its twelve months
            foreach (string currencyCode in totals.Select(x => x.Currency.Code).Distinct())
            {
                if (!summaries.Exists(x => x.CurrencyCode == currencyCode))
                {
                    IList<MonthlySummary> newSummaries = MonthlySummary.Create(userId, year, currencyCode);
                    dbContext.MonthlySummaries.AddRange(newSummaries);
                    summaries.AddRange(newSummaries);
                }
            }

            foreach (MonthlySummary summary in summaries.Where(x => x.Month == month.Month))
            {
                summary.SetTotals(
                    GetTotal(totals, summary.CurrencyCode, TransactionType.Income),
                    GetTotal(totals, summary.CurrencyCode, TransactionType.Expense));
            }
        }
    }

    private async Task<List<MonthTotal>> GetMonthTotals(
        Guid userId,
        DateOnly month,
        CancellationToken cancellationToken)
    {
        DateOnly nextMonth = month.AddMonths(1);

        return await dbContext
            .Transactions
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.Status == TransactionStatus.Paid &&
                x.PaymentDate >= month &&
                x.PaymentDate < nextMonth)
            .GroupBy(x => new { x.Amount.Currency, x.Subcategory.Category.Type })
            .Select(g => new MonthTotal(g.Key.Currency, g.Key.Type, g.Sum(x => x.Amount.Amount)))
            .ToListAsync(cancellationToken);
    }

    private static decimal GetTotal(List<MonthTotal> totals, string currencyCode, TransactionType type) =>
        totals.Find(x => x.Currency.Code == currencyCode && x.Type == type)?.Amount ?? 0;

    private sealed record MonthTotal(Currency Currency, TransactionType Type, decimal Amount);
}
```

`src/Aurora.Coinly.Application/Transactions/Process/UpdateSummaryOnTransactionPaidEventHandler.cs` (cambios):

```diff
@@ -1,21 +1,21 @@
-using Aurora.Coinly.Application.Summary.AddTransaction;
+using Aurora.Coinly.Application.Summary.RecalculateMonth;
 
 namespace Aurora.Coinly.Application.Transactions.Process;
 
 internal sealed class UpdateSummaryOnTransactionPaidEventHandler(
-    ICommandHandler<AddSummaryTransactionCommand> handler) : IDomainEventHandler<TransactionPaidEvent>
+    ICommandHandler<RecalculateMonthlySummaryCommand> handler) : IDomainEventHandler<TransactionPaidEvent>
 {
     public async Task Handle(
         TransactionPaidEvent notification,
         CancellationToken cancellationToken)
     {
-        var command = new AddSummaryTransactionCommand(notification.TransactionId);
+        var command = new RecalculateMonthlySummaryCommand(notification.TransactionId, null);
 
         Result result = await handler.Handle(command, cancellationToken);
 
         if (!result.IsSuccessful)
         {
-            throw new AuroraCoinlyException(nameof(AddSummaryTransactionCommand), result.Error);
+            throw new AuroraCoinlyException(nameof(RecalculateMonthlySummaryCommand), result.Error);
         }
     }
 }
```

`src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateSummaryOnTransactionUnpaidEventHandler.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Summary.RecalculateMonth;

namespace Aurora.Coinly.Application.Transactions.UndoPayment;

internal sealed class UpdateSummaryOnTransactionUnpaidEventHandler(
    ICommandHandler<RecalculateMonthlySummaryCommand> handler) : IDomainEventHandler<TransactionUnpaidEvent>
{
    public async Task Handle(
        TransactionUnpaidEvent notification,
        CancellationToken cancellationToken)
    {
        var command = new RecalculateMonthlySummaryCommand(notification.TransactionId, notification.PaymentDate);

        Result result = await handler.Handle(command, cancellationToken);

        if (!result.IsSuccessful)
        {
            throw new AuroraCoinlyException(nameof(RecalculateMonthlySummaryCommand), result.Error);
        }
    }
}
```

`src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs` (completo):

```csharp
namespace Aurora.Coinly.Domain.Summary;

public sealed class MonthlySummary : BaseEntity
{
    public Guid UserId { get; private set; }
    public int Year { get; private set; }
    public int Month { get; private set; }
    public string CurrencyCode { get; private set; }
    public decimal TotalIncome { get; private set; }
    public decimal TotalExpense { get; private set; }
    public decimal Balance => TotalIncome - TotalExpense;

    private MonthlySummary() : base(Guid.NewGuid()) { }

    public static IList<MonthlySummary> Create(
        Guid userId,
        int year,
        string currencyCode)
    {
        List<MonthlySummary> summaries = [];

        for (int month = 1; month <= 12; month++)
        {
            MonthlySummary summary = new()
            {
                UserId = userId,
                Year = year,
                Month = month,
                CurrencyCode = currencyCode,
                TotalIncome = decimal.Zero,
                TotalExpense = decimal.Zero
            };

            summaries.Add(summary);
        }

        return summaries;
    }

    // The totals are always the sum of what was paid that month, never a running count
    public void SetTotals(decimal totalIncome, decimal totalExpense)
    {
        TotalIncome = totalIncome;
        TotalExpense = totalExpense;
    }
}
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 511 tests, 0 fallos

- [x] Commit: `Recalculate the monthly summary from the paid transactions` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryCommand.cs
git add src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryHandler.cs
git add src/Aurora.Coinly.Application/Transactions/Process/UpdateSummaryOnTransactionPaidEventHandler.cs
git add src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateSummaryOnTransactionUnpaidEventHandler.cs
git add src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs
git add test/Aurora.Coinly.Application.UnitTests/Summary/RecalculateMonth/RecalculateMonthlySummaryHandlerTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Recalculate the monthly summary from the paid transactions"
```

### Tarea 7: estados nuevos y una sola forma de registrar

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/TransactionStatus.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs`

Reescribe el agregado con la forma de dos constructores. `Create` recibe el tipo, el método o el wallet, y paga al momento lo que no es a crédito. **La solución deja de compilar aquí** y vuelve a hacerlo en la tarea 19. Desde aquí, **no arranques la API** hasta la tarea 20.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs` (completo):

```csharp
using Aurora.Coinly.Domain.UnitTests.Categories;
using Aurora.Coinly.Domain.UnitTests.Methods;
using Aurora.Coinly.Domain.UnitTests.Users;
using Aurora.Coinly.Domain.UnitTests.Wallets;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Transactions;

internal static class TransactionData
{
    public const string Description = "Description of the transaction";
    public static readonly Money Amount = new(10.0m, Currency.Usd);
    public const string? Notes = "Notes of the category";
    public static readonly DateOnly TransactionDate = new(2026, 3, 10);
    public static readonly DateTime CreatedOnUtc = new(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    public static Transaction GetTransaction(Category category, PaymentMethod paymentMethod) =>
        GetTransaction(category.Subcategories.First(), paymentMethod);

    public static Transaction GetTransaction(Subcategory subcategory, PaymentMethod paymentMethod) =>
        CreateTransaction(subcategory, paymentMethod, null).Value;

    public static Transaction GetPaidTransaction(TransactionType type, Wallet wallet) =>
        GetPaidTransaction(CategoryData.GetCategory(type).Subcategories.First(), wallet);

    // An income, or a credit expense already paid, applied to the wallet
    public static Transaction GetPaidTransaction(
        Subcategory subcategory,
        Wallet wallet,
        DateOnly? paymentDate = null,
        Money? amount = null)
    {
        DateOnly date = paymentDate ?? TransactionDate;

        if (subcategory.Type is TransactionType.Income)
        {
            return CreateTransaction(subcategory, null, wallet, date, amount).Value;
        }

        Transaction transaction = CreateTransaction(
            subcategory,
            PaymentMethodData.GetPaymentMethod(),
            null,
            date,
            amount).Value;

        transaction.Pay(wallet, date, CreatedOnUtc);

        return transaction;
    }

    public static Transaction GetPaidExpense(Subcategory subcategory, DateOnly paymentDate, Money? amount = null) =>
        GetPaidTransaction(subcategory, WalletData.GetWallet(amount ?? Amount, false), paymentDate, amount);

    public static Result<Transaction> CreateTransaction(
        Subcategory subcategory,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        DateOnly? transactionDate = null,
        Money? amount = null) => Transaction.Create(
            UserData.GetUser().Id,
            subcategory.Type,
            Description,
            subcategory,
            transactionDate ?? TransactionDate,
            amount ?? Amount,
            paymentMethod,
            wallet,
            Notes,
            CreatedOnUtc);
}
```

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` (completo):

```csharp
using Aurora.Coinly.Domain.Transactions.Events;
using Aurora.Coinly.Domain.UnitTests.Categories;
using Aurora.Coinly.Domain.UnitTests.Methods;
using Aurora.Coinly.Domain.UnitTests.Users;
using Aurora.Coinly.Domain.UnitTests.Wallets;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Transactions;

public class TransactionTests : BaseTest
{
    private static readonly DateOnly TransactionDate = TransactionData.TransactionDate;

    [Fact]
    public void Create_Should_LeaveItPending_WhenPaymentMethodIsCredit()
    {
        // Arrange
        var subcategory = GetSubcategory(TransactionType.Expense);
        var paymentMethod = PaymentMethodData.GetPaymentMethod();

        // Act
        var result = TransactionData.CreateTransaction(subcategory, paymentMethod, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        var transaction = result.Value;
        transaction.UserId.Should().NotBeEmpty();
        transaction.Description.Should().Be(TransactionData.Description);
        transaction.SubcategoryId.Should().Be(subcategory.Id);
        transaction.Type.Should().Be(TransactionType.Expense);
        transaction.TransactionDate.Should().Be(TransactionDate);
        transaction.MaxPaymentDate.Should().Be(paymentMethod.GetMaxPaymentDate(TransactionDate));
        transaction.MaxPaymentDate.Should().BeAfter(TransactionDate);
        transaction.Amount.Should().Be(TransactionData.Amount);
        transaction.PaymentMethodId.Should().Be(paymentMethod.Id);
        transaction.Notes.Should().Be(TransactionData.Notes);
        transaction.CreatedOnUtc.Should().Be(TransactionData.CreatedOnUtc);
        transaction.UpdatedOnUtc.Should().BeNull();
        AssertIsPending(transaction);
        transaction.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Create_Should_PayFromTheWalletOfTheMethod_WhenItIsImmediate()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);

        // Act
        var result = TransactionData.CreateTransaction(GetSubcategory(TransactionType.Expense), paymentMethod, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        AssertIsPaid(result.Value, wallet, TransactionDate, 90m);
        result.Value.PaymentMethodId.Should().Be(paymentMethod.Id);
        result.Value.MaxPaymentDate.Should().Be(TransactionDate);
    }

    [Fact]
    public void Create_Should_DepositInTheWallet_WhenTypeIsIncome()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = TransactionData.CreateTransaction(GetSubcategory(TransactionType.Income), null, wallet);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        AssertIsPaid(result.Value, wallet, TransactionDate, 110m);
        result.Value.PaymentMethodId.Should().BeNull();
    }

    [Fact]
    public void Create_Should_TrimDescription()
    {
        // Act
        var result = CreateIncome("  Salary  ");

        // Assert
        result.Value.Description.Should().Be("Salary");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_Fail_WhenDescriptionIsEmpty(string description)
    {
        // Act
        var result = CreateIncome(description);

        // Assert
        AssertFails(result, TransactionErrors.DescriptionRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenDescriptionIsTooLong()
    {
        // Act
        var result = CreateIncome(new string('a', Transaction.MaxDescriptionLength + 1));

        // Assert
        AssertFails(result, TransactionErrors.DescriptionTooLong);
    }

    [Theory]
    [InlineData(TransactionType.Income, TransactionType.Expense)]
    [InlineData(TransactionType.Expense, TransactionType.Income)]
    public void Create_Should_Fail_WhenSubcategoryIsOfTheOtherType(TransactionType type, TransactionType subcategoryType)
    {
        // Act
        var result = Create(type, GetSubcategory(subcategoryType), null, TransactionData.Description);

        // Assert
        AssertFails(result, CategoryErrors.InvalidType);
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryIsArchived()
    {
        // Act
        var result = TransactionData.CreateTransaction(
            GetArchivedSubcategory(),
            PaymentMethodData.GetPaymentMethod(),
            null);

        // Assert
        AssertFails(result, CategoryErrors.SubcategoryIsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenCategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        category.Archive(CategoryData.UpdatedOnUtc);

        // Act
        var result = TransactionData.CreateTransaction(
            category.Subcategories.First(),
            PaymentMethodData.GetPaymentMethod(),
            null);

        // Assert
        AssertFails(result, CategoryErrors.IsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenPaymentSourceIsNotTheOneOfItsType()
    {
        // Arrange
        var expense = GetSubcategory(TransactionType.Expense);
        var income = GetSubcategory(TransactionType.Income);
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var wallet = WalletData.GetWallet();

        // Act & Assert
        AssertFails(TransactionData.CreateTransaction(expense, null, null), TransactionErrors.PaymentMethodRequired);
        AssertFails(TransactionData.CreateTransaction(expense, paymentMethod, wallet), TransactionErrors.WalletNotAllowed);
        AssertFails(TransactionData.CreateTransaction(income, null, null), TransactionErrors.WalletRequired);
        AssertFails(TransactionData.CreateTransaction(income, paymentMethod, wallet), TransactionErrors.PaymentMethodNotAllowed);
        wallet.Balance.Should().Be(WalletData.InitialBalance);
    }

    [Fact]
    public void Create_Should_Fail_WhenPaymentMethodIsArchived()
    {
        // Act
        var result = TransactionData.CreateTransaction(
            GetSubcategory(TransactionType.Expense),
            GetArchivedMethod(),
            null);

        // Assert
        AssertFails(result, PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenWalletIsArchived()
    {
        // Act
        var result = TransactionData.CreateTransaction(
            GetSubcategory(TransactionType.Income),
            null,
            WalletData.GetArchivedWallet());

        // Assert
        AssertFails(result, WalletErrors.IsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenImmediateMethodHasNoFunds()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();

        // Act
        var result = TransactionData.CreateTransaction(
            GetSubcategory(TransactionType.Expense),
            PaymentMethodData.GetImmediatePaymentMethod(wallet),
            null);

        // Assert
        AssertFails(result, WalletErrors.InsufficientFunds);
        wallet.Balance.IsZero().Should().BeTrue();
        wallet.Operations.Should().ContainSingle();
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public void Create_Should_Fail_WhenWalletHasOtherCurrency(TransactionType type)
    {
        // Arrange
        var wallet = WalletData.GetWallet(new Money(100m, Currency.Eur), false);
        var isIncome = type is TransactionType.Income;

        // Act
        var result = TransactionData.CreateTransaction(
            GetSubcategory(type),
            isIncome ? null : PaymentMethodData.GetImmediatePaymentMethod(wallet),
            isIncome ? wallet : null);

        // Assert
        AssertFails(result, WalletErrors.CurrenciesNotMatch);
        wallet.Operations.Should().ContainSingle();
    }

    [Fact]
    public void Pay_Should_TakeTheMoneyFromTheWallet_WhenExpenseIsPending()
    {
        // Arrange
        var transaction = GetPendingExpense();
        var wallet = WalletData.GetWallet();
        var paymentDate = TransactionDate.AddDays(3);

        // Act
        var result = transaction.Pay(wallet, paymentDate, TransactionData.CreatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        AssertIsPaid(transaction, wallet, paymentDate, 90m);
    }

    [Fact]
    public void Pay_Should_Fail_WhenItIsAlreadyPaid()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);

        // Act
        var result = transaction.Pay(wallet, TransactionDate, TransactionData.UpdatedOnUtc);

        // Assert
        AssertFails(result, TransactionErrors.NotPending);
        wallet.Balance.Amount.Should().Be(90m);
    }

    [Fact]
    public void Pay_Should_Succeed_WhenPaymentMethodWasArchivedLater()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = GetPendingExpense(paymentMethod);
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Act
        var result = transaction.Pay(WalletData.GetWallet(), TransactionDate, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.IsPaid.Should().BeTrue();
        transaction.PaymentMethodId.Should().Be(paymentMethod.Id);
    }

    [Fact]
    public void Pay_Should_LeaveNegativeBalance_WhenWalletAllowsNegative()
    {
        // Arrange
        var wallet = WalletData.GetWallet(new Money(5m, Currency.Usd), true);

        // Act
        var result = GetPendingExpense().Pay(wallet, TransactionDate, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Should().Be(new Money(-5m, Currency.Usd));
    }

    [Fact]
    public void Pay_Should_ChangeNothing_WhenWalletDoesNotAcceptIt()
    {
        AssertPaymentFails(WalletData.GetWallet(new Money(5m, Currency.Usd), false), WalletErrors.InsufficientFunds);
        AssertPaymentFails(WalletData.GetWallet(new Money(100m, Currency.Eur), false), WalletErrors.CurrenciesNotMatch);
        AssertPaymentFails(WalletData.GetSavingsWallet(), WalletErrors.SavingsCannotPay);
        AssertPaymentFails(WalletData.GetArchivedWallet(), WalletErrors.IsArchived);
    }

    [Fact]
    public void Pay_Should_ChangeNothing_WhenPaymentDateIsBeforeTransactionDate()
    {
        // Arrange
        var transaction = GetPendingExpense();
        var wallet = WalletData.GetWallet();

        // Act
        var result = transaction.Pay(wallet, TransactionDate.AddDays(-1), TransactionData.UpdatedOnUtc);

        // Assert
        AssertFails(result, TransactionErrors.InvalidPaymentDate(TransactionDate));
        AssertIsPending(transaction);
        wallet.Balance.Should().Be(WalletData.InitialBalance);
    }

    private static void AssertPaymentFails(Wallet wallet, BaseError error)
    {
        var transaction = GetPendingExpense();
        var balance = wallet.Balance;
        var operations = wallet.Operations.Count;

        AssertFails(transaction.Pay(wallet, TransactionDate, TransactionData.UpdatedOnUtc), error);

        AssertIsPending(transaction);
        transaction.DomainEvents.Should().BeEmpty();
        wallet.Balance.Should().Be(balance);
        wallet.Operations.Should().HaveCount(operations);
    }

    private static void AssertIsPending(Transaction transaction)
    {
        transaction.Status.Should().Be(TransactionStatus.Pending);
        transaction.PaymentDate.Should().BeNull();
        transaction.PaidOnUtc.Should().BeNull();
        transaction.WalletId.Should().BeNull();
    }

    private static void AssertIsPaid(
        Transaction transaction,
        Wallet wallet,
        DateOnly paymentDate,
        decimal expectedBalance,
        DateTime? paidOnUtc = null)
    {
        transaction.Status.Should().Be(TransactionStatus.Paid);
        transaction.IsPaid.Should().BeTrue();
        transaction.PaymentDate.Should().Be(paymentDate);
        transaction.PaidOnUtc.Should().Be(paidOnUtc ?? TransactionData.CreatedOnUtc);
        transaction.WalletId.Should().Be(wallet.Id);
        wallet.Balance.Amount.Should().Be(expectedBalance);
        wallet.Operations.Should().ContainSingle(x => x.TransactionId == transaction.Id && x.Date == paymentDate);
        AssertDomainEventWasPublished<TransactionPaidEvent>(transaction).TransactionId.Should().Be(transaction.Id);
    }

    private static void AssertFails(Result<Transaction> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }

    private static Result<Transaction> CreateIncome(string description) =>
        Create(TransactionType.Income, GetSubcategory(TransactionType.Income), WalletData.GetWallet(), description);

    private static Result<Transaction> Create(
        TransactionType type,
        Subcategory subcategory,
        Wallet? wallet,
        string description) => Transaction.Create(
            UserData.GetUser().Id,
            type,
            description,
            subcategory,
            TransactionDate,
            TransactionData.Amount,
            null,
            wallet,
            TransactionData.Notes,
            TransactionData.CreatedOnUtc);

    private static Transaction GetPendingExpense() => GetPendingExpense(PaymentMethodData.GetPaymentMethod());

    private static Transaction GetPendingExpense(PaymentMethod paymentMethod) =>
        TransactionData.GetTransaction(CategoryData.GetCategory(), paymentMethod);

    private static Subcategory GetSubcategory(TransactionType type) => CategoryData.GetCategory(type).Subcategories.First();

    private static Subcategory GetArchivedSubcategory()
    {
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();
        category.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        return subcategory;
    }

    private static PaymentMethod GetArchivedMethod()
    {
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        return paymentMethod;
    }
}
```

`test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs` (cambios):

```diff
@@ -270,15 +270,13 @@
     {
         // Arrange
         var wallet = GetWallet(type);
-        var income = GetTransaction(TransactionType.Income);
 
         // Act
-        var result = income.Pay(wallet, OperationDate, WalletData.UpdatedOnUtc);
+        var income = TransactionData.GetPaidTransaction(TransactionType.Income, wallet);
 
         // Assert
-        result.IsSuccessful.Should().BeTrue();
         wallet.Balance.Should().Be(new Money(110.0m, Currency.Usd));
-        wallet.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
+        wallet.UpdatedOnUtc.Should().Be(TransactionData.CreatedOnUtc);
 
         var operation = wallet.Operations.Last();
         operation.Type.Should().Be(WalletHistoryType.Income);
@@ -296,7 +294,7 @@
         var wallet = WalletData.GetWallet();
 
         // Act
-        var result = wallet.Deposit(GetTransaction(TransactionType.Income), WalletData.UpdatedOnUtc);
+        var result = wallet.Deposit(GetPendingExpense(), WalletData.UpdatedOnUtc);
 
         // Assert
         result.IsSuccessful.Should().BeFalse();
@@ -308,7 +306,7 @@
     {
         // Arrange
         var wallet = WalletData.GetWallet();
-        var expense = GetTransaction(TransactionType.Expense);
+        var expense = GetPendingExpense();
 
         // Act
         var result = expense.Pay(wallet, OperationDate, WalletData.UpdatedOnUtc);
@@ -331,7 +329,7 @@
         var wallet = WalletData.GetWallet();
 
         // Act
-        var result = wallet.Withdraw(GetTransaction(TransactionType.Expense), WalletData.UpdatedOnUtc);
+        var result = wallet.Withdraw(GetPendingExpense(), WalletData.UpdatedOnUtc);
 
         // Assert
         result.IsSuccessful.Should().BeFalse();
@@ -426,10 +424,9 @@
     {
         // Arrange
         var wallet = WalletData.GetWallet();
-        var transaction = TransactionData.GetTransaction(CategoryData.GetCategory(), PaymentMethodData.GetPaymentMethod());
 
         // Act
-        var result = wallet.Revert(transaction, WalletHistoryType.Voided, RevertedOn, WalletData.UpdatedOnUtc);
+        var result = wallet.Revert(GetPendingExpense(), WalletHistoryType.Voided, RevertedOn, WalletData.UpdatedOnUtc);
 
         // Assert
         result.IsSuccessful.Should().BeFalse();
@@ -442,10 +439,11 @@
     {
         // Arrange
         var wallet = WalletData.GetWallet();
-        GetTransaction(TransactionType.Income).Pay(wallet, OperationDate.AddDays(5), WalletData.UpdatedOnUtc);
+        var subcategory = CategoryData.GetCategory(TransactionType.Income).Subcategories.First();
+        TransactionData.GetPaidTransaction(subcategory, wallet, OperationDate.AddDays(5));
 
         // Act
-        GetTransaction(TransactionType.Income).Pay(wallet, OperationDate, WalletData.UpdatedOnUtc);
+        TransactionData.GetPaidTransaction(subcategory, wallet, OperationDate);
 
         // Assert
         wallet.Operations.Last().Date.Should().Be(OperationDate);
@@ -714,7 +712,7 @@
     {
         // Arrange: a payment leaves the wallet with the given balance
         var wallet = WalletData.GetWallet(new Money((decimal)balance + TransactionData.Amount.Amount, Currency.Usd), true);
-        GetTransaction(TransactionType.Expense).Pay(wallet, OperationDate, WalletData.CreatedOnUtc);
+        GetPendingExpense().Pay(wallet, OperationDate, WalletData.CreatedOnUtc);
 
         // Act
         bool canBeArchived = wallet.CanBeArchived();
@@ -867,10 +865,8 @@
         wallet.Operations.Should().ContainSingle();
     }
 
-    private static Transaction GetTransaction(TransactionType type) => TransactionData.CreateTransaction(
-        CategoryData.GetCategory(type).Subcategories.First(),
-        null,
-        WalletData.OpenedOn).Value;
+    private static Transaction GetPendingExpense() =>
+        TransactionData.GetTransaction(CategoryData.GetCategory(), PaymentMethodData.GetPaymentMethod());
 
     private static void AssertHistoryAddsUpToBalance(Wallet wallet) =>
         wallet.Operations.Sum(x => x.Amount.Amount).Should().Be(wallet.Balance.Amount);
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → errores de compilación `CS1501` (`Transaction.Create` con 10 argumentos), `CS0117` (los errores nuevos de `TransactionErrors`) y `CS1061` (`UpdatedOnUtc`)

- [x] Implementar

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (completo):

```csharp
using Aurora.Coinly.Domain.Categories;
using Aurora.Coinly.Domain.Methods;
using Aurora.Coinly.Domain.Transactions.Events;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.Transactions;

public sealed class Transaction : BaseEntity
{
    public const int MaxDescriptionLength = 100;
    public const int MaxNotesLength = 1000;

    public Guid UserId { get; private set; }
    public string Description { get; private set; }
    public Guid SubcategoryId { get; private set; }
    public DateOnly TransactionDate { get; private set; }
    public DateOnly MaxPaymentDate { get; private set; }
    public DateOnly? PaymentDate { get; private set; }
    public TransactionType Type => Subcategory.Type;
    public bool IsPaid => Status == TransactionStatus.Paid;
    public Money Amount { get; private set; }
    public Guid? PaymentMethodId { get; private set; }
    public Guid? WalletId { get; private set; }
    public TransactionStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public DateTime? PaidOnUtc { get; private set; }
    public DateTime? VoidedOnUtc { get; private set; }
    public Subcategory Subcategory { get; private set; } = null!;
    public PaymentMethod? PaymentMethod { get; private set; }
    public Wallet? Wallet { get; private set; }

    private Transaction() : base(Guid.Empty) { } // EF Core

    private Transaction(
        Guid id,
        Guid userId,
        string description,
        Subcategory subcategory,
        DateOnly transactionDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        string? notes,
        DateTime createdOnUtc) : base(id)
    {
        UserId = userId;
        Description = description;
        Notes = notes;
        CreatedOnUtc = createdOnUtc;
        Status = TransactionStatus.Planned;
        SetSubcategory(subcategory);
        SetPaymentData(transactionDate, amount, paymentMethod, wallet);
    }

    // Registers something that already happened: it is left paid, or pending when a credit method is used
    public static Result<Transaction> Create(
        Guid userId,
        TransactionType type,
        string description,
        Subcategory subcategory,
        DateOnly transactionDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        string? notes,
        DateTime createdOnUtc)
    {
        BaseError? error = ValidateDescription(description)
            ?? ValidateSubcategory(type, subcategory)
            ?? ValidatePaymentSource(type, paymentMethod, wallet, isRequired: true)
            ?? ValidateIsActive(paymentMethod, wallet);

        if (error is not null)
        {
            return Result.Fail<Transaction>(error);
        }

        Transaction transaction = new(
            Guid.NewGuid(),
            userId,
            description.Trim(),
            subcategory,
            transactionDate,
            amount,
            paymentMethod,
            wallet,
            notes,
            createdOnUtc);

        return transaction.Settle(transactionDate, amount, paymentMethod, wallet, createdOnUtc);
    }

    public Result<Transaction> Pay(Wallet wallet, DateOnly paymentDate, DateTime paidOnUtc)
    {
        if (Status is not TransactionStatus.Pending)
        {
            return Result.Fail<Transaction>(TransactionErrors.NotPending);
        }

        BaseError? error = ValidateMovement(wallet, Amount);
        if (error is not null)
        {
            return Result.Fail<Transaction>(error);
        }

        if (paymentDate < TransactionDate)
        {
            return Result.Fail<Transaction>(TransactionErrors.InvalidPaymentDate(TransactionDate));
        }

        ApplyPayment(wallet, paymentDate, paidOnUtc);

        return this;
    }

    // A credit expense waits for its payment; an immediate one is paid from the wallet of its method, and an income in its own
    private Result<Transaction> Settle(
        DateOnly transactionDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        DateTime settledOnUtc)
    {
        if (paymentMethod?.Type is PaymentMethodType.Credit)
        {
            SetPaymentData(transactionDate, amount, paymentMethod, null);
            MaxPaymentDate = paymentMethod.GetMaxPaymentDate(transactionDate);
            Status = TransactionStatus.Pending;

            return this;
        }

        Wallet? payingWallet = paymentMethod is null ? wallet : paymentMethod.Wallet;
        BaseError? error = payingWallet is null
            ? PaymentMethodErrors.WalletRequired
            : ValidateMovement(payingWallet, amount);

        if (error is not null)
        {
            return Result.Fail<Transaction>(error);
        }

        SetPaymentData(transactionDate, amount, paymentMethod, wallet);
        ApplyPayment(payingWallet!, transactionDate, settledOnUtc);

        return this;
    }

    private void ApplyPayment(Wallet wallet, DateOnly paymentDate, DateTime paidOnUtc)
    {
        Status = TransactionStatus.Paid;
        PaymentDate = paymentDate;
        PaidOnUtc = paidOnUtc;
        WalletId = wallet.Id;
        Wallet = wallet;

        if (Type is TransactionType.Income)
        {
            wallet.Deposit(this, paidOnUtc);
        }
        else
        {
            wallet.Withdraw(this, paidOnUtc);
        }

        AddDomainEvent(new TransactionPaidEvent(Id));
    }

    private void SetSubcategory(Subcategory subcategory)
    {
        SubcategoryId = subcategory.Id;
        Subcategory = subcategory;
    }

    private void SetPaymentData(
        DateOnly transactionDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet)
    {
        TransactionDate = transactionDate;
        MaxPaymentDate = transactionDate;
        Amount = amount;
        PaymentMethodId = paymentMethod?.Id;
        PaymentMethod = paymentMethod;
        WalletId = wallet?.Id;
        Wallet = wallet;
    }

    private BaseError? ValidateMovement(Wallet wallet, Money amount) => Type is TransactionType.Income
        ? wallet.ValidateDeposit(amount)
        : wallet.ValidateWithdrawal(amount);

    private static BaseError? ValidateDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return TransactionErrors.DescriptionRequired;
        }

        return description.Trim().Length > MaxDescriptionLength ? TransactionErrors.DescriptionTooLong : null;
    }

    private static BaseError? ValidateSubcategory(TransactionType type, Subcategory subcategory)
    {
        if (subcategory.Type != type)
        {
            return CategoryErrors.InvalidType;
        }

        if (subcategory.Category.IsArchived)
        {
            return CategoryErrors.IsArchived;
        }

        return subcategory.IsArchived ? CategoryErrors.SubcategoryIsArchived : null;
    }

    // An expense goes with a payment method and an income with a wallet, never the other way around
    private static BaseError? ValidatePaymentSource(
        TransactionType type,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        bool isRequired)
    {
        if (type is TransactionType.Income)
        {
            if (paymentMethod is not null)
            {
                return TransactionErrors.PaymentMethodNotAllowed;
            }

            return wallet is null && isRequired ? TransactionErrors.WalletRequired : null;
        }

        if (wallet is not null)
        {
            return TransactionErrors.WalletNotAllowed;
        }

        return paymentMethod is null && isRequired ? TransactionErrors.PaymentMethodRequired : null;
    }

    private static BaseError? ValidateIsActive(PaymentMethod? paymentMethod, Wallet? wallet)
    {
        if (paymentMethod?.IsArchived is true)
        {
            return PaymentMethodErrors.IsArchived;
        }

        return wallet?.IsArchived is true ? WalletErrors.IsArchived : null;
    }
}
```

`src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs` (completo):

```csharp
namespace Aurora.Coinly.Domain.Transactions;

public static class TransactionErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "Transaction.NotFound",
        "The transaction with the specified identifier was not found");

    public static readonly BaseError DescriptionRequired = BaseError.Validation(
        "Transaction.DescriptionRequired",
        "The transaction description is required");

    public static readonly BaseError DescriptionTooLong = BaseError.Validation(
        "Transaction.DescriptionTooLong",
        "The transaction description exceeds the maximum length");

    public static readonly BaseError PaymentMethodRequired = BaseError.Validation(
        "Transaction.PaymentMethodRequired",
        "An expense needs a payment method");

    public static readonly BaseError WalletRequired = BaseError.Validation(
        "Transaction.WalletRequired",
        "An income needs a wallet");

    public static readonly BaseError PaymentMethodNotAllowed = BaseError.Validation(
        "Transaction.PaymentMethodNotAllowed",
        "An income goes with a wallet, not with a payment method");

    public static readonly BaseError WalletNotAllowed = BaseError.Validation(
        "Transaction.WalletNotAllowed",
        "An expense goes with a payment method, not with a wallet");

    public static BaseError InvalidPaymentDate(DateOnly transactionDate) => BaseError.Validation(
        "Transaction.InvalidPaymentDate",
        $"Payment date must be greater than or equal to the '{transactionDate}'");

    public static readonly BaseError NotPending = BaseError.Validation(
        "Transaction.NotPending",
        "The transaction is not in pending status");

    public static readonly BaseError NotPaid = BaseError.Validation(
        "Transaction.NotPaid",
        "The transaction is not in paid status");
}
```

`src/Aurora.Coinly.Domain/Transactions/TransactionStatus.cs` (cambios):

```diff
@@ -2,7 +2,8 @@
 
 public enum TransactionStatus
 {
+    Planned,
     Pending,
     Paid,
-    Removed
+    Voided
 }
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → 311 tests, 0 fallos

- [x] Commit: `Give Transaction its new states and a single way to register it` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Transactions/Transaction.cs
git add src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs
git add src/Aurora.Coinly.Domain/Transactions/TransactionStatus.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Give Transaction its new states and a single way to register it"
```

### Tarea 8: anular y deshacer un pago en Domain

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`

Las dos devuelven el dinero con `Wallet.Revert` y lanzan `TransactionUnpaidEvent` solo si la transacción estaba pagada (COI-13.1, COI-13.3, COI-13.4, COI-14.1, COI-14.4).

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` (cambios):

```diff
@@ -10,6 +10,7 @@
 public class TransactionTests : BaseTest
 {
     private static readonly DateOnly TransactionDate = TransactionData.TransactionDate;
+    private static readonly DateOnly RevertedOn = new(2026, 3, 15);
 
     [Fact]
     public void Create_Should_LeaveItPending_WhenPaymentMethodIsCredit()
@@ -314,6 +315,211 @@
         wallet.Balance.Should().Be(WalletData.InitialBalance);
     }
 
+    [Theory]
+    [InlineData(TransactionType.Income)]
+    [InlineData(TransactionType.Expense)]
+    public void Void_Should_PutTheMoneyBack_WhenItIsPaid(TransactionType type)
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var transaction = TransactionData.GetPaidTransaction(type, wallet);
+
+        // Act
+        var result = transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.Status.Should().Be(TransactionStatus.Voided);
+        transaction.VoidedOnUtc.Should().Be(TransactionData.UpdatedOnUtc);
+        transaction.PaymentDate.Should().Be(TransactionDate);
+        transaction.WalletId.Should().Be(wallet.Id);
+        wallet.Balance.Should().Be(WalletData.InitialBalance);
+        wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.Voided && x.Date == RevertedOn);
+        AssertUnpaidEvent(transaction);
+    }
+
+    [Fact]
+    public void Void_Should_MoveNoMoney_WhenItIsPending()
+    {
+        // Arrange
+        var transaction = GetPendingExpense();
+
+        // Act
+        var result = transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.Status.Should().Be(TransactionStatus.Voided);
+        transaction.VoidedOnUtc.Should().Be(TransactionData.UpdatedOnUtc);
+        transaction.DomainEvents.Should().BeEmpty();
+    }
+
+    [Fact]
+    public void Void_Should_BeFinal()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);
+        transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Act & Assert
+        AssertFails(transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc), TransactionErrors.IsVoided);
+        AssertFails(transaction.Pay(wallet, TransactionDate, TransactionData.UpdatedOnUtc), TransactionErrors.NotPending);
+        AssertFails(transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc), TransactionErrors.NotPaid);
+        wallet.Balance.Should().Be(WalletData.InitialBalance);
+    }
+
+    [Fact]
+    public void Void_Should_ChangeNothing_WhenTheIncomeWasAlreadySpent()
+    {
+        // Arrange
+        var wallet = WalletData.GetEmptyWallet();
+        var transaction = TransactionData.GetPaidTransaction(TransactionType.Income, wallet);
+        wallet.AdjustBalance(new Money(5m, Currency.Usd), null, RevertedOn, TransactionData.UpdatedOnUtc);
+        transaction.ClearDomainEvents();
+
+        // Act
+        var result = transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        AssertFails(result, WalletErrors.InsufficientFunds);
+        transaction.IsPaid.Should().BeTrue();
+        transaction.VoidedOnUtc.Should().BeNull();
+        transaction.DomainEvents.Should().BeEmpty();
+        wallet.Balance.Amount.Should().Be(5m);
+    }
+
+    [Fact]
+    public void Void_Should_ChangeNothing_WhenWalletIsArchived()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet(TransactionData.Amount, false);
+        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);
+        wallet.Archive(WalletData.UpdatedOnUtc);
+
+        // Act
+        var result = transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        AssertFails(result, WalletErrors.IsArchived);
+        transaction.IsPaid.Should().BeTrue();
+    }
+
+    [Fact]
+    public void UndoPayment_Should_LeaveItPendingAndPutTheMoneyBack()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var transaction = GetPendingExpense();
+        var maxPaymentDate = transaction.MaxPaymentDate;
+        transaction.Pay(wallet, TransactionDate, TransactionData.CreatedOnUtc);
+
+        // Act
+        var result = transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        AssertIsPending(transaction);
+        transaction.MaxPaymentDate.Should().Be(maxPaymentDate);
+        transaction.UpdatedOnUtc.Should().Be(TransactionData.UpdatedOnUtc);
+        wallet.Balance.Should().Be(WalletData.InitialBalance);
+        wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.PaymentUndone && x.Date == RevertedOn);
+        AssertUnpaidEvent(transaction);
+    }
+
+    [Fact]
+    public void UndoPayment_Should_LetItBePaidAgainFromOtherWallet()
+    {
+        // Arrange
+        var wrongWallet = WalletData.GetWallet();
+        var rightWallet = WalletData.GetWallet();
+        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wrongWallet);
+        transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Act
+        var result = transaction.Pay(rightWallet, RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.WalletId.Should().Be(rightWallet.Id);
+        transaction.PaymentDate.Should().Be(RevertedOn);
+        wrongWallet.Balance.Should().Be(WalletData.InitialBalance);
+        rightWallet.Balance.Amount.Should().Be(90m);
+    }
+
+    [Fact]
+    public void UndoPayment_Should_Succeed_WhenPaymentMethodWasArchivedLater()
+    {
+        // Arrange
+        var paymentMethod = PaymentMethodData.GetPaymentMethod();
+        var transaction = GetPendingExpense(paymentMethod);
+        transaction.Pay(WalletData.GetWallet(), TransactionDate, TransactionData.CreatedOnUtc);
+        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);
+
+        // Act
+        var result = transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+    }
+
+    [Fact]
+    public void UndoPayment_Should_Fail_WhenItIsNotPaid()
+    {
+        // Act
+        var result = GetPendingExpense().UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        AssertFails(result, TransactionErrors.NotPaid);
+    }
+
+    [Theory]
+    [InlineData(TransactionType.Income)]
+    [InlineData(TransactionType.Expense)]
+    public void UndoPayment_Should_Fail_WhenItWasNotACreditExpense(TransactionType type)
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var isIncome = type is TransactionType.Income;
+        var transaction = TransactionData.CreateTransaction(
+            GetSubcategory(type),
+            isIncome ? null : PaymentMethodData.GetImmediatePaymentMethod(wallet),
+            isIncome ? wallet : null).Value;
+        var balance = wallet.Balance;
+
+        // Act
+        var result = transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        AssertFails(result, TransactionErrors.PaymentNotReversible);
+        transaction.IsPaid.Should().BeTrue();
+        wallet.Balance.Should().Be(balance);
+    }
+
+    [Fact]
+    public void UndoPayment_Should_ChangeNothing_WhenWalletIsArchived()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet(TransactionData.Amount, false);
+        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);
+        wallet.Archive(WalletData.UpdatedOnUtc);
+
+        // Act
+        var result = transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        AssertFails(result, WalletErrors.IsArchived);
+        transaction.IsPaid.Should().BeTrue();
+        transaction.WalletId.Should().Be(wallet.Id);
+    }
+
+    private static void AssertUnpaidEvent(Transaction transaction)
+    {
+        var domainEvent = AssertDomainEventWasPublished<TransactionUnpaidEvent>(transaction);
+        domainEvent.TransactionId.Should().Be(transaction.Id);
+        domainEvent.PaymentDate.Should().Be(TransactionDate);
+    }
+
     private static void AssertPaymentFails(Wallet wallet, BaseError error)
     {
         var transaction = GetPendingExpense();
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → errores de compilación `CS1061` (`UndoPayment` y `Void`, que la tarea 7 dejó fuera del agregado)

- [x] Implementar

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (cambios):

```diff
@@ -115,6 +115,68 @@
         return this;
     }
 
+    // Needs Wallet loaded when it is paid
+    public Result<Transaction> Void(DateOnly voidedOn, DateTime voidedOnUtc)
+    {
+        if (Status is TransactionStatus.Planned)
+        {
+            return Result.Fail<Transaction>(TransactionErrors.IsPlanned);
+        }
+
+        if (Status is TransactionStatus.Voided)
+        {
+            return Result.Fail<Transaction>(TransactionErrors.IsVoided);
+        }
+
+        if (IsPaid)
+        {
+            Result<Wallet> result = Wallet!.Revert(this, WalletHistoryType.Voided, voidedOn, voidedOnUtc);
+            if (!result.IsSuccessful)
+            {
+                return Result.Fail<Transaction>(result.Error);
+            }
+
+            AddDomainEvent(new TransactionUnpaidEvent(Id, PaymentDate!.Value));
+        }
+
+        // It keeps its wallet and payment date, so it can still be found by them
+        Status = TransactionStatus.Voided;
+        VoidedOnUtc = voidedOnUtc;
+
+        return this;
+    }
+
+    // Needs Wallet and PaymentMethod loaded
+    public Result<Transaction> UndoPayment(DateOnly undoneOn, DateTime updatedOnUtc)
+    {
+        if (!IsPaid)
+        {
+            return Result.Fail<Transaction>(TransactionErrors.NotPaid);
+        }
+
+        if (PaymentMethod?.Type is not PaymentMethodType.Credit)
+        {
+            return Result.Fail<Transaction>(TransactionErrors.PaymentNotReversible);
+        }
+
+        Result<Wallet> result = Wallet!.Revert(this, WalletHistoryType.PaymentUndone, undoneOn, updatedOnUtc);
+        if (!result.IsSuccessful)
+        {
+            return Result.Fail<Transaction>(result.Error);
+        }
+
+        AddDomainEvent(new TransactionUnpaidEvent(Id, PaymentDate!.Value));
+
+        Status = TransactionStatus.Pending;
+        PaymentDate = null;
+        PaidOnUtc = null;
+        WalletId = null;
+        Wallet = null;
+        UpdatedOnUtc = updatedOnUtc;
+
+        return this;
+    }
+
     // A credit expense waits for its payment; an immediate one is paid from the wallet of its method, and an income in its own
     private Result<Transaction> Settle(
         DateOnly transactionDate,
```

`src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs` (cambios):

```diff
@@ -41,4 +41,16 @@
     public static readonly BaseError NotPaid = BaseError.Validation(
         "Transaction.NotPaid",
         "The transaction is not in paid status");
+
+    public static readonly BaseError PaymentNotReversible = BaseError.Validation(
+        "Transaction.PaymentNotReversible",
+        "Only the payment of a credit expense can be undone; void the transaction instead");
+
+    public static readonly BaseError IsVoided = BaseError.Validation(
+        "Transaction.IsVoided",
+        "The transaction is voided");
+
+    public static readonly BaseError IsPlanned = BaseError.Validation(
+        "Transaction.IsPlanned",
+        "The transaction is planned; discard it instead");
 }
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → 324 tests, 0 fallos

- [x] Commit: `Void transactions and undo credit payments putting the money back` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Transactions/Transaction.cs
git add src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Void transactions and undo credit payments putting the money back"
```

### Tarea 9: planificar, confirmar y descartar en Domain

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`

`Confirm` aplica las mismas reglas que `Create`, compartidas en un método privado. `Discard` solo comprueba que se puede: la borra el handler (COI-16.1, COI-16.4, COI-17.1 a COI-17.4).

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs` (cambios):

```diff
@@ -12,6 +12,7 @@
     public static readonly Money Amount = new(10.0m, Currency.Usd);
     public const string? Notes = "Notes of the category";
     public static readonly DateOnly TransactionDate = new(2026, 3, 10);
+    public static readonly DateOnly ExpectedDate = new(2026, 4, 1);
     public static readonly DateTime CreatedOnUtc = new(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc);
     public static readonly DateTime UpdatedOnUtc = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
 
@@ -69,4 +70,19 @@
             wallet,
             Notes,
             CreatedOnUtc);
+
+    public static Result<Transaction> PlanTransaction(
+        Subcategory subcategory,
+        PaymentMethod? paymentMethod,
+        Wallet? wallet) => Transaction.Plan(
+            UserData.GetUser().Id,
+            subcategory.Type,
+            Description,
+            subcategory,
+            ExpectedDate,
+            Amount,
+            paymentMethod,
+            wallet,
+            Notes,
+            CreatedOnUtc);
 }
```

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` (cambios):

```diff
@@ -513,6 +513,224 @@
         transaction.WalletId.Should().Be(wallet.Id);
     }
 
+    [Fact]
+    public void Plan_Should_MoveNoMoney()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var subcategory = GetSubcategory(TransactionType.Income);
+
+        // Act
+        var result = TransactionData.PlanTransaction(subcategory, null, wallet);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        var transaction = result.Value;
+        transaction.Status.Should().Be(TransactionStatus.Planned);
+        transaction.Description.Should().Be(TransactionData.Description);
+        transaction.SubcategoryId.Should().Be(subcategory.Id);
+        transaction.TransactionDate.Should().Be(TransactionData.ExpectedDate);
+        transaction.MaxPaymentDate.Should().Be(TransactionData.ExpectedDate);
+        transaction.Amount.Should().Be(TransactionData.Amount);
+        transaction.WalletId.Should().Be(wallet.Id);
+        transaction.PaymentDate.Should().BeNull();
+        transaction.PaidOnUtc.Should().BeNull();
+        transaction.DomainEvents.Should().BeEmpty();
+        wallet.Balance.Should().Be(WalletData.InitialBalance);
+        wallet.Operations.Should().ContainSingle();
+    }
+
+    [Theory]
+    [InlineData(TransactionType.Income)]
+    [InlineData(TransactionType.Expense)]
+    public void Plan_Should_Succeed_WhenThereIsNoMethodOrWalletYet(TransactionType type)
+    {
+        // Act
+        var result = TransactionData.PlanTransaction(GetSubcategory(type), null, null);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        result.Value.PaymentMethodId.Should().BeNull();
+        result.Value.WalletId.Should().BeNull();
+    }
+
+    [Fact]
+    public void Plan_Should_NotCheckTheBalance()
+    {
+        // Act
+        var result = TransactionData.PlanTransaction(
+            GetSubcategory(TransactionType.Expense),
+            PaymentMethodData.GetImmediatePaymentMethod(WalletData.GetEmptyWallet()),
+            null);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+    }
+
+    [Fact]
+    public void Plan_Should_Fail_WhenDataIsNotValid()
+    {
+        // Arrange
+        var expense = GetSubcategory(TransactionType.Expense);
+        var income = GetSubcategory(TransactionType.Income);
+        var paymentMethod = PaymentMethodData.GetPaymentMethod();
+        var wallet = WalletData.GetWallet();
+
+        // Act & Assert
+        AssertFails(TransactionData.PlanTransaction(GetArchivedSubcategory(), null, null), CategoryErrors.SubcategoryIsArchived);
+        AssertFails(TransactionData.PlanTransaction(expense, null, wallet), TransactionErrors.WalletNotAllowed);
+        AssertFails(TransactionData.PlanTransaction(income, paymentMethod, null), TransactionErrors.PaymentMethodNotAllowed);
+        AssertFails(TransactionData.PlanTransaction(expense, GetArchivedMethod(), null), PaymentMethodErrors.IsArchived);
+        AssertFails(TransactionData.PlanTransaction(income, null, WalletData.GetArchivedWallet()), WalletErrors.IsArchived);
+    }
+
+    [Fact]
+    public void Confirm_Should_DepositTheRealAmount_WhenItIsAnIncome()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Income), null, wallet).Value;
+
+        // Act
+        var result = transaction.Confirm(TransactionDate, 25m, null, null, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.TransactionDate.Should().Be(TransactionDate);
+        transaction.Amount.Should().Be(new Money(25m, Currency.Usd));
+        transaction.UpdatedOnUtc.Should().Be(TransactionData.UpdatedOnUtc);
+        AssertIsPaid(transaction, wallet, TransactionDate, 125m, TransactionData.UpdatedOnUtc);
+    }
+
+    [Fact]
+    public void Confirm_Should_LeaveItPending_WhenPaymentMethodIsCredit()
+    {
+        // Arrange
+        var paymentMethod = PaymentMethodData.GetPaymentMethod();
+        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Expense), paymentMethod, null).Value;
+
+        // Act
+        var result = transaction.Confirm(TransactionDate, 10m, null, null, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        AssertIsPending(transaction);
+        transaction.MaxPaymentDate.Should().Be(paymentMethod.GetMaxPaymentDate(TransactionDate));
+        transaction.DomainEvents.Should().BeEmpty();
+    }
+
+    [Fact]
+    public void Confirm_Should_UseTheOtherMethod_WhenItIsGiven()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
+        var transaction = TransactionData.PlanTransaction(
+            GetSubcategory(TransactionType.Expense),
+            PaymentMethodData.GetPaymentMethod(),
+            null).Value;
+
+        // Act
+        var result = transaction.Confirm(TransactionDate, 10m, paymentMethod, null, TransactionData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.PaymentMethodId.Should().Be(paymentMethod.Id);
+        AssertIsPaid(transaction, wallet, TransactionDate, 90m, TransactionData.UpdatedOnUtc);
+    }
+
+    [Fact]
+    public void Confirm_Should_LeaveItPlanned_WhenThereIsNoMethodOrWallet()
+    {
+        AssertConfirmationFails(GetSubcategory(TransactionType.Expense), null, null, TransactionErrors.PaymentMethodRequired);
+        AssertConfirmationFails(GetSubcategory(TransactionType.Income), null, null, TransactionErrors.WalletRequired);
+    }
+
+    [Fact]
+    public void Confirm_Should_LeaveItPlanned_WhenWalletDoesNotAcceptIt()
+    {
+        // Arrange
+        var expense = GetSubcategory(TransactionType.Expense);
+        var empty = WalletData.GetEmptyWallet();
+        var euros = WalletData.GetWallet(new Money(100m, Currency.Eur), false);
+
+        // Act & Assert
+        AssertConfirmationFails(expense, PaymentMethodData.GetImmediatePaymentMethod(empty), null, WalletErrors.InsufficientFunds);
+        AssertConfirmationFails(GetSubcategory(TransactionType.Income), null, euros, WalletErrors.CurrenciesNotMatch);
+    }
+
+    [Fact]
+    public void Confirm_Should_LeaveItPlanned_WhenSomethingWasArchivedLater()
+    {
+        // Arrange
+        var category = CategoryData.GetCategory();
+        var paymentMethod = PaymentMethodData.GetPaymentMethod();
+        var withArchivedSubcategory = TransactionData.PlanTransaction(category.Subcategories.First(), paymentMethod, null).Value;
+        var withArchivedMethod = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Expense), paymentMethod, null).Value;
+
+        // Act
+        category.ArchiveSubcategory(withArchivedSubcategory.SubcategoryId, CategoryData.UpdatedOnUtc);
+        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        AssertConfirmationFails(withArchivedSubcategory, CategoryErrors.SubcategoryIsArchived);
+        AssertConfirmationFails(withArchivedMethod, PaymentMethodErrors.IsArchived);
+    }
+
+    [Fact]
+    public void Planned_Should_NotBePaidVoidedOrUndone()
+    {
+        // Arrange
+        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Expense), null, null).Value;
+
+        // Act & Assert
+        AssertFails(
+            transaction.Pay(WalletData.GetWallet(), TransactionDate, TransactionData.UpdatedOnUtc),
+            TransactionErrors.NotPending);
+        AssertFails(transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc), TransactionErrors.IsPlanned);
+        AssertFails(transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc), TransactionErrors.NotPaid);
+        transaction.Discard().IsSuccessful.Should().BeTrue();
+        transaction.Status.Should().Be(TransactionStatus.Planned);
+    }
+
+    [Fact]
+    public void ConfirmAndDiscard_Should_Fail_WhenItIsNotPlanned()
+    {
+        // Arrange
+        var pending = GetPendingExpense();
+        var paid = TransactionData.GetPaidTransaction(TransactionType.Income, WalletData.GetWallet());
+        var voided = GetPendingExpense();
+        voided.Void(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Act & Assert
+        foreach (var transaction in new[] { pending, paid, voided })
+        {
+            AssertFails(
+                transaction.Confirm(TransactionDate, 10m, null, null, TransactionData.UpdatedOnUtc),
+                TransactionErrors.NotPlanned);
+            transaction.Discard().Error.Should().Be(TransactionErrors.NotPlanned);
+        }
+    }
+
+    private static void AssertConfirmationFails(
+        Subcategory subcategory,
+        PaymentMethod? paymentMethod,
+        Wallet? wallet,
+        BaseError error) => AssertConfirmationFails(
+            TransactionData.PlanTransaction(subcategory, paymentMethod, wallet).Value,
+            error);
+
+    private static void AssertConfirmationFails(Transaction transaction, BaseError error)
+    {
+        AssertFails(transaction.Confirm(TransactionDate, 25m, null, null, TransactionData.UpdatedOnUtc), error);
+
+        transaction.Status.Should().Be(TransactionStatus.Planned);
+        transaction.TransactionDate.Should().Be(TransactionData.ExpectedDate);
+        transaction.Amount.Should().Be(TransactionData.Amount);
+        transaction.UpdatedOnUtc.Should().BeNull();
+        transaction.DomainEvents.Should().BeEmpty();
+    }
+
     private static void AssertUnpaidEvent(Transaction transaction)
     {
         var domainEvent = AssertDomainEventWasPublished<TransactionUnpaidEvent>(transaction);
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → errores de compilación `CS0117` (`Transaction.Plan`, `NotPlanned`) y `CS1061` (`Confirm`, `Discard`)

- [x] Implementar

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (cambios):

```diff
@@ -92,6 +92,87 @@
         return transaction.Settle(transactionDate, amount, paymentMethod, wallet, createdOnUtc);
     }
 
+    // Writes down something that hasn't happened yet: it moves no money, and TransactionDate is the expected date
+    public static Result<Transaction> Plan(
+        Guid userId,
+        TransactionType type,
+        string description,
+        Subcategory subcategory,
+        DateOnly expectedDate,
+        Money amount,
+        PaymentMethod? paymentMethod,
+        Wallet? wallet,
+        string? notes,
+        DateTime createdOnUtc)
+    {
+        BaseError? error = ValidateDescription(description)
+            ?? ValidateSubcategory(type, subcategory)
+            ?? ValidatePaymentSource(type, paymentMethod, wallet, isRequired: false)
+            ?? ValidateIsActive(paymentMethod, wallet);
+
+        if (error is not null)
+        {
+            return Result.Fail<Transaction>(error);
+        }
+
+        return new Transaction(
+            Guid.NewGuid(),
+            userId,
+            description.Trim(),
+            subcategory,
+            expectedDate,
+            amount,
+            paymentMethod,
+            wallet,
+            notes,
+            createdOnUtc);
+    }
+
+    // The same rules as Create, with the real date and amount. Without other method or wallet, the planned one is used
+    public Result<Transaction> Confirm(
+        DateOnly transactionDate,
+        decimal amount,
+        PaymentMethod? paymentMethod,
+        Wallet? wallet,
+        DateTime confirmedOnUtc)
+    {
+        if (Status is not TransactionStatus.Planned)
+        {
+            return Result.Fail<Transaction>(TransactionErrors.NotPlanned);
+        }
+
+        PaymentMethod? confirmedMethod = paymentMethod ?? PaymentMethod;
+        Wallet? confirmedWallet = wallet ?? Wallet;
+
+        BaseError? error = ValidateSubcategory(Type, Subcategory)
+            ?? ValidatePaymentSource(Type, confirmedMethod, confirmedWallet, isRequired: true)
+            ?? ValidateIsActive(confirmedMethod, confirmedWallet);
+
+        if (error is not null)
+        {
+            return Result.Fail<Transaction>(error);
+        }
+
+        Result<Transaction> result = Settle(
+            transactionDate,
+            new Money(amount, Amount.Currency),
+            confirmedMethod,
+            confirmedWallet,
+            confirmedOnUtc);
+
+        if (result.IsSuccessful)
+        {
+            UpdatedOnUtc = confirmedOnUtc;
+        }
+
+        return result;
+    }
+
+    // Only tells whether it can be deleted: it never happened, so nothing refers to it
+    public Result Discard() => Status is TransactionStatus.Planned
+        ? Result.Ok()
+        : Result.Fail(TransactionErrors.NotPlanned);
+
     public Result<Transaction> Pay(Wallet wallet, DateOnly paymentDate, DateTime paidOnUtc)
     {
         if (Status is not TransactionStatus.Pending)
```

`src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs` (cambios):

```diff
@@ -53,4 +53,8 @@
     public static readonly BaseError IsPlanned = BaseError.Validation(
         "Transaction.IsPlanned",
         "The transaction is planned; discard it instead");
+
+    public static readonly BaseError NotPlanned = BaseError.Validation(
+        "Transaction.NotPlanned",
+        "The transaction is not in planned status");
 }
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → 337 tests, 0 fallos

- [x] Commit: `Plan transactions, confirm them and tell whether they can be discarded` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Transactions/Transaction.cs
git add src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Plan transactions, confirm them and tell whether they can be discarded"
```

### Tarea 10: editar según el estado en Domain

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Domain/Transactions/Events/TransactionRecategorizedEvent.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`

Recibe todos los datos. Si cambia uno que el estado no permite, falla y no cambia nada. Lo archivado solo se rechaza si es distinto de lo que ya tenía (COI-15.1 a COI-15.4, COI-16.3).

> Desviación: después de la revisión final se añadió `Update_Should_Fail_WhenPaidExpenseIsSentWithoutItsWallet`. Los tests pasan a ser 619 en total.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` (cambios):

```diff
@@ -11,6 +11,7 @@
 {
     private static readonly DateOnly TransactionDate = TransactionData.TransactionDate;
     private static readonly DateOnly RevertedOn = new(2026, 3, 15);
+    private static readonly DateOnly Today = new(2026, 3, 15);
 
     [Fact]
     public void Create_Should_LeaveItPending_WhenPaymentMethodIsCredit()
@@ -712,6 +713,290 @@
         }
     }
 
+    [Fact]
+    public void Update_Should_ChangeEverything_WhenItIsPending()
+    {
+        // Arrange
+        var transaction = GetPendingExpense();
+        var subcategory = GetSubcategory(TransactionType.Expense);
+        var paymentMethod = PaymentMethodData.GetPaymentMethod();
+        var newDate = new DateOnly(2026, 2, 25);
+        var newAmount = new Money(35m, Currency.Eur);
+
+        // Act
+        var result = transaction.Update(
+            "  Other description  ",
+            subcategory,
+            newDate,
+            newAmount,
+            paymentMethod,
+            null,
+            "Other notes",
+            Today,
+            TransactionData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.Description.Should().Be("Other description");
+        transaction.SubcategoryId.Should().Be(subcategory.Id);
+        transaction.TransactionDate.Should().Be(newDate);
+        transaction.Amount.Should().Be(newAmount);
+        transaction.PaymentMethodId.Should().Be(paymentMethod.Id);
+        transaction.MaxPaymentDate.Should().Be(paymentMethod.GetMaxPaymentDate(newDate));
+        transaction.Notes.Should().Be("Other notes");
+        transaction.UpdatedOnUtc.Should().Be(TransactionData.UpdatedOnUtc);
+        AssertIsPending(transaction);
+        transaction.DomainEvents.Should().BeEmpty();
+    }
+
+    [Fact]
+    public void Update_Should_KeepMaxPaymentDate_WhenDateAndMethodAreTheSame()
+    {
+        // Arrange: the billing cycle of the method changes after the expense was created
+        var paymentMethod = PaymentMethodData.GetPaymentMethod();
+        var transaction = GetPendingExpense(paymentMethod);
+        var maxPaymentDate = transaction.MaxPaymentDate;
+        paymentMethod.Update(
+            PaymentMethodData.Name,
+            null,
+            BillingCycle.Create(1, 28).Value,
+            null,
+            PaymentMethodData.UpdatedOnUtc);
+
+        // Act
+        var result = Update(transaction, amount: new Money(12m, Currency.Usd));
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.Amount.Amount.Should().Be(12m);
+        transaction.MaxPaymentDate.Should().Be(maxPaymentDate);
+        transaction.MaxPaymentDate.Should().NotBe(paymentMethod.GetMaxPaymentDate(TransactionDate));
+    }
+
+    [Fact]
+    public void Update_Should_ChangeNothing_WhenPendingDataIsNotValid()
+    {
+        // Arrange
+        var immediate = PaymentMethodData.GetImmediatePaymentMethod();
+        var income = GetSubcategory(TransactionType.Income);
+
+        // Act & Assert
+        AssertPendingUpdateFails(x => Update(x, date: Today.AddDays(1)), TransactionErrors.DateInFuture);
+        AssertPendingUpdateFails(x => Update(x, paymentMethod: immediate), TransactionErrors.CreditMethodRequired);
+        AssertPendingUpdateFails(x => Update(x, paymentMethod: GetArchivedMethod()), PaymentMethodErrors.IsArchived);
+        AssertPendingUpdateFails(x => Update(x, wallet: WalletData.GetWallet()), TransactionErrors.WalletNotAllowed);
+        AssertPendingUpdateFails(x => Update(x, subcategory: income), CategoryErrors.InvalidType);
+        AssertPendingUpdateFails(x => Update(x, subcategory: GetArchivedSubcategory()), CategoryErrors.SubcategoryIsArchived);
+        AssertPendingUpdateFails(x => Update(x, description: " "), TransactionErrors.DescriptionRequired);
+    }
+
+    [Fact]
+    public void Update_Should_KeepWhatWasArchivedLater()
+    {
+        // Arrange
+        var category = CategoryData.GetCategory();
+        var paymentMethod = PaymentMethodData.GetPaymentMethod();
+        var transaction = TransactionData.GetTransaction(category, paymentMethod);
+        category.Archive(CategoryData.UpdatedOnUtc);
+        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);
+
+        // Act
+        var result = Update(transaction, description: "Other description");
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.Description.Should().Be("Other description");
+    }
+
+    [Theory]
+    [InlineData(TransactionType.Income)]
+    [InlineData(TransactionType.Expense)]
+    public void Update_Should_ChangeWhatMovesNoMoney_WhenItIsPaid(TransactionType type)
+    {
+        // Arrange
+        var category = CategoryData.GetCategory(type);
+        var wallet = WalletData.GetWallet();
+        var transaction = TransactionData.GetPaidTransaction(category.Subcategories.First(), wallet);
+        var balance = wallet.Balance;
+        var subcategory = category.Subcategories.Last();
+        transaction.ClearDomainEvents();
+
+        // Act
+        var result = Update(transaction, description: "Other description", subcategory: subcategory);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.Description.Should().Be("Other description");
+        transaction.SubcategoryId.Should().Be(subcategory.Id);
+        transaction.IsPaid.Should().BeTrue();
+        transaction.WalletId.Should().Be(wallet.Id);
+        transaction.PaymentDate.Should().Be(TransactionDate);
+        wallet.Balance.Should().Be(balance);
+        transaction.DomainEvents.Should().BeEmpty();
+    }
+
+    [Fact]
+    public void Update_Should_RaiseTransactionRecategorizedEvent_WhenPaidOneChangesCategory()
+    {
+        // Arrange
+        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, WalletData.GetWallet());
+
+        // Act
+        var result = Update(transaction, subcategory: GetSubcategory(TransactionType.Expense));
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        AssertDomainEventWasPublished<TransactionRecategorizedEvent>(transaction).TransactionId.Should().Be(transaction.Id);
+    }
+
+    [Fact]
+    public void Update_Should_Fail_WhenPaidOneChangesWhatMovedTheMoney()
+    {
+        // Arrange
+        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, WalletData.GetWallet());
+        var otherMethod = PaymentMethodData.GetPaymentMethod();
+
+        // Act & Assert
+        AssertFails(Update(transaction, date: TransactionDate.AddDays(-1)), TransactionErrors.PaidDataNotEditable);
+        AssertFails(Update(transaction, amount: new Money(11m, Currency.Usd)), TransactionErrors.PaidDataNotEditable);
+        AssertFails(Update(transaction, amount: new Money(10m, Currency.Eur)), TransactionErrors.PaidDataNotEditable);
+        AssertFails(Update(transaction, paymentMethod: otherMethod), TransactionErrors.PaidDataNotEditable);
+        AssertFails(Update(transaction, wallet: WalletData.GetWallet()), TransactionErrors.PaidDataNotEditable);
+        transaction.TransactionDate.Should().Be(TransactionDate);
+        transaction.Amount.Should().Be(TransactionData.Amount);
+        transaction.UpdatedOnUtc.Should().BeNull();
+    }
+
+    [Fact]
+    public void Update_Should_ChangeEverything_WhenItIsPlanned()
+    {
+        // Arrange
+        var transaction = TransactionData.PlanTransaction(
+            GetSubcategory(TransactionType.Expense),
+            PaymentMethodData.GetPaymentMethod(),
+            null).Value;
+        var newDate = TransactionData.ExpectedDate.AddMonths(1);
+
+        // Act
+        var result = transaction.Update(
+            "Other description",
+            GetSubcategory(TransactionType.Expense),
+            newDate,
+            new Money(35m, Currency.Eur),
+            null,
+            null,
+            null,
+            Today,
+            TransactionData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        transaction.Status.Should().Be(TransactionStatus.Planned);
+        transaction.TransactionDate.Should().Be(newDate);
+        transaction.MaxPaymentDate.Should().Be(newDate);
+        transaction.Amount.Should().Be(new Money(35m, Currency.Eur));
+        transaction.PaymentMethodId.Should().BeNull();
+        transaction.Notes.Should().BeNull();
+        transaction.DomainEvents.Should().BeEmpty();
+    }
+
+    [Theory]
+    [InlineData(-2, false)]
+    [InlineData(-1, true)]
+    [InlineData(0, true)]
+    public void Update_Should_CheckTheNewExpectedDate_WhenItIsPlanned(int daysFromToday, bool isAccepted)
+    {
+        // Arrange
+        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Expense), null, null).Value;
+
+        // Act
+        var result = Update(transaction, date: Today.AddDays(daysFromToday));
+
+        // Assert
+        result.IsSuccessful.Should().Be(isAccepted);
+        result.Error.Should().Be(isAccepted ? BaseError.None : TransactionErrors.ExpectedDateInPast);
+    }
+
+    [Fact]
+    public void Update_Should_KeepAnExpectedDateThatAlreadyPassed()
+    {
+        // Arrange
+        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Expense), null, null).Value;
+
+        // Act
+        var result = transaction.Update(
+            "Other description",
+            transaction.Subcategory,
+            transaction.TransactionDate,
+            transaction.Amount,
+            null,
+            null,
+            null,
+            TransactionData.ExpectedDate.AddDays(10),
+            TransactionData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+    }
+
+    [Fact]
+    public void Update_Should_OnlyRejectAnArchivedWallet_WhenItIsNew()
+    {
+        // Arrange
+        var wallet = WalletData.GetEmptyWallet();
+        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Income), null, wallet).Value;
+        wallet.Archive(WalletData.UpdatedOnUtc);
+
+        // Act & Assert
+        Update(transaction, description: "Other description").IsSuccessful.Should().BeTrue();
+        AssertFails(Update(transaction, wallet: WalletData.GetArchivedWallet()), WalletErrors.IsArchived);
+    }
+
+    [Fact]
+    public void Update_Should_Fail_WhenItIsVoided()
+    {
+        // Arrange
+        var transaction = GetPendingExpense();
+        transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);
+
+        // Act & Assert
+        AssertFails(Update(transaction, description: "Other description"), TransactionErrors.IsVoided);
+        transaction.Description.Should().Be(TransactionData.Description);
+    }
+
+    // Changes only what is given, like a client that sends the rest back untouched
+    private static Result<Transaction> Update(
+        Transaction transaction,
+        string? description = null,
+        Subcategory? subcategory = null,
+        DateOnly? date = null,
+        Money? amount = null,
+        PaymentMethod? paymentMethod = null,
+        Wallet? wallet = null) => transaction.Update(
+            description ?? transaction.Description,
+            subcategory ?? transaction.Subcategory,
+            date ?? transaction.TransactionDate,
+            amount ?? transaction.Amount,
+            paymentMethod ?? transaction.PaymentMethod,
+            wallet ?? transaction.Wallet,
+            transaction.Notes,
+            Today,
+            TransactionData.UpdatedOnUtc);
+
+    private static void AssertPendingUpdateFails(Func<Transaction, Result<Transaction>> update, BaseError error)
+    {
+        var transaction = GetPendingExpense();
+        var subcategoryId = transaction.SubcategoryId;
+
+        AssertFails(update(transaction), error);
+
+        AssertIsPending(transaction);
+        transaction.Description.Should().Be(TransactionData.Description);
+        transaction.SubcategoryId.Should().Be(subcategoryId);
+        transaction.TransactionDate.Should().Be(TransactionDate);
+        transaction.UpdatedOnUtc.Should().BeNull();
+    }
+
     private static void AssertConfirmationFails(
         Subcategory subcategory,
         PaymentMethod? paymentMethod,
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → errores de compilación `CS0117` (`PaidDataNotEditable`, `CreditMethodRequired`), `CS1061` (`Update`) y `CS0246` (`TransactionRecategorizedEvent`)

- [x] Implementar

`src/Aurora.Coinly.Domain/Transactions/Events/TransactionRecategorizedEvent.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Transactions.Events;

public sealed class TransactionRecategorizedEvent(Guid transactionId) : DomainEvent
{
    public Guid TransactionId { get; init; } = transactionId;
}
```

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (cambios):

```diff
@@ -196,6 +196,51 @@
         return this;
     }
 
+    // What can change depends on the status: everything when planned or pending; when paid, only what moves no money
+    public Result<Transaction> Update(
+        string description,
+        Subcategory subcategory,
+        DateOnly transactionDate,
+        Money amount,
+        PaymentMethod? paymentMethod,
+        Wallet? wallet,
+        string? notes,
+        DateOnly today,
+        DateTime updatedOnUtc)
+    {
+        if (Status is TransactionStatus.Voided)
+        {
+            return Result.Fail<Transaction>(TransactionErrors.IsVoided);
+        }
+
+        BaseError? error = ValidateDescription(description)
+            ?? ValidateNewSubcategory(subcategory)
+            ?? ValidateNewPaymentData(transactionDate, amount, paymentMethod, wallet, today);
+
+        if (error is not null)
+        {
+            return Result.Fail<Transaction>(error);
+        }
+
+        bool changesCategory = subcategory.CategoryId != Subcategory.CategoryId;
+
+        Description = description.Trim();
+        Notes = notes;
+        UpdatedOnUtc = updatedOnUtc;
+        SetSubcategory(subcategory);
+
+        if (!IsPaid)
+        {
+            UpdatePaymentData(transactionDate, amount, paymentMethod, wallet);
+        }
+        else if (changesCategory)
+        {
+            AddDomainEvent(new TransactionRecategorizedEvent(Id));
+        }
+
+        return this;
+    }
+
     // Needs Wallet loaded when it is paid
     public Result<Transaction> Void(DateOnly voidedOn, DateTime voidedOnUtc)
     {
@@ -332,6 +377,84 @@
         Wallet = wallet;
     }
 
+    private void UpdatePaymentData(
+        DateOnly transactionDate,
+        Money amount,
+        PaymentMethod? paymentMethod,
+        Wallet? wallet)
+    {
+        // The maximum date of a pending expense only moves when what it depends on changes
+        bool keepsMaxPaymentDate = Status is TransactionStatus.Pending
+            && transactionDate == TransactionDate
+            && paymentMethod?.Id == PaymentMethodId;
+
+        DateOnly maxPaymentDate = keepsMaxPaymentDate ? MaxPaymentDate : GetMaxPaymentDate(transactionDate, paymentMethod);
+
+        SetPaymentData(transactionDate, amount, paymentMethod, wallet);
+        MaxPaymentDate = maxPaymentDate;
+    }
+
+    // Until it is confirmed, the maximum date of a planned one is its expected date
+    private DateOnly GetMaxPaymentDate(DateOnly transactionDate, PaymentMethod? paymentMethod) =>
+        Status is TransactionStatus.Pending && paymentMethod is not null
+            ? paymentMethod.GetMaxPaymentDate(transactionDate)
+            : transactionDate;
+
+    private BaseError? ValidateNewSubcategory(Subcategory subcategory)
+    {
+        if (subcategory.Id != SubcategoryId)
+        {
+            return ValidateSubcategory(Type, subcategory);
+        }
+
+        return null;
+    }
+
+    private BaseError? ValidateNewPaymentData(
+        DateOnly transactionDate,
+        Money amount,
+        PaymentMethod? paymentMethod,
+        Wallet? wallet,
+        DateOnly today)
+    {
+        if (IsPaid)
+        {
+            bool isUnchanged = transactionDate == TransactionDate
+                && amount == Amount
+                && paymentMethod?.Id == PaymentMethodId
+                && wallet?.Id == WalletId;
+
+            return isUnchanged ? null : TransactionErrors.PaidDataNotEditable;
+        }
+
+        bool isPending = Status is TransactionStatus.Pending;
+
+        return ValidateNewDate(transactionDate, today)
+            ?? ValidatePaymentSource(Type, paymentMethod, wallet, isRequired: isPending)
+            ?? ValidateIsCredit(paymentMethod, isPending)
+            ?? ValidateIsActive(
+                paymentMethod?.Id == PaymentMethodId ? null : paymentMethod,
+                wallet?.Id == WalletId ? null : wallet);
+    }
+
+    // Today is in UTC, so the person's local day can still be yesterday
+    private BaseError? ValidateNewDate(DateOnly transactionDate, DateOnly today)
+    {
+        if (Status is TransactionStatus.Pending)
+        {
+            return transactionDate > today ? TransactionErrors.DateInFuture : null;
+        }
+
+        return transactionDate != TransactionDate && transactionDate < today.AddDays(-1)
+            ? TransactionErrors.ExpectedDateInPast
+            : null;
+    }
+
+    private static BaseError? ValidateIsCredit(PaymentMethod? paymentMethod, bool isRequired) =>
+        isRequired && paymentMethod?.Type is not PaymentMethodType.Credit
+            ? TransactionErrors.CreditMethodRequired
+            : null;
+
     private BaseError? ValidateMovement(Wallet wallet, Money amount) => Type is TransactionType.Income
         ? wallet.ValidateDeposit(amount)
         : wallet.ValidateWithdrawal(amount);
```

`src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs` (cambios):

```diff
@@ -57,4 +57,20 @@
     public static readonly BaseError NotPlanned = BaseError.Validation(
         "Transaction.NotPlanned",
         "The transaction is not in planned status");
+
+    public static readonly BaseError PaidDataNotEditable = BaseError.Validation(
+        "Transaction.PaidDataNotEditable",
+        "The date, amount, currency, payment method and wallet of a paid transaction cannot be changed");
+
+    public static readonly BaseError CreditMethodRequired = BaseError.Validation(
+        "Transaction.CreditMethodRequired",
+        "A pending expense needs a credit payment method");
+
+    public static readonly BaseError DateInFuture = BaseError.Validation(
+        "Transaction.DateInFuture",
+        "The transaction date must be today or in the past");
+
+    public static readonly BaseError ExpectedDateInPast = BaseError.Validation(
+        "Transaction.ExpectedDateInPast",
+        "The expected date must be today or in the future");
 }
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → 352 tests, 0 fallos

- [x] Commit: `Edit a transaction according to its status` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Transactions/Events/TransactionRecategorizedEvent.cs
git add src/Aurora.Coinly.Domain/Transactions/Transaction.cs
git add src/Aurora.Coinly.Domain/Transactions/TransactionErrors.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Edit a transaction according to its status"
```

### Tarea 11: registrar ingresos y gastos con un solo comando

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionValidator.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionValidator.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/CreateIncome/CreateIncomeTransactionCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/CreateIncome/CreateIncomeTransactionHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/CreateIncome/CreateIncomeTransactionValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/Remove/RemoveTransactionCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/Remove/RemoveTransactionHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/TransactionModel.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/TransactionReferenceExtensions.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentCommand.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentValidator.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Budgets/ReassignTransaction/ReassignTransactionBudgetHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Summary/RecalculateMonth/RecalculateMonthlySummaryHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/Create/CreateTransactionHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/Create/CreateTransactionValidatorTests.cs`
- Test (borrar): `test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs`
- Test (borrar): `test/Aurora.Coinly.Application.UnitTests/Transactions/CreateIncome/CreateIncomeTransactionHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Transactions/Process/ProcessTransactionPaymentHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionCommandData.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/UndoPayment/UndoTransactionPaymentHandlerTests.cs`

`CreateTransactionCommand` sustituye a los dos comandos anteriores. `TransactionReferenceExtensions` carga la subcategoría, el método y el wallet filtrados por dueño, y lo reutilizan las tareas siguientes. Deshacer el pago recibe la fecha, y las recientes y el gasto por categoría del dashboard solo incluyen pendientes y pagadas (COI-18.2). Application vuelve a compilar aquí; Infrastructure y Api, todavía no.

- [x] Escribir los tests

Se borran:

```bash
git rm test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs
git rm test/Aurora.Coinly.Application.UnitTests/Transactions/CreateIncome/CreateIncomeTransactionHandlerTests.cs
```

`test/Aurora.Coinly.Application.UnitTests/Budgets/ReassignTransaction/ReassignTransactionBudgetHandlerTests.cs` (cambios):

```diff
@@ -83,7 +83,7 @@
         Budget budget = GetBudget(transport);
         Transaction transaction = TransactionCommandData.GetPaidTransaction(transport.Subcategories.First(), PaymentDate);
         budget.AssignTransaction(transaction);
-        transaction.UndoPayment(TransactionCommandData.UtcNow);
+        transaction.UndoPayment(TransactionCommandData.Today, TransactionCommandData.UtcNow);
         Seed(transaction, budget);
 
         // Act
```

`test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs` (cambios):

```diff
@@ -1,6 +1,7 @@
 using Aurora.Coinly.Application.Dashboard;
 using Aurora.Coinly.Application.Dashboard.GetSummary;
 using Aurora.Coinly.Application.UnitTests.Categories;
+using Aurora.Coinly.Application.UnitTests.Transactions;
 using Aurora.Coinly.Application.UnitTests.Wallets;
 
 namespace Aurora.Coinly.Application.UnitTests.Dashboard.GetSummary;
@@ -114,14 +115,15 @@
     }
 
     [Fact]
-    public async Task Should_ExcludeRemovedExpensesAndIncome_When_MonthHasThem()
+    public async Task Should_OnlyCountPendingAndPaidExpenses_When_MonthHasOthers()
     {
         // Arrange
         Category transport = AddCategory("Transporte", TransactionType.Expense, "Combustible");
         Category salary = AddCategory("Salario", TransactionType.Income, "Sueldo");
         AddTransaction(Subcategory(transport, "Combustible"), 10m);
-        Transaction removed = AddTransaction(Subcategory(transport, "Combustible"), 20m);
-        removed.Remove(CategoryCommandData.UtcNow);
+        AddTransaction(Subcategory(transport, "Combustible"), 20m)
+            .Void(CategoryCommandData.Today, CategoryCommandData.UtcNow);
+        AddPlannedExpense(Subcategory(transport, "Combustible"), 40m);
         AddTransaction(Subcategory(salary, "Sueldo"), 100m);
 
         // Act
@@ -134,6 +136,25 @@
         expense.Amount.Should().Be(10m);
     }
 
+    [Fact]
+    public async Task Should_ShowOnlyPendingAndPaid_When_ListingRecentTransactions()
+    {
+        // Arrange
+        Subcategory fuel = Subcategory(AddCategory("Transporte", TransactionType.Expense, "Combustible"), "Combustible");
+        Subcategory salary = Subcategory(AddCategory("Salario", TransactionType.Income, "Sueldo"), "Sueldo");
+        Transaction pending = AddTransaction(fuel, 10m);
+        Transaction paid = AddTransaction(salary, 100m);
+        AddTransaction(fuel, 20m).Void(CategoryCommandData.Today, CategoryCommandData.UtcNow);
+        AddPlannedExpense(fuel, 40m);
+
+        // Act
+        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);
+
+        // Assert
+        result.Value.RecentTransactions.Select(x => x.TransactionId).Should().BeEquivalentTo([pending.Id, paid.Id]);
+        result.Value.UpcomingPayments.Select(x => x.TransactionId).Should().Equal(pending.Id);
+    }
+
     [Fact]
     public async Task Should_ShowSingleBalancePerWallet_When_ThereAreArchivedWallets()
     {
@@ -179,19 +200,24 @@
 
     private Transaction AddTransaction(Subcategory subcategory, decimal amount)
     {
-        Transaction transaction = Transaction.Create(
-            CategoryCommandData.UserId,
-            "Movement",
-            subcategory,
-            CategoryCommandData.Today,
-            CategoryCommandData.Today,
-            new Money(amount, Currency.Usd),
-            null,
-            null,
-            CategoryCommandData.UtcNow).Value;
+        Transaction transaction = subcategory.Type is TransactionType.Income
+            ? TransactionCommandData.GetPaidTransaction(subcategory, CategoryCommandData.Today, amount)
+            : TransactionCommandData.GetPendingExpense(subcategory, CategoryCommandData.Today, amount);
 
         _transactions.Add(transaction);
 
         return transaction;
     }
+
+    private void AddPlannedExpense(Subcategory subcategory, decimal amount) => _transactions.Add(Transaction.Plan(
+        CategoryCommandData.UserId,
+        TransactionType.Expense,
+        "Planned",
+        subcategory,
+        CategoryCommandData.Today,
+        new Money(amount, Currency.Usd),
+        null,
+        null,
+        null,
+        CategoryCommandData.UtcNow).Value);
 }
```

`test/Aurora.Coinly.Application.UnitTests/Summary/RecalculateMonth/RecalculateMonthlySummaryHandlerTests.cs` (cambios):

```diff
@@ -82,7 +82,7 @@
     {
         // Arrange: it was paid and undone before the job ran
         Transaction expense = TransactionCommandData.GetPaidTransaction(_expense, MarchDay, 30m);
-        expense.UndoPayment(TransactionCommandData.UtcNow);
+        expense.UndoPayment(TransactionCommandData.Today, TransactionCommandData.UtcNow);
 
         // Act: first the paid event, then the unpaid one
         Seed(expense);
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/Create/CreateTransactionHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Create;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Create;

public sealed class CreateTransactionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DbSet<Transaction> _transactions;
    private readonly CreateTransactionHandler _handler;

    public CreateTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _transactions = _dbContext.Seed(c => c.Transactions);
        _dbContext.Seed(c => c.PaymentMethods);
        _dbContext.Seed(c => c.Wallets);
        _handler = new CreateTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_PayFromTheWalletOfTheMethod_When_ExpenseIsImmediate()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.Id, method.Id));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _transactions.Received(1).Add(Arg.Is<Transaction>(x =>
            x.Id == result.Value &&
            x.UserId == TransactionCommandData.UserId &&
            x.IsPaid &&
            x.WalletId == wallet.Id &&
            x.PaymentDate == TransactionCommandData.Today));
        wallet.Balance.Amount.Should().Be(975m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_LeaveItPending_When_ExpenseIsOnCredit()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.UserId);
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.Id, method.Id));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _transactions.Received(1).Add(Arg.Is<Transaction>(x =>
            x.Status == TransactionStatus.Pending &&
            x.WalletId == null &&
            x.MaxPaymentDate == new DateOnly(2026, 4, 5)));
    }

    [Fact]
    public async Task Should_DepositInTheWallet_When_ItIsAnIncome()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Subcategory subcategory = SeedSubcategory(TransactionType.Income);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Handle(GetIncome(subcategory.Id, wallet.Id));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _transactions.Received(1).Add(Arg.Is<Transaction>(x => x.IsPaid && x.WalletId == wallet.Id));
        wallet.Balance.Amount.Should().Be(1025m);
    }

    [Fact]
    public async Task Should_SaveNothing_When_ThereAreNoFunds()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId, initialBalance: 10m);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.Id, method.Id));

        // Assert
        await AssertNothingIsSaved(result, WalletErrors.InsufficientFunds);
    }

    [Fact]
    public async Task Should_SaveNothing_When_ExpenseHasNoPaymentMethod()
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.Id, null));

        // Assert
        await AssertNothingIsSaved(result, TransactionErrors.PaymentMethodRequired);
    }

    [Fact]
    public async Task Should_ReturnSubcategoryRequiredError_When_IdIsTheOneOfTheCategory()
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.CategoryId, null));

        // Assert
        await AssertNothingIsSaved(result, CategoryErrors.SubcategoryRequired);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Should_ReturnSubcategoryNotFoundError_When_ItBelongsToOtherUser(bool useCategoryId)
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense, TransactionCommandData.OtherUserId);

        // Act
        Result<Guid> result = await Handle(GetExpense(useCategoryId ? subcategory.CategoryId : subcategory.Id, null));

        // Assert
        await AssertNothingIsSaved(result, CategoryErrors.SubcategoryNotFound);
    }

    [Fact]
    public async Task Should_ReturnPaymentMethodNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.OtherUserId);
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.Id, method.Id));

        // Assert
        await AssertNothingIsSaved(result, PaymentMethodErrors.NotFound);
    }

    [Fact]
    public async Task Should_ReturnWalletNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.OtherUserId);
        Subcategory subcategory = SeedSubcategory(TransactionType.Income);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Handle(GetIncome(subcategory.Id, wallet.Id));

        // Assert
        await AssertNothingIsSaved(result, WalletErrors.NotFound);
        wallet.Balance.Amount.Should().Be(1000m);
    }

    private Task<Result<Guid>> Handle(CreateTransactionCommand command) =>
        _handler.Handle(command, CancellationToken.None);

    private async Task AssertNothingIsSaved(Result<Guid> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        _transactions.DidNotReceive().Add(Arg.Any<Transaction>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Subcategory SeedSubcategory(TransactionType type, Guid? userId = null)
    {
        Subcategory subcategory = TransactionCommandData.GetSubcategory(userId ?? TransactionCommandData.UserId, type);
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.Subcategories, subcategory);

        return subcategory;
    }

    private static CreateTransactionCommand GetExpense(Guid subcategoryId, Guid? paymentMethodId) =>
        GetCommand(TransactionType.Expense, subcategoryId, paymentMethodId, null);

    private static CreateTransactionCommand GetIncome(Guid subcategoryId, Guid? walletId) =>
        GetCommand(TransactionType.Income, subcategoryId, null, walletId);

    private static CreateTransactionCommand GetCommand(
        TransactionType type,
        Guid subcategoryId,
        Guid? paymentMethodId,
        Guid? walletId) => new(
            type,
            subcategoryId,
            paymentMethodId,
            walletId,
            TransactionCommandData.Description,
            TransactionCommandData.Today,
            "USD",
            25m,
            null);
}
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/Create/CreateTransactionValidatorTests.cs` (nuevo):

```csharp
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
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/Process/ProcessTransactionPaymentHandlerTests.cs` (cambios):

```diff
@@ -1,5 +1,4 @@
 using Aurora.Coinly.Application.Transactions.Process;
-using Aurora.Coinly.Application.UnitTests.Categories;
 using Aurora.Coinly.Application.UnitTests.Methods;
 
 namespace Aurora.Coinly.Application.UnitTests.Transactions.Process;
@@ -93,14 +92,8 @@
     private static ProcessTransactionPaymentCommand GetCommand(Transaction transaction, Wallet wallet) =>
         new([transaction.Id], wallet.Id, PaymentMethodCommandData.Today);
 
-    private static Transaction GetCreditExpense(Guid userId) => Transaction.Create(
-        userId,
-        "Gasolina",
-        CategoryCommandData.GetCategory(userId, "Transporte", TransactionType.Expense, "Combustible").Subcategories.First(),
+    private static Transaction GetCreditExpense(Guid userId) => TransactionCommandData.GetPendingExpense(
+        TransactionCommandData.GetSubcategory(userId),
         PaymentMethodCommandData.Today,
-        new DateOnly(2026, 4, 5),
-        new Money(25m, Currency.Usd),
-        PaymentMethodCommandData.GetCreditMethod(userId),
-        null,
-        PaymentMethodCommandData.UtcNow).Value;
+        25m);
 }
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionCommandData.cs` (cambios):

```diff
@@ -1,3 +1,4 @@
+using Aurora.Coinly.Application.UnitTests.Categories;
 using Aurora.Coinly.Application.UnitTests.Methods;
 
 namespace Aurora.Coinly.Application.UnitTests.Transactions;
@@ -13,6 +14,9 @@
     public static Wallet GetWallet(Guid userId, string currencyCode = "USD", decimal initialBalance = 1000m) =>
         PaymentMethodCommandData.GetWallet(userId, initialBalance, currencyCode);
 
+    public static Subcategory GetSubcategory(Guid userId, TransactionType type = TransactionType.Expense) =>
+        CategoryCommandData.GetCategory(userId, "Transporte", type, "Combustible").Subcategories.First();
+
     // A credit expense, still pending
     public static Transaction GetPendingExpense(
         Subcategory subcategory,
@@ -20,13 +24,14 @@
         decimal amount = 10m,
         string currencyCode = "USD") => Transaction.Create(
             subcategory.Category.UserId,
+            TransactionType.Expense,
             Description,
             subcategory,
             transactionDate,
-            transactionDate,
             new Money(amount, Currency.FromCode(currencyCode)),
             PaymentMethodCommandData.GetCreditMethod(subcategory.Category.UserId),
             null,
+            null,
             UtcNow).Value;
 
     // Paid on its own date: a credit expense, or an income
@@ -34,10 +39,32 @@
         Subcategory subcategory,
         DateOnly paymentDate,
         decimal amount = 10m,
-        string currencyCode = "USD")
+        string currencyCode = "USD") =>
+        GetPaidTransaction(subcategory, paymentDate, GetWallet(subcategory.Category.UserId, currencyCode), amount);
+
+    public static Transaction GetPaidTransaction(
+        Subcategory subcategory,
+        DateOnly paymentDate,
+        Wallet wallet,
+        decimal amount = 10m)
     {
-        Transaction transaction = GetPendingExpense(subcategory, paymentDate, amount, currencyCode);
-        transaction.Pay(GetWallet(subcategory.Category.UserId, currencyCode), paymentDate, UtcNow);
+        if (subcategory.Type is TransactionType.Income)
+        {
+            return Transaction.Create(
+                subcategory.Category.UserId,
+                TransactionType.Income,
+                Description,
+                subcategory,
+                paymentDate,
+                new Money(amount, wallet.Balance.Currency),
+                null,
+                wallet,
+                null,
+                UtcNow).Value;
+        }
+
+        Transaction transaction = GetPendingExpense(subcategory, paymentDate, amount, wallet.Balance.Currency.Code);
+        transaction.Pay(wallet, paymentDate, UtcNow);
 
         return transaction;
     }
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/UndoPayment/UndoTransactionPaymentHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.UndoPayment;

namespace Aurora.Coinly.Application.UnitTests.Transactions.UndoPayment;

public sealed class UndoTransactionPaymentHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly UndoTransactionPaymentHandler _handler;

    public UndoTransactionPaymentHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _handler = new UndoTransactionPaymentHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_LeaveItPendingAndPutTheMoneyBack_When_ItIsAPaidCreditExpense()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Transaction transaction = SeedPaidExpense(TransactionCommandData.UserId, wallet);
        DateOnly undoneOn = TransactionCommandData.Today.AddDays(-1);

        // Act
        Result result = await _handler.Handle(
            new UndoTransactionPaymentCommand(transaction.Id, undoneOn),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Pending);
        wallet.Balance.Amount.Should().Be(1000m);
        wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.PaymentUndone && x.Date == undoneOn);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_ItIsNotPaid()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPendingExpense(
            TransactionCommandData.GetSubcategory(TransactionCommandData.UserId),
            TransactionCommandData.Today);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(
            new UndoTransactionPaymentCommand(transaction.Id, TransactionCommandData.Today),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotPaid);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.OtherUserId);
        Transaction transaction = SeedPaidExpense(TransactionCommandData.OtherUserId, wallet);

        // Act
        Result result = await _handler.Handle(
            new UndoTransactionPaymentCommand(transaction.Id, TransactionCommandData.Today),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotFound);
        transaction.IsPaid.Should().BeTrue();
    }

    [Theory]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Should_AcceptOnlyTodayOrYesterday_When_ValidatingUndoneOn(int daysFromToday, bool isValid)
    {
        // Arrange
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        var validator = new UndoTransactionPaymentValidator(_dateTimeService);
        var command = new UndoTransactionPaymentCommand(
            Guid.NewGuid(),
            TransactionCommandData.Today.AddDays(daysFromToday));

        // Act & Assert
        validator.Validate(command).IsValid.Should().Be(isValid);
    }

    private Transaction SeedPaidExpense(Guid userId, Wallet wallet)
    {
        Transaction transaction = TransactionCommandData.GetPaidTransaction(
            TransactionCommandData.GetSubcategory(userId),
            TransactionCommandData.Today,
            wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        return transaction;
    }
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila `src/Aurora.Coinly.Application`, con errores como `CS7036` (`Transaction.Create`, `Transaction.UndoPayment`), `CS1061` (`IsRecurring`, `InstallmentNumber`) y `CS0117` (`TransactionStatus.Removed`)

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionCommand.cs
git rm src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionHandler.cs
git rm src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionValidator.cs
git rm src/Aurora.Coinly.Application/Transactions/CreateIncome/CreateIncomeTransactionCommand.cs
git rm src/Aurora.Coinly.Application/Transactions/CreateIncome/CreateIncomeTransactionHandler.cs
git rm src/Aurora.Coinly.Application/Transactions/CreateIncome/CreateIncomeTransactionValidator.cs
git rm src/Aurora.Coinly.Application/Transactions/Remove/RemoveTransactionCommand.cs
git rm src/Aurora.Coinly.Application/Transactions/Remove/RemoveTransactionHandler.cs
```

`src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs` (cambios):

```diff
@@ -157,7 +157,7 @@
             .AsNoTracking()
             .Where(x =>
                 x.UserId == userContext.UserId &&
-                x.Status != TransactionStatus.Removed &&
+                (x.Status == TransactionStatus.Pending || x.Status == TransactionStatus.Paid) &&
                 x.Subcategory.Category.Type == TransactionType.Expense &&
                 x.TransactionDate.Year == year &&
                 x.TransactionDate.Month == month)
@@ -225,7 +225,9 @@
         return await dbContext
             .Transactions
             .AsNoTracking()
-            .Where(x => x.UserId == userContext.UserId)
+            .Where(x =>
+                x.UserId == userContext.UserId &&
+                (x.Status == TransactionStatus.Pending || x.Status == TransactionStatus.Paid))
             .OrderByDescending(x => x.TransactionDate)
             .ThenByDescending(x => x.CreatedOnUtc)
             .Take(MaxNumberOfTransactions)
```

`src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Create;

public sealed record CreateTransactionCommand(
    TransactionType? Type,
    Guid SubcategoryId,
    Guid? PaymentMethodId,
    Guid? WalletId,
    string Description,
    DateOnly TransactionDate,
    string CurrencyCode,
    decimal Amount,
    string? Notes) : ICommand<Guid>;
```

`src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Create;

internal sealed class CreateTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateTransactionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateTransactionCommand command,
        CancellationToken cancellationToken)
    {
        // Get subcategory
        Result<Subcategory> subcategory = await dbContext.GetSubcategoryAsync(
            command.SubcategoryId,
            userContext.UserId,
            cancellationToken);

        if (!subcategory.IsSuccessful)
        {
            return Result.Fail<Guid>(subcategory.Error);
        }

        // Get payment method and wallet
        Result<PaymentSource> source = await dbContext.GetPaymentSourceAsync(
            command.PaymentMethodId,
            command.WalletId,
            userContext.UserId,
            cancellationToken);

        if (!source.IsSuccessful)
        {
            return Result.Fail<Guid>(source.Error);
        }

        // Create transaction
        Result<Transaction> result = Transaction.Create(
            userContext.UserId,
            command.Type!.Value,
            command.Description,
            subcategory.Value,
            command.TransactionDate,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            source.Value.PaymentMethod,
            source.Value.Wallet,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        dbContext.Transactions.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
```

`src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Create;

internal sealed class CreateTransactionValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Type).NotNull().IsInEnum();

        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.Description).MustBeValidName(Transaction.MaxDescriptionLength);

        RuleFor(x => x.TransactionDate)
            .NotEmpty()
            .LessThanOrEqualTo(_ => dateTimeService.Today)
            .WithMessage("'{PropertyName}' must be today or in the past.");

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.Notes).MaximumLength(Transaction.MaxNotesLength);
    }
}
```

`src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs` (cambios):

```diff
@@ -52,9 +52,7 @@
                         x.Wallet.Type,
                         x.Wallet.Icon.Value,
                         x.Wallet.Color.Value),
-                x.Notes,
-                x.IsRecurring,
-                x.InstallmentNumber))
+                x.Notes))
             .FirstOrDefaultAsync(cancellationToken);
 
         if (transaction is null)
```

`src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs` (cambios):

```diff
@@ -86,9 +86,7 @@
                         x.Wallet.Type,
                         x.Wallet.Icon.Value,
                         x.Wallet.Color.Value),
-                x.Notes,
-                x.IsRecurring,
-                x.InstallmentNumber))
+                x.Notes))
             .ToListAsync(cancellationToken);
 
         // Return transaction models
```

`src/Aurora.Coinly.Application/Transactions/TransactionModel.cs` (cambios):

```diff
@@ -19,9 +19,7 @@
     TransactionCategoryModel Category,
     TransactionPaymentMethodModel? PaymentMethod,
     TransactionWalletModel? Wallet,
-    string? Notes,
-    bool IsRecurring,
-    int InstallmentNumber);
+    string? Notes);
 
 public sealed record TransactionCategoryModel(
     Guid CategoryId,
```

`src/Aurora.Coinly.Application/Transactions/TransactionReferenceExtensions.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions;

// Loads what a command points at by id. Everything is filtered by its owner, and tracked because it ends in a navigation
internal static class TransactionReferenceExtensions
{
    internal static async Task<Result<Subcategory>> GetSubcategoryAsync(
        this ICoinlyDbContext dbContext,
        Guid subcategoryId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        Subcategory? subcategory = await dbContext
            .Subcategories
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == subcategoryId && x.Category.UserId == userId, cancellationToken);

        if (subcategory is not null)
        {
            return subcategory;
        }

        bool isCategory = await dbContext
            .Categories
            .AnyAsync(x => x.Id == subcategoryId && x.UserId == userId, cancellationToken);

        return Result.Fail<Subcategory>(isCategory ? CategoryErrors.SubcategoryRequired : CategoryErrors.SubcategoryNotFound);
    }

    // An id that wasn't given is not an error here: the transaction decides which one it needs
    internal static async Task<Result<PaymentSource>> GetPaymentSourceAsync(
        this ICoinlyDbContext dbContext,
        Guid? paymentMethodId,
        Guid? walletId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        PaymentMethod? paymentMethod = paymentMethodId is null
            ? null
            : await dbContext
                .PaymentMethods
                .Include(x => x.Wallet)
                .SingleOrDefaultAsync(x => x.Id == paymentMethodId && x.UserId == userId, cancellationToken);

        if (paymentMethodId is not null && paymentMethod is null)
        {
            return Result.Fail<PaymentSource>(PaymentMethodErrors.NotFound);
        }

        Wallet? wallet = walletId is null
            ? null
            : await dbContext
                .Wallets
                .SingleOrDefaultAsync(x => x.Id == walletId && x.UserId == userId, cancellationToken);

        if (walletId is not null && wallet is null)
        {
            return Result.Fail<PaymentSource>(WalletErrors.NotFound);
        }

        return new PaymentSource(paymentMethod, wallet);
    }
}

internal sealed record PaymentSource(PaymentMethod? PaymentMethod, Wallet? Wallet);
```

`src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentCommand.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Transactions.UndoPayment;

public sealed record UndoTransactionPaymentCommand(
    Guid Id,
    DateOnly UndoneOn) : ICommand;
```

`src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentHandler.cs` (cambios):

```diff
@@ -6,7 +6,7 @@
     IDateTimeService dateTimeService) : ICommandHandler<UndoTransactionPaymentCommand>
 {
     public async Task<Result> Handle(
-        UndoTransactionPaymentCommand request,
+        UndoTransactionPaymentCommand command,
         CancellationToken cancellationToken)
     {
         // Get transaction
@@ -16,8 +16,7 @@
             .ThenInclude(x => x.Category)
             .Include(x => x.PaymentMethod)
             .Include(x => x.Wallet)
-            .AsSplitQuery()
-            .SingleOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);
+            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);
 
         if (transaction is null)
         {
@@ -25,7 +24,7 @@
         }
 
         // Undo payment
-        var result = transaction.UndoPayment(dateTimeService.UtcNow);
+        Result<Transaction> result = transaction.UndoPayment(command.UndoneOn, dateTimeService.UtcNow);
 
         if (!result.IsSuccessful)
         {
```

`src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.UndoPayment;

internal sealed class UndoTransactionPaymentValidator : AbstractValidator<UndoTransactionPaymentCommand>
{
    public UndoTransactionPaymentValidator(IDateTimeService dateTimeService)
    {
        // Today is in UTC, so the person's local day can still be yesterday
        RuleFor(x => x.UndoneOn)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today);
    }
}
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 165 tests, 0 fallos

- [x] Commit: `Register incomes and expenses with a single command` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs
git add src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionCommand.cs
git add src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionHandler.cs
git add src/Aurora.Coinly.Application/Transactions/Create/CreateTransactionValidator.cs
git add src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs
git add src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs
git add src/Aurora.Coinly.Application/Transactions/TransactionModel.cs
git add src/Aurora.Coinly.Application/Transactions/TransactionReferenceExtensions.cs
git add src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentCommand.cs
git add src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentHandler.cs
git add src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentValidator.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/ReassignTransaction/ReassignTransactionBudgetHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Summary/RecalculateMonth/RecalculateMonthlySummaryHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/Create/CreateTransactionHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/Create/CreateTransactionValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/Process/ProcessTransactionPaymentHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionCommandData.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/UndoPayment/UndoTransactionPaymentHandlerTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Register incomes and expenses with a single command"
```

### Tarea 12: planificar en Application

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionValidator.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/Plan/PlanTransactionHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/Plan/PlanTransactionValidatorTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionCommandData.cs`

`Today` es UTC, así que se aceptan hoy y ayer: en Ecuador, el día local puede ir uno por detrás. El saldo y la moneda no se comprueban hasta confirmar (COI-16.1, COI-16.2, COI-16.5).

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Transactions/Plan/PlanTransactionHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Plan;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Plan;

public sealed class PlanTransactionHandlerTests
{
    private static readonly DateOnly ExpectedDate = TransactionCommandData.Today.AddDays(10);

    private readonly DbSet<Transaction> _transactions;
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly PlanTransactionHandler _handler;

    public PlanTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _transactions = _dbContext.Seed(c => c.Transactions);
        _dbContext.Seed(c => c.PaymentMethods);
        _dbContext.Seed(c => c.Wallets);
        _handler = new PlanTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_MoveNoMoney_When_IncomeIsPlanned()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Subcategory subcategory = SeedSubcategory(TransactionType.Income);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Handle(TransactionType.Income, subcategory.Id, null, wallet.Id);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _transactions.Received(1).Add(Arg.Is<Transaction>(x =>
            x.Id == result.Value &&
            x.Status == TransactionStatus.Planned &&
            x.WalletId == wallet.Id &&
            x.TransactionDate == ExpectedDate &&
            x.DomainEvents.Count == 0));
        wallet.Balance.Amount.Should().Be(1000m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public async Task Should_Succeed_When_ThereIsNoMethodOrWalletYet(TransactionType type)
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(type);

        // Act
        Result<Guid> result = await Handle(type, subcategory.Id, null, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnNotFoundErrors_When_SomethingBelongsToOtherUser()
    {
        // Arrange
        Guid ownId = SeedSubcategory(TransactionType.Expense).Id;
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.OtherUserId);
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, method);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> withMethod = await Handle(TransactionType.Expense, ownId, method.Id, null);
        Result<Guid> withWallet = await Handle(TransactionType.Income, ownId, null, wallet.Id);
        Guid foreignId = SeedSubcategory(TransactionType.Expense, TransactionCommandData.OtherUserId).Id;
        Result<Guid> withSubcategory = await Handle(TransactionType.Expense, foreignId, null, null);

        // Assert
        withMethod.Error.Should().Be(PaymentMethodErrors.NotFound);
        withWallet.Error.Should().Be(WalletErrors.NotFound);
        withSubcategory.Error.Should().Be(CategoryErrors.SubcategoryNotFound);
        _transactions.DidNotReceive().Add(Arg.Any<Transaction>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Task<Result<Guid>> Handle(TransactionType type, Guid subcategoryId, Guid? paymentMethodId, Guid? walletId) =>
        _handler.Handle(
            new PlanTransactionCommand(
                type,
                subcategoryId,
                paymentMethodId,
                walletId,
                TransactionCommandData.Description,
                ExpectedDate,
                "USD",
                25m,
                null),
            CancellationToken.None);

    private Subcategory SeedSubcategory(TransactionType type, Guid? userId = null)
    {
        Subcategory subcategory = TransactionCommandData.GetSubcategory(userId ?? TransactionCommandData.UserId, type);
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.Subcategories, subcategory);

        return subcategory;
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/Plan/PlanTransactionValidatorTests.cs` (nuevo):

```csharp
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
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionCommandData.cs` (cambios):

```diff
@@ -68,4 +68,20 @@
 
         return transaction;
     }
+
+    public static Transaction GetPlannedTransaction(
+        Subcategory subcategory,
+        DateOnly expectedDate,
+        PaymentMethod? paymentMethod = null,
+        Wallet? wallet = null) => Transaction.Plan(
+            subcategory.Category.UserId,
+            subcategory.Type,
+            Description,
+            subcategory,
+            expectedDate,
+            new Money(10m, Currency.Usd),
+            paymentMethod,
+            wallet,
+            null,
+            UtcNow).Value;
 }
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → errores de compilación `CS0234` (`Transactions.Plan`) y `CS0246` (`PlanTransactionCommand`, `PlanTransactionHandler`, `PlanTransactionValidator`)

- [x] Implementar

`src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Plan;

// TransactionDate is the expected date
public sealed record PlanTransactionCommand(
    TransactionType? Type,
    Guid SubcategoryId,
    Guid? PaymentMethodId,
    Guid? WalletId,
    string Description,
    DateOnly TransactionDate,
    string CurrencyCode,
    decimal Amount,
    string? Notes) : ICommand<Guid>;
```

`src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Plan;

internal sealed class PlanTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<PlanTransactionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        PlanTransactionCommand command,
        CancellationToken cancellationToken)
    {
        // Get subcategory
        Result<Subcategory> subcategory = await dbContext.GetSubcategoryAsync(
            command.SubcategoryId,
            userContext.UserId,
            cancellationToken);

        if (!subcategory.IsSuccessful)
        {
            return Result.Fail<Guid>(subcategory.Error);
        }

        // Get payment method and wallet
        Result<PaymentSource> source = await dbContext.GetPaymentSourceAsync(
            command.PaymentMethodId,
            command.WalletId,
            userContext.UserId,
            cancellationToken);

        if (!source.IsSuccessful)
        {
            return Result.Fail<Guid>(source.Error);
        }

        // Plan transaction
        Result<Transaction> result = Transaction.Plan(
            userContext.UserId,
            command.Type!.Value,
            command.Description,
            subcategory.Value,
            command.TransactionDate,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            source.Value.PaymentMethod,
            source.Value.Wallet,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        dbContext.Transactions.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
```

`src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Plan;

internal sealed class PlanTransactionValidator : AbstractValidator<PlanTransactionCommand>
{
    public PlanTransactionValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Type).NotNull().IsInEnum();

        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.Description).MustBeValidName(Transaction.MaxDescriptionLength);

        // Today is in UTC, so the person's local day can still be yesterday
        RuleFor(x => x.TransactionDate)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .WithMessage("'{PropertyName}' must be today or in the future.");

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.Notes).MaximumLength(Transaction.MaxNotesLength);
    }
}
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 174 tests, 0 fallos

- [x] Commit: `Plan transactions that have not happened yet` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionCommand.cs
git add src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionHandler.cs
git add src/Aurora.Coinly.Application/Transactions/Plan/PlanTransactionValidator.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/Plan/PlanTransactionHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/Plan/PlanTransactionValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionCommandData.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Plan transactions that have not happened yet"
```

### Tarea 13: confirmar y descartar en Application

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionValidator.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Discard/DiscardTransactionCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Discard/DiscardTransactionHandler.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/Confirm/ConfirmTransactionHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/Discard/DiscardTransactionHandlerTests.cs`

Sin método ni wallet en la petición, se usa el planificado. El `Include` del wallet del método es necesario para pagar de contado (COI-17.1 a COI-17.5, COI-16.3).

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Transactions/Confirm/ConfirmTransactionHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Confirm;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Confirm;

public sealed class ConfirmTransactionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ConfirmTransactionHandler _handler;

    public ConfirmTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _dbContext.Seed(c => c.PaymentMethods);
        _dbContext.Seed(c => c.Wallets);
        _handler = new ConfirmTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_UseThePlannedWallet_When_NoOtherIsGiven()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Transaction transaction = SeedPlanned(TransactionType.Income, wallet: wallet);

        // Act
        Result result = await Handle(transaction.Id, null, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.IsPaid.Should().BeTrue();
        transaction.PaymentDate.Should().Be(TransactionCommandData.Today);
        wallet.Balance.Amount.Should().Be(1025m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_UseTheGivenMethod_When_ItIsOther()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
        Transaction transaction = SeedPlanned(
            TransactionType.Expense,
            PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.UserId));
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await Handle(transaction.Id, method.Id, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.IsPaid.Should().BeTrue();
        transaction.PaymentMethodId.Should().Be(method.Id);
        wallet.Balance.Amount.Should().Be(975m);
    }

    [Fact]
    public async Task Should_SaveNothing_When_ItCannotBeConfirmed()
    {
        // Arrange
        Transaction transaction = SeedPlanned(TransactionType.Expense);

        // Act
        Result result = await Handle(transaction.Id, null, null);

        // Assert
        await AssertNothingIsSaved(transaction, result, TransactionErrors.PaymentMethodRequired);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Transaction transaction = SeedPlanned(TransactionType.Expense, userId: TransactionCommandData.OtherUserId);

        // Act
        Result result = await Handle(transaction.Id, null, null);

        // Assert
        await AssertNothingIsSaved(transaction, result, TransactionErrors.NotFound);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_TheNewMethodOrWalletBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.OtherUserId);
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, method);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Transaction expense = SeedPlanned(TransactionType.Expense);
        Result withMethod = await Handle(expense.Id, method.Id, null);
        Transaction income = SeedPlanned(TransactionType.Income);
        Result withWallet = await Handle(income.Id, null, wallet.Id);

        // Assert
        await AssertNothingIsSaved(expense, withMethod, PaymentMethodErrors.NotFound);
        await AssertNothingIsSaved(income, withWallet, WalletErrors.NotFound);
    }

    [Theory]
    [InlineData(0, 25, true)]
    [InlineData(-30, 25, true)]
    [InlineData(1, 25, false)]
    [InlineData(0, 0, false)]
    public void Should_RejectFutureDatesAndEmptyAmounts_When_Validating(int daysFromToday, int amount, bool isValid)
    {
        // Arrange
        var validator = new ConfirmTransactionValidator(_dateTimeService);
        var command = new ConfirmTransactionCommand(
            Guid.NewGuid(),
            TransactionCommandData.Today.AddDays(daysFromToday),
            amount,
            null,
            null);

        // Act & Assert
        validator.Validate(command).IsValid.Should().Be(isValid);
    }

    private Task<Result> Handle(Guid id, Guid? paymentMethodId, Guid? walletId) => _handler.Handle(
        new ConfirmTransactionCommand(id, TransactionCommandData.Today, 25m, paymentMethodId, walletId),
        CancellationToken.None);

    private async Task AssertNothingIsSaved(Transaction transaction, Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        transaction.Status.Should().Be(TransactionStatus.Planned);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Transaction SeedPlanned(
        TransactionType type,
        PaymentMethod? paymentMethod = null,
        Wallet? wallet = null,
        Guid? userId = null)
    {
        Transaction transaction = TransactionCommandData.GetPlannedTransaction(
            TransactionCommandData.GetSubcategory(userId ?? TransactionCommandData.UserId, type),
            TransactionCommandData.Today.AddDays(10),
            paymentMethod,
            wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        return transaction;
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/Discard/DiscardTransactionHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Discard;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Discard;

public sealed class DiscardTransactionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly DiscardTransactionHandler _handler;

    public DiscardTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _handler = new DiscardTransactionHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_DeleteIt_When_ItIsPlanned()
    {
        // Arrange
        Transaction transaction = GetPlanned(TransactionCommandData.UserId);
        DbSet<Transaction> transactions = _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(new DiscardTransactionCommand(transaction.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transactions.Received(1).Remove(transaction);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_DeleteNothing_When_ItIsNotPlanned()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPendingExpense(
            TransactionCommandData.GetSubcategory(TransactionCommandData.UserId),
            TransactionCommandData.Today);

        // Act & Assert
        await AssertNothingIsDeleted(transaction, TransactionErrors.NotPlanned);
    }

    [Fact]
    public Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser() =>
        AssertNothingIsDeleted(GetPlanned(TransactionCommandData.OtherUserId), TransactionErrors.NotFound);

    private async Task AssertNothingIsDeleted(Transaction transaction, BaseError error)
    {
        DbSet<Transaction> transactions = _dbContext.Seed(c => c.Transactions, transaction);

        Result result = await _handler.Handle(new DiscardTransactionCommand(transaction.Id), CancellationToken.None);

        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        transactions.DidNotReceive().Remove(Arg.Any<Transaction>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static Transaction GetPlanned(Guid userId) => TransactionCommandData.GetPlannedTransaction(
        TransactionCommandData.GetSubcategory(userId),
        TransactionCommandData.Today.AddDays(10));
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → errores de compilación `CS0234` (`Transactions.Confirm`, `Transactions.Discard`) y `CS0246` (`ConfirmTransactionHandler`, `DiscardTransactionHandler`)

- [x] Implementar

`src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Confirm;

public sealed record ConfirmTransactionCommand(
    Guid Id,
    DateOnly TransactionDate,
    decimal Amount,
    Guid? PaymentMethodId,
    Guid? WalletId) : ICommand;
```

`src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Confirm;

internal sealed class ConfirmTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ConfirmTransactionCommand>
{
    public async Task<Result> Handle(
        ConfirmTransactionCommand command,
        CancellationToken cancellationToken)
    {
        // Get transaction, with the planned method and wallet
        Transaction? transaction = await dbContext
            .Transactions
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .Include(x => x.PaymentMethod)
            .ThenInclude(x => x!.Wallet)
            .Include(x => x.Wallet)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (transaction is null)
        {
            return Result.Fail(TransactionErrors.NotFound);
        }

        // Get the other payment method or wallet, if given
        Result<PaymentSource> source = await dbContext.GetPaymentSourceAsync(
            command.PaymentMethodId,
            command.WalletId,
            userContext.UserId,
            cancellationToken);

        if (!source.IsSuccessful)
        {
            return Result.Fail(source.Error);
        }

        // Confirm transaction
        Result<Transaction> result = transaction.Confirm(
            command.TransactionDate,
            command.Amount,
            source.Value.PaymentMethod,
            source.Value.Wallet,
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

`src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Confirm;

internal sealed class ConfirmTransactionValidator : AbstractValidator<ConfirmTransactionCommand>
{
    public ConfirmTransactionValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.TransactionDate)
            .NotEmpty()
            .LessThanOrEqualTo(_ => dateTimeService.Today)
            .WithMessage("'{PropertyName}' must be today or in the past.");

        RuleFor(x => x.Amount).MustBePositiveAmount();
    }
}
```

`src/Aurora.Coinly.Application/Transactions/Discard/DiscardTransactionCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Discard;

public sealed record DiscardTransactionCommand(Guid Id) : ICommand;
```

`src/Aurora.Coinly.Application/Transactions/Discard/DiscardTransactionHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Discard;

internal sealed class DiscardTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : ICommandHandler<DiscardTransactionCommand>
{
    public async Task<Result> Handle(
        DiscardTransactionCommand command,
        CancellationToken cancellationToken)
    {
        // Get transaction
        Transaction? transaction = await dbContext
            .Transactions
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (transaction is null)
        {
            return Result.Fail(TransactionErrors.NotFound);
        }

        // Discard transaction
        Result result = transaction.Discard();

        if (!result.IsSuccessful)
        {
            return result;
        }

        // The only real deletion in Coinly: it never happened, so there is nothing to keep
        dbContext.Transactions.Remove(transaction);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 186 tests, 0 fallos

- [x] Commit: `Confirm and discard planned transactions` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionCommand.cs
git add src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionHandler.cs
git add src/Aurora.Coinly.Application/Transactions/Confirm/ConfirmTransactionValidator.cs
git add src/Aurora.Coinly.Application/Transactions/Discard/DiscardTransactionCommand.cs
git add src/Aurora.Coinly.Application/Transactions/Discard/DiscardTransactionHandler.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/Confirm/ConfirmTransactionHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/Discard/DiscardTransactionHandlerTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Confirm and discard planned transactions"
```

### Tarea 14: editar en Application

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Transactions/Update/UpdateBudgetOnTransactionRecategorizedEventHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionValidator.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/Update/UpdateTransactionHandlerTests.cs`

El validator no mira si la fecha es pasada o futura, porque depende del estado: lo comprueba el dominio. Un cambio de categoría en una pagada la mueve de presupuesto con su evento (COI-15.1 a COI-15.5).

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Transactions/Update/UpdateTransactionHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Update;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Update;

public sealed class UpdateTransactionHandlerTests
{
    private readonly Category _category = CategoryCommandData.GetCategory(
        TransactionCommandData.UserId,
        "Transporte",
        TransactionType.Expense,
        "Combustible",
        "Peajes");
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly UpdateTransactionHandler _handler;

    public UpdateTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _dbContext.Seed(c => c.Categories, _category);
        _dbContext.Seed(c => c.Subcategories, _category.Subcategories);
        _dbContext.Seed(c => c.PaymentMethods);
        _dbContext.Seed(c => c.Wallets);
        _handler = new UpdateTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeTheData_When_ItIsPending()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.UserId);
        Transaction transaction = SeedPendingExpense();
        _dbContext.Seed(c => c.PaymentMethods, method);
        UpdateTransactionCommand command = GetCommand(transaction) with
        {
            SubcategoryId = _category.Subcategories.Last().Id,
            PaymentMethodId = method.Id,
            Description = "Peaje",
            TransactionDate = new DateOnly(2026, 2, 25),
            Amount = 3.5m,
            Notes = "Ida y vuelta"
        };

        // Act
        Result result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.SubcategoryId.Should().Be(command.SubcategoryId);
        transaction.PaymentMethodId.Should().Be(method.Id);
        transaction.Description.Should().Be("Peaje");
        transaction.TransactionDate.Should().Be(command.TransactionDate);
        transaction.MaxPaymentDate.Should().Be(method.GetMaxPaymentDate(command.TransactionDate));
        transaction.Amount.Should().Be(new Money(3.5m, Currency.Usd));
        transaction.Notes.Should().Be("Ida y vuelta");
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_ItIsPaidAndTheAmountChanges()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(
            _category.Subcategories.First(),
            TransactionCommandData.Today,
            wallet);
        Seed(transaction);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result unchanged = await _handler.Handle(
            GetCommand(transaction) with { Description = "Gasolina" },
            CancellationToken.None);
        _dbContext.ClearReceivedCalls();
        Result changed = await _handler.Handle(
            GetCommand(transaction) with { Amount = 11m },
            CancellationToken.None);

        // Assert
        unchanged.IsSuccessful.Should().BeTrue();
        transaction.Description.Should().Be("Gasolina");
        await AssertNothingIsSaved(changed, TransactionErrors.PaidDataNotEditable);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPendingExpense(
            TransactionCommandData.GetSubcategory(TransactionCommandData.OtherUserId),
            TransactionCommandData.Today);
        Seed(transaction);

        // Act
        Result result = await _handler.Handle(GetCommand(transaction), CancellationToken.None);

        // Assert
        await AssertNothingIsSaved(result, TransactionErrors.NotFound);
    }

    [Fact]
    public async Task Should_ReturnNotFoundErrors_When_TheNewDataBelongsToOtherUser()
    {
        // Arrange
        Subcategory subcategory = TransactionCommandData.GetSubcategory(TransactionCommandData.OtherUserId);
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.OtherUserId);
        Transaction transaction = SeedPendingExpense();
        _dbContext.Seed(c => c.Subcategories, [.. _category.Subcategories, subcategory]);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result withSubcategory = await _handler.Handle(
            GetCommand(transaction) with { SubcategoryId = subcategory.Id },
            CancellationToken.None);
        Result withMethod = await _handler.Handle(
            GetCommand(transaction) with { PaymentMethodId = method.Id },
            CancellationToken.None);

        // Assert
        await AssertNothingIsSaved(withSubcategory, CategoryErrors.SubcategoryNotFound);
        await AssertNothingIsSaved(withMethod, PaymentMethodErrors.NotFound);
    }

    [Fact]
    public void Should_RejectInvalidData_When_Validating()
    {
        // Arrange
        var validator = new UpdateTransactionValidator();
        UpdateTransactionCommand command = GetCommand(SeedPendingExpense());

        // Act & Assert
        validator.Validate(command).IsValid.Should().BeTrue();
        validator.Validate(command with { SubcategoryId = Guid.Empty }).IsValid.Should().BeFalse();
        validator.Validate(command with { Description = " ab " }).IsValid.Should().BeFalse();
        validator.Validate(command with { TransactionDate = default }).IsValid.Should().BeFalse();
        validator.Validate(command with { CurrencyCode = "XXX" }).IsValid.Should().BeFalse();
        validator.Validate(command with { Amount = 0m }).IsValid.Should().BeFalse();
    }

    // What a client sends when it changes nothing
    private static UpdateTransactionCommand GetCommand(Transaction transaction) => new(
        transaction.Id,
        transaction.SubcategoryId,
        transaction.PaymentMethodId,
        transaction.WalletId,
        transaction.Description,
        transaction.TransactionDate,
        transaction.Amount.Currency.Code,
        transaction.Amount.Amount,
        transaction.Notes);

    private async Task AssertNothingIsSaved(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Transaction SeedPendingExpense()
    {
        Transaction transaction = TransactionCommandData.GetPendingExpense(
            _category.Subcategories.First(),
            TransactionCommandData.Today);
        Seed(transaction);

        return transaction;
    }

    private void Seed(Transaction transaction)
    {
        _dbContext.Seed(c => c.Transactions, transaction);
        _dbContext.Seed(c => c.PaymentMethods, transaction.PaymentMethod!);
    }
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → errores de compilación `CS0234` (`Transactions.Update`) y `CS0246` (`UpdateTransactionCommand`, `UpdateTransactionHandler`)

- [x] Implementar

`src/Aurora.Coinly.Application/Transactions/Update/UpdateBudgetOnTransactionRecategorizedEventHandler.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.ReassignTransaction;

namespace Aurora.Coinly.Application.Transactions.Update;

internal sealed class UpdateBudgetOnTransactionRecategorizedEventHandler(
    ICommandHandler<ReassignTransactionBudgetCommand> handler) : IDomainEventHandler<TransactionRecategorizedEvent>
{
    public async Task Handle(
        TransactionRecategorizedEvent notification,
        CancellationToken cancellationToken)
    {
        var command = new ReassignTransactionBudgetCommand(notification.TransactionId);

        Result result = await handler.Handle(command, cancellationToken);

        if (!result.IsSuccessful)
        {
            throw new AuroraCoinlyException(nameof(ReassignTransactionBudgetCommand), result.Error);
        }
    }
}
```

`src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Update;

public sealed record UpdateTransactionCommand(
    Guid Id,
    Guid SubcategoryId,
    Guid? PaymentMethodId,
    Guid? WalletId,
    string Description,
    DateOnly TransactionDate,
    string CurrencyCode,
    decimal Amount,
    string? Notes) : ICommand;
```

`src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Update;

internal sealed class UpdateTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UpdateTransactionCommand>
{
    public async Task<Result> Handle(
        UpdateTransactionCommand command,
        CancellationToken cancellationToken)
    {
        // Get transaction
        Transaction? transaction = await dbContext
            .Transactions
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .Include(x => x.PaymentMethod)
            .Include(x => x.Wallet)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (transaction is null)
        {
            return Result.Fail(TransactionErrors.NotFound);
        }

        // Get subcategory
        Result<Subcategory> subcategory = await dbContext.GetSubcategoryAsync(
            command.SubcategoryId,
            userContext.UserId,
            cancellationToken);

        if (!subcategory.IsSuccessful)
        {
            return Result.Fail(subcategory.Error);
        }

        // Get payment method and wallet
        Result<PaymentSource> source = await dbContext.GetPaymentSourceAsync(
            command.PaymentMethodId,
            command.WalletId,
            userContext.UserId,
            cancellationToken);

        if (!source.IsSuccessful)
        {
            return Result.Fail(source.Error);
        }

        // Update transaction
        Result<Transaction> result = transaction.Update(
            command.Description,
            subcategory.Value,
            command.TransactionDate,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            source.Value.PaymentMethod,
            source.Value.Wallet,
            command.Notes,
            dateTimeService.Today,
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

`src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Update;

internal sealed class UpdateTransactionValidator : AbstractValidator<UpdateTransactionCommand>
{
    public UpdateTransactionValidator()
    {
        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.Description).MustBeValidName(Transaction.MaxDescriptionLength);

        // Whether it can be in the past or in the future depends on the status, so the transaction checks it
        RuleFor(x => x.TransactionDate).NotEmpty();

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.Notes).MaximumLength(Transaction.MaxNotesLength);
    }
}
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 191 tests, 0 fallos

- [x] Commit: `Edit transactions and move them to the budget of their new category` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Transactions/Update/UpdateBudgetOnTransactionRecategorizedEventHandler.cs
git add src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionCommand.cs
git add src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionHandler.cs
git add src/Aurora.Coinly.Application/Transactions/Update/UpdateTransactionValidator.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/Update/UpdateTransactionHandlerTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Edit transactions and move them to the budget of their new category"
```

### Tarea 15: anular en Application

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionValidator.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/Void/VoidTransactionHandlerTests.cs`

La fecha de la anulación es el día de la persona, que envía el cliente: se aceptan hoy y ayer en UTC (COI-13.1, COI-13.3 a COI-13.5).

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Transactions/Void/VoidTransactionHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Void;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Void;

public sealed class VoidTransactionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly VoidTransactionHandler _handler;

    public VoidTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _handler = new VoidTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public async Task Should_PutTheMoneyBack_When_ItIsPaid(TransactionType type)
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Transaction transaction = SeedPaid(type, TransactionCommandData.UserId, wallet);
        DateOnly voidedOn = TransactionCommandData.Today.AddDays(-1);

        // Act
        Result result = await _handler.Handle(
            new VoidTransactionCommand(transaction.Id, voidedOn),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Voided);
        wallet.Balance.Amount.Should().Be(1000m);
        wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.Voided && x.Date == voidedOn);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_ItIsPlanned()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPlannedTransaction(
            TransactionCommandData.GetSubcategory(TransactionCommandData.UserId),
            TransactionCommandData.Today);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(
            new VoidTransactionCommand(transaction.Id, TransactionCommandData.Today),
            CancellationToken.None);

        // Assert
        await AssertNothingIsSaved(result, TransactionErrors.IsPlanned);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.OtherUserId);
        Transaction transaction = SeedPaid(TransactionType.Expense, TransactionCommandData.OtherUserId, wallet);

        // Act
        Result result = await _handler.Handle(
            new VoidTransactionCommand(transaction.Id, TransactionCommandData.Today),
            CancellationToken.None);

        // Assert
        await AssertNothingIsSaved(result, TransactionErrors.NotFound);
        transaction.IsPaid.Should().BeTrue();
    }

    [Theory]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Should_AcceptOnlyTodayOrYesterday_When_ValidatingVoidedOn(int daysFromToday, bool isValid)
    {
        // Arrange
        var validator = new VoidTransactionValidator(_dateTimeService);
        var command = new VoidTransactionCommand(Guid.NewGuid(), TransactionCommandData.Today.AddDays(daysFromToday));

        // Act & Assert
        validator.Validate(command).IsValid.Should().Be(isValid);
    }

    private async Task AssertNothingIsSaved(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Transaction SeedPaid(TransactionType type, Guid userId, Wallet wallet)
    {
        Transaction transaction = TransactionCommandData.GetPaidTransaction(
            TransactionCommandData.GetSubcategory(userId, type),
            TransactionCommandData.Today,
            wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        return transaction;
    }
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → errores de compilación `CS0234` (`Transactions.Void`) y `CS0246` (`VoidTransactionHandler`)

- [x] Implementar

`src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Void;

public sealed record VoidTransactionCommand(
    Guid Id,
    DateOnly VoidedOn) : ICommand;
```

`src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Void;

internal sealed class VoidTransactionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<VoidTransactionCommand>
{
    public async Task<Result> Handle(
        VoidTransactionCommand command,
        CancellationToken cancellationToken)
    {
        // Get transaction
        Transaction? transaction = await dbContext
            .Transactions
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .Include(x => x.Wallet)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (transaction is null)
        {
            return Result.Fail(TransactionErrors.NotFound);
        }

        // Void transaction
        Result<Transaction> result = transaction.Void(command.VoidedOn, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.Void;

internal sealed class VoidTransactionValidator : AbstractValidator<VoidTransactionCommand>
{
    public VoidTransactionValidator(IDateTimeService dateTimeService)
    {
        // Today is in UTC, so the person's local day can still be yesterday
        RuleFor(x => x.VoidedOn)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today);
    }
}
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 199 tests, 0 fallos

- [x] Commit: `Void transactions registered by mistake` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionCommand.cs
git add src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionHandler.cs
git add src/Aurora.Coinly.Application/Transactions/Void/VoidTransactionValidator.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/Void/VoidTransactionHandlerTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Void transactions registered by mistake"
```

### Tarea 16: filtrar la lista y señalar las vencidas

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdQuery.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdValidator.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/GetById/TransactionResponse.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListQuery.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListValidator.cs`
- Crear: `src/Aurora.Coinly.Application/Transactions/GetList/TransactionSummaryResponse.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/TransactionModel.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/GetById/GetTransactionByIdHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/GetList/GetTransactionListHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionQueryValidatorTests.cs`

La lista y el detalle tienen cada uno su respuesta. `isOverdue` se calcula en SQL con el día que envía el cliente, o con hoy en UTC si no lo envía. Sin estado, la lista oculta las anuladas (COI-18.1 a COI-18.5).

> Desviación: después de la revisión final se eliminaron `DisplayDateType` y los campos `DisplayDate` y `DisplayDateType` de la lista, que filtra solo por la fecha de la transacción.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Transactions/GetById/GetTransactionByIdHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.GetById;

namespace Aurora.Coinly.Application.UnitTests.Transactions.GetById;

public sealed class GetTransactionByIdHandlerTests
{
    private static readonly DateOnly Day = new(2026, 3, 10);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly GetTransactionByIdHandler _handler;

    public GetTransactionByIdHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _handler = new GetTransactionByIdHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ReturnIt_When_ItIsVoided()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Subcategory subcategory = TransactionCommandData.GetSubcategory(TransactionCommandData.UserId);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(subcategory, Day, wallet);
        transaction.Void(TransactionCommandData.Today, TransactionCommandData.UtcNow);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result<TransactionResponse> result = await _handler.Handle(
            new GetTransactionByIdQuery(transaction.Id, null),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Status.Should().Be(TransactionStatus.Voided);
        result.Value.Category.SubcategoryId.Should().Be(subcategory.Id);
        result.Value.PaymentMethod!.PaymentMethodId.Should().Be(transaction.PaymentMethodId!.Value);
        result.Value.Wallet!.WalletId.Should().Be(wallet.Id);
        result.Value.IsOverdue.Should().BeFalse();
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(11, true)]
    public async Task Should_FlagIt_When_ItsExpectedDatePassed(int marchDay, bool isOverdue)
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPlannedTransaction(
            TransactionCommandData.GetSubcategory(TransactionCommandData.UserId),
            Day);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result<TransactionResponse> result = await _handler.Handle(
            new GetTransactionByIdQuery(transaction.Id, new DateOnly(2026, 3, marchDay)),
            CancellationToken.None);

        // Assert
        result.Value.IsOverdue.Should().Be(isOverdue);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPendingExpense(
            TransactionCommandData.GetSubcategory(TransactionCommandData.OtherUserId),
            Day);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result<TransactionResponse> result = await _handler.Handle(
            new GetTransactionByIdQuery(transaction.Id, null),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotFound);
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/GetList/GetTransactionListHandlerTests.cs` (nuevo):

```csharp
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
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionQueryValidatorTests.cs` (nuevo):

```csharp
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
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → errores de compilación `CS0246` (`TransactionSummaryResponse`, `TransactionResponse`), `CS0117` (`GetTransactionListQuery.WalletId`) y `CS1729` (`GetTransactionByIdQuery`)

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Application/Transactions/TransactionModel.cs
```

`src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs` (cambios):

```diff
@@ -2,35 +2,34 @@
 
 internal sealed class GetTransactionByIdHandler(
     ICoinlyDbContext dbContext,
-    IUserContext userContext) : IQueryHandler<GetTransactionByIdQuery, TransactionModel>
+    IUserContext userContext,
+    IDateTimeService dateTimeService) : IQueryHandler<GetTransactionByIdQuery, TransactionResponse>
 {
-    public async Task<Result<TransactionModel>> Handle(
-        GetTransactionByIdQuery request,
+    public async Task<Result<TransactionResponse>> Handle(
+        GetTransactionByIdQuery query,
         CancellationToken cancellationToken)
     {
+        DateOnly today = query.Today ?? dateTimeService.Today;
+
         // Get transaction
-        var query = dbContext
+        TransactionResponse? transaction = await dbContext
             .Transactions
             .AsNoTracking()
-            .Where(x => x.Id == request.Id && x.UserId == userContext.UserId)
-            .AsQueryable();
-
-        // Project to transaction models
-        TransactionModel transaction = await query
-            .Select(x => new TransactionModel(
+            .Where(x => x.Id == query.Id && x.UserId == userContext.UserId)
+            .Select(x => new TransactionResponse(
                 x.Id,
                 x.Description,
                 x.TransactionDate,
                 x.MaxPaymentDate,
                 x.PaymentDate,
-                x.TransactionDate,
-                DisplayDateType.TransactionDate,
                 x.Amount.Currency.Code,
                 x.Amount.Amount,
                 x.Subcategory.Category.Type,
                 x.Status,
-                x.IsPaid,
-                new TransactionCategoryModel(
+                x.Status == TransactionStatus.Paid,
+                (x.Status == TransactionStatus.Pending && x.MaxPaymentDate < today) ||
+                (x.Status == TransactionStatus.Planned && x.TransactionDate < today),
+                new TransactionCategoryResponse(
                     x.Subcategory.Category.Id,
                     x.Subcategory.Category.Name,
                     x.Subcategory.Id,
@@ -40,27 +39,26 @@
                     x.Subcategory.Category.Color.Value),
                 x.PaymentMethod == null
                     ? null
-                    : new TransactionPaymentMethodModel(
+                    : new TransactionPaymentMethodResponse(
                         x.PaymentMethod.Id,
                         x.PaymentMethod.Name,
                         x.PaymentMethod.Type),
                 x.Wallet == null
                     ? null
-                    : new TransactionWalletModel(
+                    : new TransactionWalletResponse(
                         x.Wallet.Id,
                         x.Wallet.Name,
                         x.Wallet.Type,
                         x.Wallet.Icon.Value,
                         x.Wallet.Color.Value),
                 x.Notes))
-            .FirstOrDefaultAsync(cancellationToken);
+            .SingleOrDefaultAsync(cancellationToken);
 
         if (transaction is null)
         {
-            return Result.Fail<TransactionModel>(TransactionErrors.NotFound);
+            return Result.Fail<TransactionResponse>(TransactionErrors.NotFound);
         }
 
-        // Return transaction model
         return transaction;
     }
 }
```

`src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdQuery.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Transactions.GetById;

public sealed record GetTransactionByIdQuery(
    Guid Id,
    DateOnly? Today) : IQuery<TransactionResponse>;
```

`src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.GetById;

internal sealed class GetTransactionByIdValidator : AbstractValidator<GetTransactionByIdQuery>
{
    public GetTransactionByIdValidator(IDateTimeService dateTimeService)
    {
        // Today is in UTC, so the person's local day can be yesterday or tomorrow
        RuleFor(x => x.Today)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today.AddDays(1));
    }
}
```

`src/Aurora.Coinly.Application/Transactions/GetById/TransactionResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.GetById;

public sealed record TransactionResponse(
    Guid TransactionId,
    string Description,
    DateOnly TransactionDate,
    DateOnly MaxPaymentDate,
    DateOnly? PaymentDate,
    string Currency,
    decimal Amount,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionStatus Status,
    bool IsPaid,
    bool IsOverdue,
    TransactionCategoryResponse Category,
    TransactionPaymentMethodResponse? PaymentMethod,
    TransactionWalletResponse? Wallet,
    string? Notes);

public sealed record TransactionCategoryResponse(
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    string Icon,
    string Color);

public sealed record TransactionPaymentMethodResponse(
    Guid PaymentMethodId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    PaymentMethodType Type);

public sealed record TransactionWalletResponse(
    Guid WalletId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    string Icon,
    string Color);
```

`src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Transactions.GetList;

internal sealed class GetTransactionListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : IQueryHandler<GetTransactionListQuery, IReadOnlyCollection<TransactionSummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<TransactionSummaryResponse>>> Handle(
        GetTransactionListQuery query,
        CancellationToken cancellationToken)
    {
        Result<DateRange> dateRangeResult = DateRange.Create(query.DateFrom, query.DateTo);
        if (!dateRangeResult.IsSuccessful)
        {
            return Result.Fail<IReadOnlyCollection<TransactionSummaryResponse>>(dateRangeResult.Error);
        }

        DateRange dateRange = dateRangeResult.Value;
        DateOnly today = query.Today ?? dateTimeService.Today;

        // Get transactions
        IQueryable<Transaction> transactionsQuery = dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId);

        transactionsQuery = query.DisplayDateType == DisplayDateType.TransactionDate
            ? transactionsQuery.Where(x => x.TransactionDate >= dateRange.Start && x.TransactionDate <= dateRange.End)
            : transactionsQuery.Where(x => x.PaymentDate >= dateRange.Start && x.PaymentDate <= dateRange.End);

        // Voided transactions are only shown when they are asked for
        transactionsQuery = query.Status is null
            ? transactionsQuery.Where(x => x.Status != TransactionStatus.Voided)
            : transactionsQuery.Where(x => x.Status == query.Status);

        if (query.CategoryId is not null)
        {
            transactionsQuery = transactionsQuery.Where(x => x.Subcategory.CategoryId == query.CategoryId.Value);
        }

        if (query.SubcategoryId is not null)
        {
            transactionsQuery = transactionsQuery.Where(x => x.SubcategoryId == query.SubcategoryId.Value);
        }

        if (query.PaymentMethodId is not null)
        {
            transactionsQuery = transactionsQuery.Where(x => x.PaymentMethodId == query.PaymentMethodId.Value);
        }

        if (query.WalletId is not null)
        {
            transactionsQuery = transactionsQuery.Where(x => x.WalletId == query.WalletId.Value);
        }

        if (query.Type is not null)
        {
            transactionsQuery = transactionsQuery.Where(x => x.Subcategory.Category.Type == query.Type.Value);
        }

        // Project to responses
        List<TransactionSummaryResponse> transactions = await transactionsQuery
            .OrderBy(x => x.TransactionDate)
            .ThenBy(x => x.CreatedOnUtc)
            .Select(x => new TransactionSummaryResponse(
                x.Id,
                x.Description,
                x.TransactionDate,
                x.MaxPaymentDate,
                x.PaymentDate,
                query.DisplayDateType == DisplayDateType.TransactionDate ? x.TransactionDate : x.PaymentDate ?? x.TransactionDate,
                query.DisplayDateType,
                x.Amount.Currency.Code,
                x.Amount.Amount,
                x.Subcategory.Category.Type,
                x.Status,
                x.Status == TransactionStatus.Paid,
                (x.Status == TransactionStatus.Pending && x.MaxPaymentDate < today) ||
                (x.Status == TransactionStatus.Planned && x.TransactionDate < today),
                new TransactionSummaryCategoryResponse(
                    x.Subcategory.Category.Id,
                    x.Subcategory.Category.Name,
                    x.Subcategory.Id,
                    x.Subcategory.Name,
                    x.Subcategory.Category.Type,
                    x.Subcategory.Category.Icon.Value,
                    x.Subcategory.Category.Color.Value),
                x.PaymentMethod == null
                    ? null
                    : new TransactionSummaryPaymentMethodResponse(
                        x.PaymentMethod.Id,
                        x.PaymentMethod.Name,
                        x.PaymentMethod.Type),
                x.Wallet == null
                    ? null
                    : new TransactionSummaryWalletResponse(
                        x.Wallet.Id,
                        x.Wallet.Name,
                        x.Wallet.Type,
                        x.Wallet.Icon.Value,
                        x.Wallet.Color.Value),
                x.Notes))
            .ToListAsync(cancellationToken);

        return transactions;
    }
}
```

`src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListQuery.cs` (cambios):

```diff
@@ -7,4 +7,7 @@
     Guid? CategoryId,
     Guid? SubcategoryId,
     Guid? PaymentMethodId,
-    DisplayDateType DisplayDateType) : IQuery<IReadOnlyCollection<TransactionModel>>;
+    Guid? WalletId,
+    TransactionType? Type,
+    DisplayDateType DisplayDateType,
+    DateOnly? Today) : IQuery<IReadOnlyCollection<TransactionSummaryResponse>>;
```

`src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.GetList;

internal sealed class GetTransactionListValidator : AbstractValidator<GetTransactionListQuery>
{
    public GetTransactionListValidator(IDateTimeService dateTimeService)
    {
        // Today is in UTC, so the person's local day can be yesterday or tomorrow
        RuleFor(x => x.Today)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today.AddDays(1));
    }
}
```

`src/Aurora.Coinly.Application/Transactions/GetList/TransactionSummaryResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Transactions.GetList;

public sealed record TransactionSummaryResponse(
    Guid TransactionId,
    string Description,
    DateOnly TransactionDate,
    DateOnly MaxPaymentDate,
    DateOnly? PaymentDate,
    DateOnly DisplayDate,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    DisplayDateType DisplayDateType,
    string Currency,
    decimal Amount,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionStatus Status,
    bool IsPaid,
    bool IsOverdue,
    TransactionSummaryCategoryResponse Category,
    TransactionSummaryPaymentMethodResponse? PaymentMethod,
    TransactionSummaryWalletResponse? Wallet,
    string? Notes);

public sealed record TransactionSummaryCategoryResponse(
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    string Icon,
    string Color);

public sealed record TransactionSummaryPaymentMethodResponse(
    Guid PaymentMethodId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    PaymentMethodType Type);

public sealed record TransactionSummaryWalletResponse(
    Guid WalletId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    string Icon,
    string Color);
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 220 tests, 0 fallos

- [x] Commit: `Filter transactions by wallet and type and flag the overdue ones` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs
git add src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdQuery.cs
git add src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdValidator.cs
git add src/Aurora.Coinly.Application/Transactions/GetById/TransactionResponse.cs
git add src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs
git add src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListQuery.cs
git add src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListValidator.cs
git add src/Aurora.Coinly.Application/Transactions/GetList/TransactionSummaryResponse.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/GetById/GetTransactionByIdHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/GetList/GetTransactionListHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/TransactionQueryValidatorTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Filter transactions by wallet and type and flag the overdue ones"
```

### Tarea 17: mostrar la descripción actual

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Budgets/BudgetModel.cs`
- Modificar: `src/Aurora.Coinly.Application/Budgets/BudgetPeriodModel.cs`
- Modificar: `src/Aurora.Coinly.Application/Budgets/BudgetTransactionModel.cs`
- Modificar: `src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryHandler.cs`
- Modificar: `src/Aurora.Coinly.Domain/Budgets/BudgetTransaction.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Wallets/GetHistory/GetWalletHistoryHandlerTests.cs`

El historial del wallet y el detalle del presupuesto leen la descripción de la transacción, en lugar de su copia (COI-15.2). `BudgetTransaction` pierde la suya, y `transactionId` pasa a ser el de la transacción (supuesto 25).

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdHandlerTests.cs` (nuevo):

```csharp
using System.Runtime.CompilerServices;
using Aurora.Coinly.Application.Budgets;
using Aurora.Coinly.Application.Budgets.GetById;
using Aurora.Coinly.Application.UnitTests.Transactions;
using Aurora.Coinly.Domain.Budgets;

namespace Aurora.Coinly.Application.UnitTests.Budgets.GetById;

public sealed class GetBudgetByIdHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetBudgetByIdHandler _handler;

    public GetBudgetByIdHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _handler = new GetBudgetByIdHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ShowTheCurrentDescription_When_TransactionWasEdited()
    {
        // Arrange
        Subcategory subcategory = TransactionCommandData.GetSubcategory(TransactionCommandData.UserId);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 10));
        Budget budget = GetBudget(subcategory.Category);
        budget.AssignTransaction(transaction);
        transaction.Update(
            "Gasolina",
            subcategory,
            transaction.TransactionDate,
            transaction.Amount,
            transaction.PaymentMethod,
            transaction.Wallet,
            null,
            TransactionCommandData.Today,
            TransactionCommandData.UtcNow);
        _dbContext.Seed(c => c.Budgets, budget);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result<BudgetModel> result = await _handler.Handle(new GetBudgetByIdQuery(budget.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        BudgetPeriodModel march = result.Value.Periods.Single(x => x.Transactions.Count > 0);
        march.SpentAmount.Should().Be(10m);
        march.Transactions.Should().Equal(
            new BudgetTransactionModel(transaction.Id, "Gasolina", new DateOnly(2026, 3, 10), 10m));
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Budget budget = GetBudget(TransactionCommandData.GetSubcategory(TransactionCommandData.OtherUserId).Category);
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result<BudgetModel> result = await _handler.Handle(new GetBudgetByIdQuery(budget.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.NotFound);
    }

    // The factory only keeps the id of the category: EF Core loads the navigation
    private static Budget GetBudget(Category category)
    {
        var budget = Budget.Create(
            category.UserId,
            category,
            2026,
            BudgetFrequency.Monthly,
            new Money(100m, Currency.Usd),
            TransactionCommandData.UtcNow,
            new BudgetPeriodService());
        SetCategory(budget, category);

        return budget;
    }

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Category")]
    private static extern void SetCategory(Budget budget, Category category);
}
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/GetHistory/GetWalletHistoryHandlerTests.cs` (cambios):

```diff
@@ -1,3 +1,4 @@
+using Aurora.Coinly.Application.UnitTests.Transactions;
 using Aurora.Coinly.Application.Wallets.GetHistory;
 
 namespace Aurora.Coinly.Application.UnitTests.Wallets.GetHistory;
@@ -45,6 +46,39 @@
         result.Value.First().CounterpartWallet.Should().BeNull();
     }
 
+    [Fact]
+    public async Task Should_ShowTheCurrentDescription_When_TransactionWasEdited()
+    {
+        // Arrange
+        Wallet bank = WalletCommandData.GetDailyWallet(WalletCommandData.UserId, 500m);
+        Subcategory subcategory = TransactionCommandData.GetSubcategory(WalletCommandData.UserId);
+        Transaction transaction = TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 10), bank);
+        transaction.Update(
+            "Gasolina",
+            subcategory,
+            transaction.TransactionDate,
+            transaction.Amount,
+            transaction.PaymentMethod,
+            bank,
+            null,
+            WalletCommandData.Today,
+            WalletCommandData.UtcNow);
+        transaction.Void(new DateOnly(2026, 3, 15), WalletCommandData.UtcNow);
+        Seed(bank);
+        _dbContext.Seed(c => c.Transactions, transaction);
+
+        // Act
+        Result<IReadOnlyCollection<WalletOperationResponse>> result = await _handler.Handle(
+            new GetWalletHistoryQuery(bank.Id, From, To),
+            CancellationToken.None);
+
+        // Assert
+        result.Value.Select(x => (x.Type, x.Description, x.Amount)).Should().Equal(
+            (WalletHistoryType.InitialBalance, "Initial balance", 500m),
+            (WalletHistoryType.Expense, "Gasolina", -10m),
+            (WalletHistoryType.Voided, "Gasolina", 10m));
+    }
+
     [Fact]
     public async Task Should_ReturnOnlyThePeriod_When_ThereAreOlderOperations()
     {
@@ -81,6 +115,7 @@
 
     private void Seed(params Wallet[] wallets)
     {
+        _dbContext.Seed(c => c.Transactions);
         _dbContext.Seed(c => c.Wallets, wallets);
         _dbContext.Seed(c => c.WalletHistories, wallets.SelectMany(x => x.Operations));
     }
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → compila, con 2 fallos de 223, los dos llamados `Should_ShowTheCurrentDescription_When_TransactionWasEdited` (`GetWalletHistoryHandlerTests` y `GetBudgetByIdHandlerTests`)

- [x] Implementar

`src/Aurora.Coinly.Application/Budgets/BudgetModel.cs` (cambios):

```diff
@@ -20,7 +20,7 @@
 
 internal static class BudgetModelExtensions
 {
-    internal static BudgetModel ToModel(this Budget budget) => new(
+    internal static BudgetModel ToModel(this Budget budget, IReadOnlyDictionary<Guid, string> descriptions) => new(
         budget.Id,
         budget.Category.Id,
         new BudgetCategoryModel(
@@ -32,5 +32,5 @@
             budget.Category.IsArchived),
         budget.Year,
         budget.Frequency,
-        [.. budget.Periods.Select(x => x.ToModel()).OrderBy(x => x.PeriodBegins)]);
+        [.. budget.Periods.Select(x => x.ToModel(descriptions)).OrderBy(x => x.PeriodBegins)]);
 }
```

`src/Aurora.Coinly.Application/Budgets/BudgetPeriodModel.cs` (cambios):

```diff
@@ -12,7 +12,9 @@
 
 internal static class BudgetPeriodModelExtensions
 {
-    internal static BudgetPeriodModel ToModel(this BudgetPeriod period) => new(
+    internal static BudgetPeriodModel ToModel(
+        this BudgetPeriod period,
+        IReadOnlyDictionary<Guid, string> descriptions) => new(
         period.Id,
         period.Period.Start,
         period.Period.End,
@@ -20,5 +22,5 @@
         period.Limit.Amount,
         period.GetSpentAmount().Amount,
         period.IsExceeded(),
-        [.. period.Transactions.Select(x => x.ToModel()).OrderBy(x => x.Date)]);
+        [.. period.Transactions.Select(x => x.ToModel(descriptions)).OrderBy(x => x.Date)]);
 }
```

`src/Aurora.Coinly.Application/Budgets/BudgetTransactionModel.cs` (cambios):

```diff
@@ -8,9 +8,11 @@
 
 internal static class BudgetTransactionModelExtensions
 {
-    internal static BudgetTransactionModel ToModel(this BudgetTransaction budgetTransaction) => new(
-        budgetTransaction.Id,
-        budgetTransaction.Description,
+    internal static BudgetTransactionModel ToModel(
+        this BudgetTransaction budgetTransaction,
+        IReadOnlyDictionary<Guid, string> descriptions) => new(
+        budgetTransaction.TransactionId,
+        descriptions[budgetTransaction.TransactionId],
         budgetTransaction.TransactionDate,
         budgetTransaction.Amount.Amount);
 }
```

`src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdHandler.cs` (cambios):

```diff
@@ -5,7 +5,7 @@
     IUserContext userContext) : IQueryHandler<GetBudgetByIdQuery, BudgetModel>
 {
     public async Task<Result<BudgetModel>> Handle(
-        GetBudgetByIdQuery request,
+        GetBudgetByIdQuery query,
         CancellationToken cancellationToken)
     {
         // Get budget
@@ -15,14 +15,25 @@
             .Include(x => x.Periods)
             .ThenInclude(x => x.Transactions)
             .AsSplitQuery()
-            .SingleOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);
+            .AsNoTracking()
+            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);
 
         if (budget is null)
         {
             return Result.Fail<BudgetModel>(BudgetErrors.NotFound);
         }
 
+        // Get the current descriptions: a transaction can be renamed after it was added
+        List<Guid> transactionIds = [.. budget.Periods.SelectMany(x => x.Transactions).Select(x => x.TransactionId)];
+
+        Dictionary<Guid, string> descriptions = await dbContext
+            .Transactions
+            .AsNoTracking()
+            .Where(x => x.UserId == userContext.UserId && transactionIds.Contains(x.Id))
+            .Select(x => new { x.Id, x.Description })
+            .ToDictionaryAsync(x => x.Id, x => x.Description, cancellationToken);
+
         // Return budget model
-        return budget.ToModel();
+        return budget.ToModel(descriptions);
     }
 }
```

`src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs` (cambios):

```diff
@@ -1,11 +1,13 @@
-namespace Aurora.Coinly.Application.Budgets.GetList;
+using System.Collections.ObjectModel;
+
+namespace Aurora.Coinly.Application.Budgets.GetList;
 
 internal sealed class GetBudgetListHandler(
     ICoinlyDbContext dbContext,
     IUserContext userContext) : IQueryHandler<GetBudgetListQuery, IReadOnlyCollection<BudgetModel>>
 {
     public async Task<Result<IReadOnlyCollection<BudgetModel>>> Handle(
-        GetBudgetListQuery request,
+        GetBudgetListQuery query,
         CancellationToken cancellationToken)
     {
         // Get budgets
@@ -14,13 +16,13 @@
             .Include(x => x.Category)
             .Include(x => x.Periods)
             .AsSplitQuery()
-            .Where(x => x.UserId == userContext.UserId && x.Year == request.Year)
+            .Where(x => x.UserId == userContext.UserId && x.Year == query.Year)
             .AsNoTracking()
             .AsQueryable()
             .OrderBy(x => x.Category.Name)
             .ToListAsync(cancellationToken);
 
-        // Return budget models
-        return budgets.Select(x => x.ToModel()).ToList();
+        // Return budget models. Their transactions aren't loaded, so there are no descriptions to show
+        return budgets.Select(x => x.ToModel(ReadOnlyDictionary<Guid, string>.Empty)).ToList();
     }
 }
```

`src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryHandler.cs` (cambios):

```diff
@@ -36,7 +36,11 @@
             .Select(x => new WalletOperationResponse(
                 x.Id,
                 x.Type,
-                x.Description,
+                // A transaction can be renamed after it moved the money
+                dbContext.Transactions
+                    .Where(t => t.Id == x.TransactionId)
+                    .Select(t => t.Description)
+                    .FirstOrDefault() ?? x.Description,
                 x.Date,
                 x.Amount.Amount,
                 x.TransactionId,
```

`src/Aurora.Coinly.Domain/Budgets/BudgetTransaction.cs` (cambios):

```diff
@@ -7,7 +7,6 @@
     public Guid Id { get; private set; }
     public Guid BudgetPeriodId { get; private set; }
     public Guid TransactionId { get; private set; }
-    public string Description { get; private set; }
     public DateOnly TransactionDate { get; private set; }
     public Money Amount { get; private set; }
 
@@ -24,7 +23,6 @@
         {
             BudgetPeriodId = period.Id,
             TransactionId = transaction.Id,
-            Description = transaction.Description,
             TransactionDate = transaction.PaymentDate!.Value,
             // A new instance: EF Core doesn't let two entities share an owned value
             Amount = new Money(transaction.Amount.Amount, transaction.Amount.Currency)
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 223 tests, 0 fallos

- [x] Commit: `Show the current description of a transaction in the wallet history and the budget` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Budgets/BudgetModel.cs
git add src/Aurora.Coinly.Application/Budgets/BudgetPeriodModel.cs
git add src/Aurora.Coinly.Application/Budgets/BudgetTransactionModel.cs
git add src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdHandler.cs
git add src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs
git add src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryHandler.cs
git add src/Aurora.Coinly.Domain/Budgets/BudgetTransaction.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/GetHistory/GetWalletHistoryHandlerTests.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Show the current description of a transaction in the wallet history and the budget"
```

### Tarea 18: índices por usuario y fecha en EF Core

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/BudgetTransactionConfiguration.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs`

El índice por fecha de pago es el que usa el recálculo del resumen. No hay proyecto de tests de Infrastructure: se comprueba que compila, y la migración de la tarea 20 comprueba el mapeo.

- [x] Implementar

`src/Aurora.Coinly.Infrastructure/Configurations/BudgetTransactionConfiguration.cs` (cambios):

```diff
@@ -10,8 +10,6 @@
 
         builder.HasKey(x => x.Id);
 
-        builder.Property(x => x.Description).HasMaxLength(100);
-
         builder.OwnsOne(x => x.Amount, y =>
         {
             y.Property(x => x.Amount).HasMoneyColumnType();
@@ -20,6 +18,8 @@
                 .HasMaxLength(3);
         });
 
+        builder.HasIndex(x => x.TransactionId);
+
         builder
             .HasOne<BudgetPeriod>()
             .WithMany(x => x.Transactions)
```

`src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs` (cambios):

```diff
@@ -29,7 +29,11 @@
 
         builder.Ignore(x => x.Type);
         builder.Ignore(x => x.IsPaid);
-        builder.Ignore(x => x.IsRecurring);
+
+        builder.HasIndex(x => new { x.UserId, x.TransactionDate });
+
+        // The monthly summary adds up what a user paid in a month
+        builder.HasIndex(x => new { x.UserId, x.PaymentDate });
 
         builder
             .HasOne(x => x.Subcategory)
```

- [x] Verlo compilar: `dotnet build src/Aurora.Coinly.Infrastructure` → 0 errores y 0 warnings

- [x] Commit: `Index transactions by user and date` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Infrastructure/Configurations/BudgetTransactionConfiguration.cs
git add src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Index transactions by user and date"
```

### Tarea 19: endpoints de transacciones

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Transactions/ConfirmTransaction.cs`
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Transactions/CreateExpenseTransaction.cs`
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Transactions/CreateIncomeTransaction.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Transactions/CreateTransaction.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Transactions/DiscardTransaction.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/GetTransactionById.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/GetTransactions.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/PayTransaction.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Transactions/PlanTransaction.cs`
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Transactions/RemoveTransaction.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/UndoTransactionPayment.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Transactions/UpdateTransaction.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Transactions/VoidTransaction.cs`

La solución completa vuelve a compilar, y corren otra vez los tests de arquitectura. `Type` lleva `JsonStringEnumConverter` en los dos requests: sin él, `"Expense"` devuelve 400, y ningún test unitario lo detecta. `dt` pasa a ser opcional en la lista. Todavía no arranques la API: falta la migración.

> Desviación: después de la revisión final, `Aurora.Coinly.Api.http` separa editar una pendiente y una pagada, que necesita el `walletId` de su detalle.

> Desviación: después de la revisión final se eliminó el parámetro `dt` de `GET transactions` en vez de dejarlo opcional.

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Api/Endpoints/Transactions/CreateExpenseTransaction.cs
git rm src/Aurora.Coinly.Api/Endpoints/Transactions/CreateIncomeTransaction.cs
git rm src/Aurora.Coinly.Api/Endpoints/Transactions/RemoveTransaction.cs
```

`src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (cambios):

```diff
@@ -107,6 +107,14 @@
 GET {{host}}/transactions?from=2026-12-01&to=2026-12-31&sid={{subcategoryId}}
 Authorization: Bearer {{token}}
 
+### Expenses a wallet paid this month (add st=Voided to see the voided ones)
+GET {{host}}/transactions?from=2026-12-01&to=2026-12-31&wid={{walletId}}&type=Expense
+Authorization: Bearer {{token}}
+
+### A transaction, flagged as overdue on the person's own day
+GET {{host}}/transactions/{{transactionId}}?today=2026-12-20
+Authorization: Bearer {{token}}
+
 ### Create a daily wallet
 POST {{host}}/wallets
 Authorization: Bearer {{token}}
@@ -281,13 +289,15 @@
 }
 
 ### Record an expense (paid at once or left pending, depending on the method)
-POST {{host}}/transactions/expense
+POST {{host}}/transactions
 Authorization: Bearer {{token}}
 Content-Type: application/json
 
 {
+  "type": "Expense",
   "subcategoryId": "{{subcategoryId}}",
   "paymentMethodId": "{{methodId}}",
+  "walletId": null,
   "description": "Gasolina",
   "transactionDate": "2026-12-10",
   "currencyCode": "USD",
@@ -295,6 +305,81 @@
   "notes": null
 }
 
+### Record an income (a wallet instead of a payment method)
+POST {{host}}/transactions
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "type": "Income",
+  "subcategoryId": "{{subcategoryId}}",
+  "paymentMethodId": null,
+  "walletId": "{{walletId}}",
+  "description": "Sueldo",
+  "transactionDate": "2026-12-15",
+  "currencyCode": "USD",
+  "amount": 1200,
+  "notes": null
+}
+
+### Plan an expense (the method can wait until it is confirmed)
+POST {{host}}/transactions/planned
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "type": "Expense",
+  "subcategoryId": "{{subcategoryId}}",
+  "paymentMethodId": null,
+  "walletId": null,
+  "description": "Seguro del auto",
+  "transactionDate": "2027-01-15",
+  "currencyCode": "USD",
+  "amount": 180,
+  "notes": null
+}
+
+### Confirm a planned transaction (without a method or wallet, it uses the planned one)
+PUT {{host}}/transactions/{{transactionId}}/confirm
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "transactionDate": "2026-12-20",
+  "amount": 175.50,
+  "paymentMethodId": "{{methodId}}",
+  "walletId": null
+}
+
+### Discard a planned transaction
+DELETE {{host}}/transactions/{{transactionId}}
+Authorization: Bearer {{token}}
+
+### Edit a transaction (send all its data; a paid one only accepts another description, subcategory or notes)
+PUT {{host}}/transactions/{{transactionId}}
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "subcategoryId": "{{subcategoryId}}",
+  "paymentMethodId": "{{methodId}}",
+  "walletId": null,
+  "description": "Gasolina del viaje",
+  "transactionDate": "2026-12-10",
+  "currencyCode": "USD",
+  "amount": 30,
+  "notes": "Ida y vuelta"
+}
+
+### Void a transaction registered by mistake
+PUT {{host}}/transactions/{{transactionId}}/void
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "voidedOn": "2026-12-20"
+}
+
 ### Pay a credit expense
 PUT {{host}}/transactions/pay
 Authorization: Bearer {{token}}
@@ -306,9 +391,14 @@
   "paymentDate": "2026-12-20"
 }
 
-### Undo a payment (400 for an immediate expense)
+### Undo the payment of a credit expense (400 for an income or an immediate expense)
 PUT {{host}}/transactions/{{transactionId}}/undopayment
 Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "undoneOn": "2026-12-20"
+}
 
 ### Dashboard
 GET {{host}}/dashboard
```

`src/Aurora.Coinly.Api/Endpoints/Transactions/ConfirmTransaction.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Confirm;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class ConfirmTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "transactions/{id}/confirm",
            async (
                Guid id,
                [FromBody] ConfirmTransactionRequest request,
                ICommandHandler<ConfirmTransactionCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ConfirmTransactionCommand(
                    id,
                    request.TransactionDate,
                    request.Amount,
                    request.PaymentMethodId,
                    request.WalletId);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ConfirmTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record ConfirmTransactionRequest(
        DateOnly TransactionDate,
        decimal Amount,
        Guid? PaymentMethodId,
        Guid? WalletId);
}
```

`src/Aurora.Coinly.Api/Endpoints/Transactions/CreateTransaction.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Create;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class CreateTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "transactions",
            async (
                [FromBody] CreateTransactionRequest request,
                ICommandHandler<CreateTransactionCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateTransactionCommand(
                    request.Type,
                    request.SubcategoryId,
                    request.PaymentMethodId,
                    request.WalletId,
                    request.Description,
                    request.TransactionDate,
                    request.CurrencyCode,
                    request.Amount,
                    request.Notes);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateTransactionRequest(
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        TransactionType? Type,
        Guid SubcategoryId,
        Guid? PaymentMethodId,
        Guid? WalletId,
        string Description,
        DateOnly TransactionDate,
        string CurrencyCode,
        decimal Amount,
        string? Notes);
}
```

`src/Aurora.Coinly.Api/Endpoints/Transactions/DiscardTransaction.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Discard;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class DiscardTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "transactions/{id}",
            async (
                Guid id,
                ICommandHandler<DiscardTransactionCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new DiscardTransactionCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("DiscardTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/Transactions/GetTransactionById.cs` (cambios):

```diff
@@ -1,5 +1,4 @@
-using Aurora.Coinly.Application.Transactions;
-using Aurora.Coinly.Application.Transactions.GetById;
+using Aurora.Coinly.Application.Transactions.GetById;
 
 namespace Aurora.Coinly.Api.Endpoints.Transactions;
 
@@ -11,20 +10,22 @@
             "transactions/{id}",
             async (
                 Guid id,
-                IQueryHandler<GetTransactionByIdQuery, TransactionModel> handler,
+                [FromQuery(Name = "today")] DateOnly? today,
+                IQueryHandler<GetTransactionByIdQuery, TransactionResponse> handler,
                 CancellationToken cancellationToken) =>
             {
-                var query = new GetTransactionByIdQuery(id);
+                var query = new GetTransactionByIdQuery(id, today);
 
-                Result<TransactionModel> result = await handler.Handle(query, cancellationToken);
+                Result<TransactionResponse> result = await handler.Handle(query, cancellationToken);
 
                 return result.Match(Results.Ok, ApiResponses.Problem);
             })
             .RequireAuthorization()
             .WithName("GetTransactionById")
             .WithTags(EndpointTags.Transactions)
-            .Produces<TransactionModel>(StatusCodes.Status200OK)
-            .Produces<ProblemDetails>(StatusCodes.Status204NoContent)
+            .Produces<TransactionResponse>(StatusCodes.Status200OK)
+            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
+            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 }
```

`src/Aurora.Coinly.Api/Endpoints/Transactions/GetTransactions.cs` (cambios):

```diff
@@ -12,7 +12,7 @@
             "transactions",
             async (
                 [AsParameters] GetTransactionsQueryParameters queryParams,
-                IQueryHandler<GetTransactionListQuery, IReadOnlyCollection<TransactionModel>> handler,
+                IQueryHandler<GetTransactionListQuery, IReadOnlyCollection<TransactionSummaryResponse>> handler,
                 CancellationToken cancellationToken) =>
             {
                 var query = new GetTransactionListQuery(
@@ -22,18 +22,22 @@
                     queryParams.CategoryId,
                     queryParams.SubcategoryId,
                     queryParams.PaymentMethodId,
-                    queryParams.DateFilterType == TransactionDateFilterType.Transaction
-                        ? DisplayDateType.TransactionDate
-                        : DisplayDateType.PaymentDate);
+                    queryParams.WalletId,
+                    queryParams.Type,
+                    queryParams.DateFilterType == TransactionDateFilterType.Payment
+                        ? DisplayDateType.PaymentDate
+                        : DisplayDateType.TransactionDate,
+                    queryParams.Today);
 
-                Result<IReadOnlyCollection<TransactionModel>> result = await handler.Handle(query, cancellationToken);
+                Result<IReadOnlyCollection<TransactionSummaryResponse>> result = await handler.Handle(query, cancellationToken);
 
                 return result.Match(Results.Ok, ApiResponses.Problem);
             })
             .RequireAuthorization()
             .WithName("GetTransactions")
             .WithTags(EndpointTags.Transactions)
-            .Produces<IReadOnlyCollection<TransactionModel>>(StatusCodes.Status200OK)
+            .Produces<IReadOnlyCollection<TransactionSummaryResponse>>(StatusCodes.Status200OK)
+            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 
@@ -57,8 +61,18 @@
         [FromQuery(Name = "mid")]
         public Guid? PaymentMethodId { get; set; }
 
+        [FromQuery(Name = "wid")]
+        public Guid? WalletId { get; set; }
+
+        [FromQuery(Name = "type")]
+        public TransactionType? Type { get; set; }
+
+        // Nullable because [AsParameters] ignores a default value and would require it
         [FromQuery(Name = "dt")]
-        public TransactionDateFilterType DateFilterType { get; set; } = TransactionDateFilterType.Transaction;
+        public TransactionDateFilterType? DateFilterType { get; set; }
+
+        [FromQuery(Name = "today")]
+        public DateOnly? Today { get; set; }
     }
 
     internal enum TransactionDateFilterType
```

`src/Aurora.Coinly.Api/Endpoints/Transactions/PayTransaction.cs` (cambios):

```diff
@@ -29,6 +29,7 @@
             .WithTags(EndpointTags.Transactions)
             .Produces(StatusCodes.Status202Accepted)
             .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
+            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 
```

`src/Aurora.Coinly.Api/Endpoints/Transactions/PlanTransaction.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Plan;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class PlanTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "transactions/planned",
            async (
                [FromBody] PlanTransactionRequest request,
                ICommandHandler<PlanTransactionCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new PlanTransactionCommand(
                    request.Type,
                    request.SubcategoryId,
                    request.PaymentMethodId,
                    request.WalletId,
                    request.Description,
                    request.TransactionDate,
                    request.CurrencyCode,
                    request.Amount,
                    request.Notes);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("PlanTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record PlanTransactionRequest(
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        TransactionType? Type,
        Guid SubcategoryId,
        Guid? PaymentMethodId,
        Guid? WalletId,
        string Description,
        DateOnly TransactionDate,
        string CurrencyCode,
        decimal Amount,
        string? Notes);
}
```

`src/Aurora.Coinly.Api/Endpoints/Transactions/UndoTransactionPayment.cs` (cambios):

```diff
@@ -10,10 +10,13 @@
             "transactions/{id}/undopayment",
             async (
                 Guid id,
+                [FromBody] UndoTransactionPaymentRequest request,
                 ICommandHandler<UndoTransactionPaymentCommand> handler,
                 CancellationToken cancellationToken) =>
             {
-                var command = new UndoTransactionPaymentCommand(id);
+                var command = new UndoTransactionPaymentCommand(
+                    id,
+                    request.UndoneOn);
 
                 Result result = await handler.Handle(command, cancellationToken);
 
@@ -26,6 +29,9 @@
             .WithTags(EndpointTags.Transactions)
             .Produces(StatusCodes.Status202Accepted)
             .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
+            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
+
+    internal sealed record UndoTransactionPaymentRequest(DateOnly UndoneOn);
 }
```

`src/Aurora.Coinly.Api/Endpoints/Transactions/UpdateTransaction.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Update;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class UpdateTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "transactions/{id}",
            async (
                Guid id,
                [FromBody] UpdateTransactionRequest request,
                ICommandHandler<UpdateTransactionCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateTransactionCommand(
                    id,
                    request.SubcategoryId,
                    request.PaymentMethodId,
                    request.WalletId,
                    request.Description,
                    request.TransactionDate,
                    request.CurrencyCode,
                    request.Amount,
                    request.Notes);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("UpdateTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record UpdateTransactionRequest(
        Guid SubcategoryId,
        Guid? PaymentMethodId,
        Guid? WalletId,
        string Description,
        DateOnly TransactionDate,
        string CurrencyCode,
        decimal Amount,
        string? Notes);
}
```

`src/Aurora.Coinly.Api/Endpoints/Transactions/VoidTransaction.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions.Void;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class VoidTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "transactions/{id}/void",
            async (
                Guid id,
                [FromBody] VoidTransactionRequest request,
                ICommandHandler<VoidTransactionCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new VoidTransactionCommand(
                    id,
                    request.VoidedOn);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("VoidTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record VoidTransactionRequest(DateOnly VoidedOn);
}
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 618 tests, 0 fallos (43 son de arquitectura)

- [x] Commit: `Expose the endpoints to plan, confirm, edit, void and discard transactions` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Api/Aurora.Coinly.Api.http
git add src/Aurora.Coinly.Api/Endpoints/Transactions/ConfirmTransaction.cs
git add src/Aurora.Coinly.Api/Endpoints/Transactions/CreateTransaction.cs
git add src/Aurora.Coinly.Api/Endpoints/Transactions/DiscardTransaction.cs
git add src/Aurora.Coinly.Api/Endpoints/Transactions/GetTransactionById.cs
git add src/Aurora.Coinly.Api/Endpoints/Transactions/GetTransactions.cs
git add src/Aurora.Coinly.Api/Endpoints/Transactions/PayTransaction.cs
git add src/Aurora.Coinly.Api/Endpoints/Transactions/PlanTransaction.cs
git add src/Aurora.Coinly.Api/Endpoints/Transactions/UndoTransactionPayment.cs
git add src/Aurora.Coinly.Api/Endpoints/Transactions/UpdateTransaction.cs
git add src/Aurora.Coinly.Api/Endpoints/Transactions/VoidTransaction.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Expose the endpoints to plan, confirm, edit, void and discard transactions"
```

### Tarea 20: migración `RedesignTransactions`

**Skill:** —

**Ficheros:**
- Crear: `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignTransactions.Designer.cs`
- Crear: `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignTransactions.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs`

La genera EF y no se edita a mano: las tablas de transacciones empiezan vacías.

- [x] Generar la migración

```bash
dotnet ef migrations add RedesignTransactions --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --output-dir Database/Migrations
```

EF avisa de una posible pérdida de datos: es lo esperado, y no afecta porque las tablas están vacías.

- [x] Leer `Up` y comprobar que hace solo esto: borra `transactions.installment_number` y `budget_transactions.description`, renombra `transactions.removed_on_utc` a `voided_on_utc`, añade `transactions.updated_on_utc` y crea los índices `ix_transactions_user_id_payment_date`, `ix_transactions_user_id_transaction_date` e `ix_budget_transactions_transaction_id`. Si hace otra cosa, para

- [x] Comprobar que el modelo y la migración coinciden: `dotnet build "Aurora Coinly.slnx"` y después `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --no-build` → `No changes have been made to the model since the last migration.`

- [x] Probar `Up`, `Down` y otra vez `Up` sobre una base **desechable**, sin tocar la del usuario. Staging migra al arrancar, así que un fallo aquí lo tumbaría:

```bash
docker run -d --rm --name coinly-plan-check -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=coinlycheck -p 127.0.0.1:55432:5432 postgres:17
export ConnectionStrings__AuroraCoinlyConnection="Host=localhost;Port=55432;Database=coinlycheck;Username=postgres;Password=postgres"
EF="--project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --no-build"
dotnet ef database update RedesignTransactions $EF
dotnet ef database update RedesignWallets $EF
dotnet ef database update RedesignTransactions $EF
docker exec coinly-plan-check psql -U postgres -d coinlycheck -c "\d coinly.transactions" -c "\d coinly.budget_transactions"
```

  - Los tres comandos terminan en `Done.`. En el primero, un `Failed executing DbCommand` antes de aplicar nada es normal: EF busca su tabla de historial, que aún no existe.
  - `transactions` tiene `voided_on_utc` y `updated_on_utc`, no tiene `installment_number` ni `removed_on_utc`, y tiene los índices por usuario y fecha de la transacción y por usuario y fecha de pago.
  - `budget_transactions` no tiene `description` y tiene el índice por transacción.
  - Deja la base en marcha: la usa la verificación final.

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 618 tests, 0 fallos

- [x] Commit: `Add the RedesignTransactions migration` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add "$(ls src/Aurora.Coinly.Infrastructure/Database/Migrations/*_RedesignTransactions.Designer.cs)"
git add "$(ls src/Aurora.Coinly.Infrastructure/Database/Migrations/*_RedesignTransactions.cs)"
git add src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Add the RedesignTransactions migration"
```

### Tarea 21: documentar los estados y el recálculo

**Skill:** —

**Ficheros:**
- Modificar: `.claude/agents/code-reviewer.md`
- Modificar: `.claude/rules/concurrency.md`
- Modificar: `.claude/rules/domain-events-outbox.md`
- Modificar: `.claude/rules/domain-model.md`
- Modificar: `.claude/rules/ef-core-queries.md`
- Modificar: `.claude/rules/startup-and-migrations.md`
- Modificar: `.claude/skills/create-feature/references/command-slice.md`
- Modificar: `.claude/skills/create-feature/references/query-slice.md`
- Modificar: `.claude/skills/domain-entity/SKILL.md`
- Modificar: `.claude/skills/domain-entity/references/aggregate-root.md`
- Modificar: `.claude/skills/domain-entity/references/errors-and-events.md`
- Modificar: `CLAUDE.md`
- Modificar: `README.md`

README, `CLAUDE.md`, rules, skills y el agente `code-reviewer` dejan de citar lo eliminado y recogen los estados nuevos y los efectos por recálculo. La convención de `Events/` ya no tiene excepciones.

- [x] Actualizar los documentos

`.claude/agents/code-reviewer.md` (cambios):

````diff
@@ -35,7 +35,7 @@
 
 - **Result pattern**: business operations return `Result` / `Result<T>` and never throw for business errors. Use `Result.Ok()` / `Result.Fail()` with `BaseError` factory methods (`Failure`, `Validation`, `NotFound`, `Conflict`, plus `Unauthorized` for authentication failures; another user's row is `NotFound`, not `Forbidden`). Exception: a domain event handler throws `AuroraCoinlyException` when the command it delegates to fails, so the outbox records the error.
 - **Entities**: `sealed`, inherit `BaseEntity`, private parameterless constructor `private X() : base(Guid.NewGuid())`, created through `public static Create(...)`. Mutating methods return `Result` / `Result<T>`. No public setters. Collections exposed as `IReadOnlyCollection<T>` over a private backing field, never as a mutable `List<T>` or `ICollection<T>`.
-- **Domain events**: `sealed class` inheriting `DomainEvent`, suffix `Event` (`TransactionPaidEvent`), one file per event in `{Aggregate}/Events/` (`Transactions` and `Budgets` still keep a single `{Entity}DomainEvents.cs`), never `sealed record`. Raised by the aggregate (`AddDomainEvent`), never by a handler.
+- **Domain events**: `sealed class` inheriting `DomainEvent`, suffix `Event` (`TransactionPaidEvent`), one file per event in `{Aggregate}/Events/`, never `sealed record`. Raised by the aggregate (`AddDomainEvent`), never by a handler.
 - **Time**: handlers use `IDateTimeService` (`UtcNow`, `Today`), never `DateTime.UtcNow`. Entities receive timestamps as parameters (`DomainEvent.OccurredOnUtc` is the existing exception).
 - **Password hashing**: always through `IPasswordHasher`, never inline.
 - **Naming enforced by architecture tests**: `{X}Command` / `{X}Query`, handled by `{X}Handler` and validated by `{X}Validator` (`CreateWalletCommand` → `CreateWalletHandler`, `CreateWalletValidator`); handlers and validators `internal sealed`; endpoints `public sealed`.
````

`.claude/rules/concurrency.md` (cambios):

````diff
@@ -33,6 +33,6 @@
 
 ## Known gap: the rest of the aggregates
 
-`Wallet`, `Transaction`, `Budget`, `MonthlySummary`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. It matters most in `Wallet`, whose balance is read, changed in memory and written back. Two simultaneous operations on the same wallet (two transfers, two payments) can lose one update, leaving a balance its `WalletHistory` doesn't explain. Keep it in mind when adding an operation that moves money, and don't describe the balance as safe under concurrency.
+`Wallet`, `Transaction`, `Budget`, `MonthlySummary`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. It matters most in `Wallet`, whose balance is read, changed in memory and written back. Two simultaneous operations on the same wallet (two transfers, two payments) can lose one update, leaving a balance its `WalletHistory` doesn't explain. In `Transaction`, voiding or undoing the same payment twice at once can put the money back twice. Keep it in mind when adding an operation that moves money, and don't describe the balance as safe under concurrency.
 
 `ICoinlyDbContext` exposes no transactions: a handler's unit of work is its single `SaveChangesAsync`, which is atomic. Don't split one operation over two saves.
````

`.claude/rules/domain-events-outbox.md` (cambios):

````diff
@@ -6,8 +6,6 @@
   - "src/Aurora.Coinly.Infrastructure/DomainEvents/**/*.cs"
   - "src/Aurora.Coinly.Application/Abstractions/Messaging/IDomainEventHandler.cs"
   - "src/Aurora.Coinly.Application/**/*EventHandler.cs"
-  - "src/Aurora.Coinly.Domain/**/*DomainEvents.cs"
-  - "src/Aurora.Coinly.Domain/**/Events/*.cs"
   - "src/Aurora.Coinly.Domain/**/Events/*.cs"
 ---
 
@@ -19,7 +17,15 @@
 2. `InsertOutboxMessagesInterceptor` writes them to `coinly.outbox_messages` in the same `SaveChanges` as the change, so an event exists only if its change was committed. `Type` is the event's class name; `Content` is the Json.NET payload.
 3. `ProcessOutboxJob` (Quartz, `[DisallowConcurrentExecution]`, every `Outbox:IntervalInSeconds`) reads up to `Outbox:BatchSize` pending messages `FOR UPDATE`, ordered by `occurred_on_utc`, in one transaction. It dispatches each one to every `IDomainEventHandler<T>` (`DomainEventsDispatcher`, a new DI scope per event) and commits.
 
-Side effects on other aggregates are handled this way: `TransactionPaidEvent` → `UpdateSummaryOnTransactionPaidEventHandler` and `UpdateBudgetOnTransactionPaidEventHandler`. Wallet transfers and balance adjustments raise no event, so they never reach the summary or the budgets. These effects are **eventually consistent**: the monthly summary and the budget lag the transaction by up to one job interval (60 s in `appsettings.Development.json`).
+Side effects on other aggregates are handled this way:
+
+| Event | Raised when | Recalculates |
+|---|---|---|
+| `TransactionPaidEvent` | A transaction is registered as paid, confirmed or paid | The summary and the budget |
+| `TransactionUnpaidEvent` | A paid transaction is voided or its payment undone. Carries the payment date it had | The summary of that month and the budget |
+| `TransactionRecategorizedEvent` | A paid transaction moves to another category | The budget |
+
+Planning, discarding and voiding a pending transaction raise no event, because it counted nowhere. Neither do wallet transfers and balance adjustments, so they never reach the summary or the budgets. These effects are **eventually consistent**: the monthly summary and the budget lag the transaction by up to one job interval (60 s in `appsettings.Development.json`).
 
 The `Users` events (`UserCreatedDomainEvent`, `UserPasswordChangedDomainEvent`, `UserTokenIssuedDomainEvent`, `UserTokenRevokedDomainEvent`) have no handlers yet: every refresh and password change writes outbox rows that the job marks processed without dispatching anything. Login loads the user with `AsNoTracking()` and adds the token directly, so its `UserTokenIssuedDomainEvent` never reaches the outbox; track the user there before adding a handler for that event.
 
@@ -27,7 +33,8 @@
 
 - An event handler builds a command and calls that command's handler (`ICommandHandler<TCommand>` injected); it holds no logic of its own. If the result fails it throws `AuroraCoinlyException`, so the job records the error.
 - A handler writes through its own scope's `DbContext`, outside the job's transaction, and commits on its own. Its writes stay even if a later message in the batch fails.
-- There is no `IUserContext` in the job: everything the handler needs (the `UserId` above all) must be in the event.
+- There is no `IUserContext` in the job: the `UserId` comes from the event, or from the transaction it points to.
+- **Recalculate, don't add or subtract.** `RecalculateMonthlySummaryCommand` adds up the paid transactions of the month again, for every currency, and `ReassignTransactionBudgetCommand` takes the transaction out of wherever it was and puts it in the budget it belongs to now, or in none. Both read the current state, so running one twice, late or out of order (paid and voided within the same minute) gives the same result, and the next event of a month repairs it if one failed. A new effect follows the same shape.
 
 ## Delivery: one attempt, failures are recorded, not retried
 
@@ -40,7 +47,7 @@
 
 - Content is Json.NET with `TypeNameHandling.All` (`Infrastructure/Serialization/SerializerSettings.cs`), and the job deserializes with the same settings and **no serialization binder**: any `$type` in a row is instantiated. The table is only written by the interceptor, but restricting deserialization to the Domain assembly's `IDomainEvent` types (a `SerializationBinder`) is a pending hardening.
 - Domain has no Json.NET reference, so value objects carry no serializer attributes. `ValueObjectContractResolver` (`Infrastructure/Outbox/`, set in `SerializerSettings`) builds any Domain `IValueObject` without a public constructor through its private one (such as the `Currency` inside a `Money`), skipping the record's copy constructor. Without it, Json.NET fails to deserialize an event that carries one. No event raised today does. No test covers the round trip: it was checked by hand when the resolver was added, so re-check it (serialize and deserialize each event with `SerializerSettings.Instance`) when changing a value object's constructor or the settings.
-- Keep events flat: ids, dates, enums, numbers, and small value objects like `Money`. An entity in the payload (`BudgetUpdatedEvent(Budget budget)`) serializes its whole graph and is a stale snapshot when the handler reads it.
+- Keep events flat: ids, dates, enums, numbers, and small value objects like `Money`. An entity in the payload serializes its whole graph and is a stale snapshot when the handler reads it.
 - `Content` is `varchar(4000)`: a payload that grows past it fails the `SaveChanges` of the business change itself.
 - **Renaming or moving an event class breaks pending messages** of the old name (the `$type` no longer resolves and the attempt fails). Drain the outbox first, or keep the old type until it is empty.
 
````

`.claude/rules/domain-model.md` (cambios):

````diff
@@ -16,7 +16,7 @@
 
 - A value object is a `sealed record` that implements the marker `IValueObject`, with a private constructor (or a positional record, like `Money`) and a static factory. The architecture tests enforce all three, and fail for any public record in Domain (outside `Abstractions`, other than events) that lacks the marker.
 - A factory that validates returns `Result<T>` and never throws: `Color.Create`, `DateRange.Create`, `Email.Create` and `Password.Create` fail with errors from `ColorErrors`, `DateRangeErrors`, `EmailErrors` and `PasswordErrors`. Handlers check `IsSuccessful` and return the error, even when a validator already covers the input: the factory is the invariant, and not every command or query has a validator. Domain code that builds a value from input it controls (`BudgetPeriodService`, `MonthlySummary`) reads `.Value` directly. Validation lives in the factory, not the private constructor, because EF Core materializes owned types through that constructor. `Login` maps a malformed email, an unknown user, an inactive user and a wrong password all to `AuthenticationErrors.InvalidCredentials` (401), and runs `IPasswordHasher.VerifyDummy` when there's no hash to check, so neither the response nor its timing reveals which one failed.
-- `IValueObject` is an empty marker, read by the architecture tests and by the outbox's `ValueObjectContractResolver`. Domain references no NuGet package (no Json.NET), so value objects carry no serializer attributes: the resolver lets Json.NET rebuild a value object that travels inside an outbox event (such as `Money` and its `Currency`) through its private constructor. No event raised today carries one. Keep that constructor's parameter names matching the properties (`code` → `Code`), since Json.NET binds them by name. `Color` reaches the outbox only through `BudgetUpdatedEvent` (`Budget.Category.Color`), which nothing raises today. See `domain-events-outbox.md`.
+- `IValueObject` is an empty marker, read by the architecture tests and by the outbox's `ValueObjectContractResolver`. Domain references no NuGet package (no Json.NET), so value objects carry no serializer attributes: the resolver lets Json.NET rebuild a value object that travels inside an outbox event (such as `Money` and its `Currency`) through its private constructor. No event raised today carries one. Keep that constructor's parameter names matching the properties (`code` → `Code`), since Json.NET binds them by name. See `domain-events-outbox.md`.
 - `Color` is free text up to `Color.MaxLength` (20): no hex check, no case change. The frontend decides what it means. It converts implicitly to `string`, which the in-memory mappings (a handler building its response, the older `ToModel()` extensions) use; `IQueryable` projections keep `x.Color.Value`, because EF Core translates the property access but not a user-defined conversion operator: in a `Where` it throws "could not be translated", and in a tracked `Select` it fails for projecting the owned entity without its owner. The same applies to `Email`.
 - `Email` (`Domain/Users/`) is stored trimmed and lowercased, up to `Email.MaxLength` (255), so the unique index on `users.email` is case-insensitive in practice. Look a user up with the value `Email.Create` returns (`x.Email.Value == email.Value`), never with the raw request string. `Value` is get-only (no `init`), so a `with` expression can't produce an unnormalized copy; EF Core and Json.NET set it through the private constructor. Like `Color`, it converts implicitly to `string` for in-memory mappings and claims.
 - EF Core maps every persisted value object with `OwnsOne`, except `Currency`, which is stored as its 3-letter code with `HasConversion(c => c.Code, code => Currency.FromCode(code))` inside each `Money` owned type.
@@ -29,9 +29,9 @@
 
 ## Archiving
 
-Nothing is deleted. Categories, payment methods and wallets are archived (`IsArchived`, `ArchivedOnUtc`, `Archive`/`Reactivate`): `Archive` and every other mutator fail with `{Entity}Errors.IsArchived` on an archived entity, and `Reactivate` fails with `{Entity}Errors.IsNotArchived` on an active one. Lists hide archived rows unless the query asks for them (`ShowArchived`). Transactions move to `TransactionStatus.Removed`.
+Nothing is deleted, except a planned transaction, which is discarded because it never happened (`DiscardTransactionHandler`). Categories, payment methods and wallets are archived (`IsArchived`, `ArchivedOnUtc`, `Archive`/`Reactivate`): `Archive` and every other mutator fail with `{Entity}Errors.IsArchived` on an archived entity, and `Reactivate` fails with `{Entity}Errors.IsNotArchived` on an active one. Lists hide archived rows unless the query asks for them (`ShowArchived`). A transaction registered by mistake is voided (`TransactionStatus.Voided`), and that can't be undone.
 
-Subcategories are archived too (`ArchiveSubcategory`/`ReactivateSubcategory`). A subcategory is unavailable when it or its category is archived (`Subcategory.IsAvailable`): archiving a category writes nothing to its subcategories, so reactivating it brings back exactly the ones not archived on their own. Transactions keep pointing to archived subcategories; only new transactions are refused.
+Subcategories are archived too (`ArchiveSubcategory`/`ReactivateSubcategory`). A subcategory is unavailable when it or its category is archived (`Subcategory.IsAvailable`): archiving a category writes nothing to its subcategories, so reactivating it brings back exactly the ones not archived on their own. Transactions keep pointing to archived subcategories, and editing one can keep the subcategory it had; choosing an archived one is refused.
 
 Archiving a payment method removes the default mark, and reactivating doesn't restore it. An archived method can't be edited, set as default or used in a new expense, but the pending expenses that point to it can still be paid.
 
@@ -40,9 +40,26 @@
 ## Payment method types
 
 - `PaymentMethodType` says when the money leaves, and it can't change after creation. An `Immediate` method requires a `Daily`, non-archived wallet and has no billing cycle; a `Credit` one requires a `BillingCycle` and has no wallet. `PaymentMethod` checks these combinations; the validators only check formats and ranges.
-- `CreateExpenseTransactionHandler` pays an `Immediate` expense from the method's wallet in the same save, and leaves a `Credit` one pending. The client doesn't say whether an expense is paid. Undoing the payment of an `Immediate` expense is refused (`TransactionErrors.ImmediatePaymentNotReversible`).
+- `Transaction.Create` pays an `Immediate` expense from the method's wallet at once, and leaves a `Credit` one pending. The client doesn't say whether an expense is paid.
 - `BillingCycle.GetMaxPaymentDate` calculates the max payment date of a credit expense: both days move to the last day of a shorter month, and a purchase on the cutoff day belongs to the next period.
 
+## Transactions
+
+- An expense takes a payment method and never a wallet; an income takes a wallet and never a method. The client sends the type, and it must match the subcategory's.
+- The status decides what is possible. `Create` registers what already happened, `Plan` what is expected, and `Confirm` applies to a planned one the same rules as `Create`:
+
+| Status | Moved money | Possible |
+|---|---|---|
+| `Planned` | No | `Update` (everything), `Confirm`, `Discard` |
+| `Pending` (only credit expenses) | No | `Update` (everything, but only credit methods), `Pay`, `Void` |
+| `Paid` | Yes | `Update` (description, notes and subcategory), `Void`, and `UndoPayment` if it is a credit expense |
+| `Voided` | It went back | Nothing |
+
+- Every method checks everything before it changes anything, so a refused operation leaves the transaction and the wallet as they were.
+- A method, wallet or subcategory archived later doesn't block `Update`: only choosing another archived one does.
+- `Void` and `UndoPayment` put the money back with `Wallet.Revert`, which adds an operation instead of deleting the original. It fails if the wallet is archived, or if taking back an income leaves it below zero when it doesn't allow it.
+- `MaxPaymentDate` of a planned transaction is its expected date; the real one is calculated when it is confirmed.
+
 ## Wallets
 
 - `WalletType` says what the money is for, and it can't change after creation. A `Daily` wallet pays expenses and may allow a negative balance; it has no purpose. A `Savings` one requires a `SavingsPurpose`, never goes below zero and can't pay (`WalletErrors.SavingsCannotPay`), but it receives income and transfers.
@@ -61,4 +78,4 @@
 
 ## Domain events
 
-`sealed class` inheriting `DomainEvent`, suffix `Event`, one file per event in `{Aggregate}/Events/` (namespace `Aurora.Coinly.Domain.{Aggregate}.Events`), as `Users` does. `Transactions` and `Budgets` still keep theirs in a single `{Entity}DomainEvents.cs`: move them when you change the aggregate, knowing that a new namespace breaks the pending outbox messages of that event. Carry ids and simple values (`Guid`, `DateOnly`, `bool`, `Money`), never entities: `BudgetUpdatedEvent(Budget budget)` is the existing exception and shouldn't be copied. See `domain-events-outbox.md`.
+`sealed class` inheriting `DomainEvent`, suffix `Event`, one file per event in `{Aggregate}/Events/` (namespace `Aurora.Coinly.Domain.{Aggregate}.Events`), as `Transactions` and `Users` do. Carry ids and simple values (`Guid`, `DateOnly`, `bool`, `Money`), never entities. Moving or renaming one breaks its pending outbox messages. See `domain-events-outbox.md`.
````

`.claude/rules/ef-core-queries.md` (cambios):

````diff
@@ -37,7 +37,7 @@
 
 - **Command handlers load the aggregate they mutate without `AsNoTracking()`**, mutate it through its domain methods and call `SaveChangesAsync`.
 - **Don't call `dbContext.X.Update(entity)` on an entity loaded from the context.** It is already tracked, so `Update()` is redundant, and it marks every entity in the graph whose key is set as `Modified`. No handler calls it.
-- **Guid keys are assigned by the domain, never by EF.** `ApplicationDbContext.OnModelCreating` sets every Guid primary key to `ValueGenerated.Never`, so a new child appended to a tracked aggregate (`user.IssueToken`, `wallet` history entries, budget periods and transactions) is tracked as `Added` and inserted on save, with no explicit `Add`. The flip side: every entity must assign its own key (`Guid.NewGuid()` in the constructor or factory, as `BaseEntity` subclasses, `WalletHistory`, `BudgetPeriod`, `BudgetTransaction` and `UserToken` do). A new entity that leaves its key unset is inserted with `Guid.Empty`, and the second one fails with a primary key violation. Existing explicit adds (`dbContext.BudgetTransactions.Add(result.Value)` in `AddTransactionToBudgetHandler`) are now redundant but harmless.
+- **Guid keys are assigned by the domain, never by EF.** `ApplicationDbContext.OnModelCreating` sets every Guid primary key to `ValueGenerated.Never`, so a new child appended to a tracked aggregate (`user.IssueToken`, `wallet` history entries, budget periods and transactions) is tracked as `Added` and inserted on save, with no explicit `Add`. The flip side: every entity must assign its own key (`Guid.NewGuid()` in the constructor or factory, as `BaseEntity` subclasses, `WalletHistory`, `BudgetPeriod`, `BudgetTransaction` and `UserToken` do). A new entity that leaves its key unset is inserted with `Guid.Empty`, and the second one fails with a primary key violation.
 - **Optimistic concurrency uses PostgreSQL's `xmin`**, and a handler that saves an entity with that token catches `DbUpdateConcurrencyException`. See `concurrency.md`.
 - **Any entity assigned to a navigation property on a tracked aggregate must itself be tracked.** Loading it with `AsNoTracking()` makes EF treat it as `Added` and try to insert it again (duplicate key). Entities read only for their `Id` can stay `AsNoTracking()`.
 
````

`.claude/rules/startup-and-migrations.md` (cambios):

````diff
@@ -16,7 +16,7 @@
 - `Program.cs` calls `ApplyMigrationsAsync` (`Api/Extensions/MigrationServiceExtensions.cs`) only when the environment is Development or Staging. **Production does not migrate on startup**: a release with a migration needs it applied by hand (`dotnet ef database update`, or a generated script) before or with the deploy.
 - Because Staging migrates on startup, a broken migration takes the staging deploy down on its first request. Review migrations with the `code-reviewer` agent before merging into `staging`.
 - Migrations live in `Infrastructure/Database/Migrations/` (pass `--output-dir Database/Migrations`). The history table is `coinly.__EFMigrationsHistory`.
-- Migrations so far: `InitialMigration`, `IncreaseColorMaxLength`, `IncreaseEmailMaxLength`, `ReworkUsersAggregate`, `RedesignCategories`, `RedesignPaymentMethods` and `RedesignWallets`. `ReworkUsersAggregate` deletes every row of `user_tokens` (their raw tokens can't become hashes), so everyone logs in again after it runs. `RedesignCategories` is hand-edited with SQL: it creates a "General" subcategory per existing category and points every transaction to it, so staging keeps its data. `RedesignPaymentMethods` only changes the schema: existing payment methods become `Immediate`, through a hand-set default value, and its `Down` fails if there is any credit method, because `wallet_id` becomes required again. `RedesignWallets` is hand-edited with SQL: it adds savings to the balance, makes every wallet `Daily`, archives the deleted ones, turns the history into signed amounts and deletes the pending outbox messages of the wallet events that no longer exist; its `Down` doesn't bring back the split between available and savings. Don't edit an applied migration; add a new one.
+- Migrations so far: `InitialMigration`, `IncreaseColorMaxLength`, `IncreaseEmailMaxLength`, `ReworkUsersAggregate`, `RedesignCategories`, `RedesignPaymentMethods`, `RedesignWallets` and `RedesignTransactions`. `ReworkUsersAggregate` deletes every row of `user_tokens` (their raw tokens can't become hashes), so everyone logs in again after it runs. `RedesignCategories` is hand-edited with SQL: it creates a "General" subcategory per existing category and points every transaction to it, so staging keeps its data. `RedesignPaymentMethods` only changes the schema: existing payment methods become `Immediate`, through a hand-set default value, and its `Down` fails if there is any credit method, because `wallet_id` becomes required again. `RedesignWallets` is hand-edited with SQL: it adds savings to the balance, makes every wallet `Daily`, archives the deleted ones, turns the history into signed amounts and deletes the pending outbox messages of the wallet events that no longer exist; its `Down` doesn't bring back the split between available and savings. `RedesignTransactions` only changes the schema and expects no transactions, budget transactions, summaries or pending outbox messages: a `Removed` transaction can't be read anymore, and the events moved to another namespace. Don't edit an applied migration; add a new one.
 - Generated migrations are committed as scaffolded. The `[**/Migrations/*.cs]` section at the end of `.editorconfig` turns off IDE0161 (block-scoped namespace) and CA1861 (constant arrays in `InsertData` and composite indexes) for them, so don't hand-edit a new migration to satisfy the analyzers.
 
 ## Configuration
````

`.claude/skills/create-feature/references/command-slice.md` (cambios):

````diff
@@ -213,9 +213,9 @@
     .EmailAddress();
 
 // Conditional
-RuleFor(x => x.MaxPaymentDate)
-    .NotEmpty()
-    .When(x => x.IsRecurring);
+RuleFor(x => x.StatementCutoffDay)
+    .NotNull()
+    .When(x => x.Type is PaymentMethodType.Credit);
 
 // Custom
 RuleFor(x => x.EndDate)
````

`.claude/skills/create-feature/references/query-slice.md` (cambios):

````diff
@@ -14,7 +14,7 @@
     └── {Entity}SummaryResponse.cs       ← one item of the list, with its nested records
 ```
 
-`Users/GetUserById` (`UserProfileResponse`), and `GetById` and `GetList` of Categories, Methods and Wallets (`CategoryResponse`, `CategorySummaryResponse`) follow this shape. Transactions, Budgets, Summary and Dashboard still return a `{Entity}Model` shared one level up, with a `ToModel()` extension: move a feature to per-use-case responses when you change its queries, not in an unrelated change. A record nested in an older model keeps the `Model` suffix of its folder (`BudgetCategoryModel`, `TransactionCategoryModel`).
+`Users/GetUserById` (`UserProfileResponse`), and `GetById` and `GetList` of Categories, Methods, Wallets and Transactions (`CategoryResponse`, `CategorySummaryResponse`) follow this shape. Budgets, Summary and Dashboard still return a `{Entity}Model` shared one level up, with a `ToModel()` extension: move a feature to per-use-case responses when you change its queries, not in an unrelated change. A record nested in an older model keeps the `Model` suffix of its folder (`BudgetCategoryModel`).
 
 **Queries are validated like commands.** `ValidationBehavior.QueryHandler<,>` decorates `IQueryHandler<,>` (`Application/DependencyInjection.cs`), so a `{UseCase}Validator` runs before the handler and a failure returns a `ValidationError` (400). Write one only when the query has input rules beyond route constraints and model binding (`GetWalletHistoryValidator`: `DateTo >= DateFrom`). A handler that builds a value object still checks the factory's `Result` (`DateRange.Create`).
 
@@ -155,7 +155,7 @@
 
 ## Another feature's entity inside a response
 
-When a response includes an entity of another feature (the category of a budget or a transaction), it declares its own nested record with only the fields it shows (`BudgetCategoryModel`, `TransactionCategoryModel`), never the other feature's response. Each query then loads only what its record needs: `GetBudgetByIdHandler` includes the category, not its subcategories.
+When a response includes an entity of another feature (the category of a budget or a transaction), it declares its own nested record with only the fields it shows (`BudgetCategoryModel`, `TransactionCategoryResponse`), never the other feature's response. Each query then loads only what its record needs: `GetBudgetByIdHandler` includes the category, not its subcategories.
 
 ## Materialize-then-map vs. projection
 
````

`.claude/skills/domain-entity/SKILL.md` (cambios):

````diff
@@ -63,7 +63,7 @@
 ## Conventions
 
 - **`sealed`, private setters always.** `Id` is inherited from `BaseEntity` — never redeclare it.
-- **Two private constructors.** `private {Entity}() : base(Guid.Empty) { } // EF Core` is only for EF Core and assigns nothing (CS8618 is off in `.editorconfig`). A second private constructor takes `Guid id` and the initial state, passes `id` to `base(id)` and assigns every property. `User` and `Category` are the references; older entities still use an object initializer (see [aggregate-root.md](references/aggregate-root.md#existing-entities)).
+- **Two private constructors.** `private {Entity}() : base(Guid.Empty) { } // EF Core` is only for EF Core and assigns nothing (CS8618 is off in `.editorconfig`). A second private constructor takes `Guid id` and the initial state, passes `id` to `base(id)` and assigns every property. `User`, `Category` and `Transaction` are the references; older entities still use an object initializer (see [aggregate-root.md](references/aggregate-root.md#existing-entities)).
 - **`public static Create(...)`** is the only way in. It validates what the entity owns (required text, maximum lengths), trims text, calls the parameterized constructor with `Guid.NewGuid()` and raises the creation event if there is one. It returns `Result<{Entity}>` when it can fail, and the entity only when it can't. See [aggregate-root.md](references/aggregate-root.md#what-the-entity-validates).
 - **Mutating methods return `Result` or `Result<{Entity}>`** (`return this;` on success) — never throw for an expected failure.
 - **The aggregate root owns its children.** Children are added and changed through methods on the root; invariants that need the root's state are enforced in the root.
````

`.claude/skills/domain-entity/references/aggregate-root.md` (cambios):

````diff
@@ -194,7 +194,7 @@
 
 ### Existing entities
 
-`User`, `UserToken`, `Category`, `Subcategory`, `PaymentMethod`, `Wallet` and `WalletHistory` follow this shape. `Budget`, `Transaction`, `MonthlySummary` and their children still build through the parameterless constructor with an object initializer. Move one to this shape when you change its factory, not in an unrelated change.
+`User`, `UserToken`, `Category`, `Subcategory`, `PaymentMethod`, `Wallet`, `WalletHistory` and `Transaction` follow this shape. `Budget`, `MonthlySummary` and their children still build through the parameterless constructor with an object initializer. Move one to this shape when you change its factory, not in an unrelated change.
 
 ## Child entity
 
````

`.claude/skills/domain-entity/references/errors-and-events.md` (cambios):

````diff
@@ -49,9 +49,9 @@
 
 ## Domain events
 
-Each event has **its own file** in the `Events/` folder of its aggregate, with the matching namespace (`Users/Events/UserCreatedDomainEvent.cs`). `Transactions` and `Budgets` still keep theirs in a single `{Entity}DomainEvents.cs`; move them when you change the aggregate, because a new namespace breaks the pending outbox messages of that event. Each is a `sealed class` inheriting `DomainEvent`, which supplies `Id` and `OccurredOnUtc`. The name ends with `Event` — the architecture tests check both.
+Each event has **its own file** in the `Events/` folder of its aggregate, with the matching namespace (`Transactions/Events/TransactionPaidEvent.cs`). Moving or renaming one breaks its pending outbox messages. Each is a `sealed class` inheriting `DomainEvent`, which supplies `Id` and `OccurredOnUtc`. The name ends with `Event` — the architecture tests check both.
 
-Events carry **ids and simple values, never entity instances**. The event is serialized into the outbox and read back later, possibly after the entity changed; an entity in the payload is a stale snapshot and drags its whole graph into the JSON. (`BudgetUpdatedEvent(Budget budget)` predates this rule; don't copy it.)
+Events carry **ids and simple values, never entity instances**. The event is serialized into the outbox and read back later, possibly after the entity changed; an entity in the payload is a stale snapshot and drags its whole graph into the JSON.
 
 ```csharp
 // src/Aurora.Coinly.Domain/{Aggregate}/Events/{Entity}CreatedEvent.cs
````

`CLAUDE.md` (cambios):

````diff
@@ -59,7 +59,7 @@
 
 - Entities inherit `BaseEntity` (Guid `Id`, domain event list), are `sealed`, have a private parameterless ctor (for EF), and are constructed only through a `public static Create(...)` factory. Behavior lives on the entity and returns `Result`.
 - Value objects are `sealed record`s that implement the marker `IValueObject`: `Money`, `Currency`, `Color`, `Icon`, `DateRange` in `Domain/Shared`, `BillingCycle` in `Domain/Methods`, and `Email` and `Password` in `Domain/Users`.
-- Domain events derive from `DomainEvent`, are `sealed`, and end with `Event` (e.g. `TransactionPaidEvent`). They go in the `Events/` folder of their aggregate, one file per event, as in `Users/Events/`. `Transactions` and `Budgets` still use a single `XxxDomainEvents.cs`; move them when you change the aggregate.
+- Domain events derive from `DomainEvent`, are `sealed`, and end with `Event` (e.g. `TransactionPaidEvent`). They go in the `Events/` folder of their aggregate, one file per event, as in `Transactions/Events/`.
 - `BudgetPeriodService` is a domain service registered in Application DI.
 
 ### Domain events via Outbox
@@ -69,7 +69,7 @@
 2. `InsertOutboxMessagesInterceptor` (EF `SaveChangesInterceptor`) serializes events (Newtonsoft + `SerializerSettings.Instance`, type-name handling) into the `outbox_messages` table in the same transaction.
 3. Quartz `ProcessOutboxJob` polls (`Outbox:IntervalInSeconds`, `Outbox:BatchSize`), deserializes, and dispatches through `DomainEventsDispatcher` to all `IDomainEventHandler<T>` implementations, each in its own scope.
 
-Event handlers typically delegate to another command handler (e.g. `UpdateSummaryOnTransactionPaidEventHandler` → `AddSummaryTransactionCommand`), which is how side effects like `MonthlySummary` and budget updates happen. Changing an event's shape affects already-persisted outbox rows.
+Event handlers typically delegate to another command handler (e.g. `UpdateSummaryOnTransactionPaidEventHandler` → `RecalculateMonthlySummaryCommand`), which is how side effects like `MonthlySummary` and budget updates happen. They recalculate from the transactions instead of adding and subtracting, so they can run twice or out of order. Changing an event's shape affects already-persisted outbox rows.
 
 ### Persistence
 
````

`README.md` (cambios):

````diff
@@ -68,20 +68,23 @@
 
 ### Transactions
 
-- **Income** (`POST /aurora/coinly/transactions/income`): Record income with a category and a wallet. It is paid into the wallet when created.
-- **Expense** (`POST /aurora/coinly/transactions/expense`): Record expenses with a category and a payment method, whose type decides the rest: an immediate method pays it at once from its wallet, and a credit method leaves it pending with its max payment date.
-- **Statuses**: Pending, Paid, Removed.
+- **Record** (`POST /aurora/coinly/transactions`): Record an income or an expense that already happened. An income goes into a wallet at once. An expense takes a payment method, whose type decides the rest: an immediate method pays it at once from its wallet, and a credit method leaves it pending with its max payment date.
+- **Plan** (`POST /aurora/coinly/transactions/planned`): Write down an income or an expense that is expected to happen. It doesn't change any balance, summary, or budget.
+- **Confirm** (`PUT /aurora/coinly/transactions/{id}/confirm`): Turn a planned transaction into a real one, with its actual date and amount.
+- **Discard** (`DELETE /aurora/coinly/transactions/{id}`): Delete a planned transaction that won't happen.
+- **Statuses**: Planned, Pending, Paid, Voided.
+- **Edit** (`PUT /aurora/coinly/transactions/{id}`): Everything in a planned or pending transaction; only the description, subcategory, and notes in a paid one.
 - **Pay transactions** (`PUT /aurora/coinly/transactions/pay`): Pay one or more transactions from a wallet.
-- **Undo payment** (`PUT /aurora/coinly/transactions/{id}/undopayment`): Return a paid transaction to Pending. Not available for expenses paid with an immediate method.
-- **Remove** (`DELETE /aurora/coinly/transactions/{id}`): Mark a pending transaction as Removed.
-- **Filtered listing**: By date range, status, category, payment method, and date type (transaction or payment).
-- **Automatic monthly summary**: Paid income and expenses automatically update monthly totals (MonthlySummary).
+- **Undo payment** (`PUT /aurora/coinly/transactions/{id}/undopayment`): Return a paid credit expense to Pending. The money goes back to its wallet.
+- **Void** (`PUT /aurora/coinly/transactions/{id}/void`): Cancel a pending or paid transaction registered by mistake. The money goes back, and both operations stay in the wallet history.
+- **Filtered listing**: By date range, status, type, category, subcategory, payment method, wallet, and date type (transaction or payment). Voided transactions are hidden unless they are asked for, and overdue ones are flagged.
+- **Automatic monthly summary**: Paid income and expenses automatically update monthly totals (MonthlySummary), one per currency. Voiding or undoing a payment corrects them.
 
 ### Budgets
 
 - **Budget CRUD**: Create, list by year, get by ID, and update.
 - **Frequencies**: Weekly, Biweekly, Monthly, Quarterly, SemiAnnual, Annual.
-- **Budget periods**: Period management and association with transactions.
+- **Budget periods**: Period management and association with transactions. A paid expense counts in the budget of its category, in its currency and payment date, and moves when its category changes.
 - Query budgets by year: `GET /aurora/coinly/budgets/year/{year}`.
 
 ### Categories
@@ -106,7 +109,7 @@
   - Monthly trends: last 12 months (income, expenses).
   - Expenses by category (top categories for the month).
   - Expenses by category group (top groups for the month).
-  - Recent transactions.
+  - Recent transactions (pending and paid).
   - Upcoming pending payments.
   - List of active wallets with their balance and type.
 
````

- [x] Buscar menciones que falten → sin resultados:

```bash
grep -rnE "CreateExpense|CreateIncome|RemoveTransaction|AddTransactionToBudget|AddSummaryTransaction|IsRecurring|InstallmentNumber|DomainEvents\.cs|BudgetUpdatedEvent|TransactionStatus\.Removed|TransactionCategoryModel|ImmediatePaymentNotReversible|transactions/(income|expense)" .claude README.md CLAUDE.md
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 618 tests, 0 fallos

- [x] Commit: `Document the new transaction states and recalculated effects` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add .claude/agents/code-reviewer.md
git add .claude/rules/concurrency.md
git add .claude/rules/domain-events-outbox.md
git add .claude/rules/domain-model.md
git add .claude/rules/ef-core-queries.md
git add .claude/rules/startup-and-migrations.md
git add .claude/skills/create-feature/references/command-slice.md
git add .claude/skills/create-feature/references/query-slice.md
git add .claude/skills/domain-entity/SKILL.md
git add .claude/skills/domain-entity/references/aggregate-root.md
git add .claude/skills/domain-entity/references/errors-and-events.md
git add CLAUDE.md
git add README.md
git add docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md
git commit -m "Document the new transaction states and recalculated effects"
```

## Verificación final

- [x] `dotnet test "Aurora Coinly.slnx"` sale con 0.
- [x] `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` no informa cambios.
- [x] Agente `code-reviewer` con la lista de ficheros de este plan, el spec y lo que queda fuera de alcance (operaciones simultáneas, recurrentes y cuotas, la lista de presupuestos que siempre muestra cero gastado, presupuestos creados después de los gastos, balance total que suma USD y EUR, paginación).
- [x] Arrancar la API contra la base desechable de la tarea 20, en un puerto propio. En una terminal de Git Bash, desde la raíz del repo, después de `dotnet build "Aurora Coinly.slnx"`:

```bash
export ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5099 OTEL_SDK_DISABLED=true
export ConnectionStrings__AuroraCoinlyConnection="Host=localhost;Port=55432;Database=coinlycheck;Username=postgres;Password=postgres"
export Jwt__Issuer=check Jwt__Audience=check Jwt__Key=disposable-key-for-local-check-only-0123456789
export Jwt__LifeTimeInMinutes=60 Jwt__RefreshTokenExpirationDays=1
export Encryption__MasterKey=$(node -e 'console.log(Buffer.alloc(32,1).toString("base64"))')
export Outbox__IntervalInSeconds=5 Outbox__BatchSize=100
cd src/Aurora.Coinly.Api && dotnet bin/Debug/net10.0/Aurora.Coinly.Api.dll
```

No se pueden crear usuarios por la API, así que el token se firma con esa clave desechable. Para probar con "otra persona", cambia `id`:

```bash
TOKEN=$(node -e '
const c=require("crypto"),b=o=>Buffer.from(JSON.stringify(o)).toString("base64url");
const id="11111111-1111-1111-1111-111111111111",n=Math.floor(Date.now()/1000);
const h=b({alg:"HS256",typ:"JWT"})+"."+b({sub:id,sid:id,iss:"check",aud:"check",nbf:n-5,iat:n,exp:n+3600});
console.log(h+"."+c.createHmac("sha256","disposable-key-for-local-check-only-0123456789").update(h).digest("base64url"))')
```

- [x] Recorrer los criterios con las peticiones de `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (con `@host = http://localhost:5099/aurora/coinly` y ese token; no commitees ese cambio). Hacen falta los wallets "Banco" (100 USD) y "Otro" (500 USD), uno en EUR, un método `Immediate` por wallet, dos de crédito, las categorías "Transporte", "Vehículo" y "Salario", y un presupuesto mensual de 2026 para las dos primeras. Los efectos en el resumen y los presupuestos tardan hasta 10 s:
  - **COI-13.1:** registrar un gasto de contado de 30 y anularlo → 202, `Voided`, "Banco" vuelve a 100 y su historial muestra `Expense` -30 y `Voided` 30. Igual con uno a crédito ya pagado.
  - **COI-13.2:** con gastos pagados en marzo y mayo, uno en EUR y uno cuya subcategoría se movió después, anular los de marzo → marzo queda en cero en las dos monedas y en los presupuestos, y mayo no cambia.
  - **COI-13.3:** anular un ingreso → el saldo baja. Sin saldo suficiente → 400 `Wallet.InsufficientFunds`; con el wallet archivado → 400 `Wallet.IsArchived`; nada cambia.
  - **COI-13.4:** anular uno pendiente → 202 y ningún saldo cambia. Pagarlo → 400 `Transaction.NotPending`; anularlo otra vez → 400 `Transaction.IsVoided`.
  - **COI-14.1 a COI-14.3:** pagar uno a crédito, deshacer el pago y pagarlo desde otro wallet en otro mes → vuelve a `Pending` sin wallet ni fecha de pago y con la misma fecha máxima, el historial muestra `PaymentUndone`, y al final cuenta una sola vez, en el mes nuevo.
  - **COI-14.4:** deshacer un ingreso o un gasto de contado → 400 `Transaction.PaymentNotReversible`; uno pendiente o anulado → 400 `Transaction.NotPaid`; con el wallet archivado → 400 `Wallet.IsArchived`; con el método archivado → 202.
  - **Mismo minuto:** pagar y anular sin esperar entre ambas → el resumen y el presupuesto quedan como antes.
  - **COI-15.1:** editar todos los datos de uno pendiente → 202 y la fecha máxima se recalcula.
  - **COI-15.2 y COI-15.3:** en uno pagado, cambiar la descripción y la subcategoría a "Vehículo" → 202; el historial y el presupuesto muestran la descripción nueva, el gasto pasa al presupuesto de "Vehículo" y el resumen no cambia. Cambiar monto, moneda, fecha, método o wallet → 400 `Transaction.PaidDataNotEditable`.
  - **COI-15.4:** subcategoría archivada, de otro tipo, método archivado o de contado, fecha futura o transacción anulada → 400.
  - **COI-16.1 y COI-16.2:** planificar un gasto sin método y un ingreso con wallet → 201, aparecen con `st=Planned`, y los saldos, el historial, el resumen, los presupuestos y el dashboard no cambian.
  - **COI-16.3:** editar una planificada quitándole el método → 202. Descartarla → 202 y `GET` devuelve 404.
  - **COI-16.4:** fecha pasada, monto 0, subcategoría de otro tipo o algo archivado → 400. Pagarla, anularla o deshacer su pago → 400; descartar una pendiente → 400 `Transaction.NotPlanned`.
  - **COI-17.1 y COI-17.2:** confirmar con otra fecha y otro monto → 202, y cuenta en el mes real. Con un método de crédito → `Pending`, con la fecha máxima calculada desde la fecha real.
  - **COI-17.3 y COI-17.4:** sin método o sin wallet → 400 `Transaction.PaymentMethodRequired` o `Transaction.WalletRequired`. Sin saldo, otra moneda, algo archivado, fecha futura o monto 0 → 400 y sigue `Planned`.
  - **COI-18.1 y COI-18.2:** combinar `wid`, `type`, `st`, `cid`, `sid` y `mid` → solo lo que cumple todo. Las anuladas solo salen con `st=Voided`, y nunca en las recientes del dashboard.
  - **COI-18.3 y COI-18.4:** un gasto con la fecha máxima pasada y una planificada para ayer → `isOverdue: true` en la lista y en el detalle; con `?today=` igual a esa fecha → `false`. `today` a más de un día de hoy (UTC) → 400.
  - **COI-13.5, 14.5, 15.5, 16.5, 17.5 y 18.5:** con el token de otra persona, cada operación → 404 `Transaction.NotFound`. Usar en la propia una subcategoría, un método o un wallet ajenos → 404. Filtrar por un wallet ajeno → lista vacía.
  - **Contrato:** `type` como texto (`"Expense"`) → 201; sin `type` o con uno que no existe → 400. Un gasto con wallet o un ingreso con método → 400. `transactions/income` y `transactions/expense` → 405.
- [x] Comprobar los datos → las tres primeras consultas devuelven 0, y la última no tiene filas:

  ```sql
  -- The history adds up to the balance
  SELECT count(*) FROM coinly.wallets w
  WHERE w.balance <> (SELECT sum(h.amount) FROM coinly.wallet_history h WHERE h.wallet_id = w.id);

  -- Every month of the summary is the sum of what was paid
  WITH paid AS (
    SELECT t.user_id, extract(year FROM t.payment_date)::int AS y, extract(month FROM t.payment_date)::int AS m, t.amount_currency AS c,
           coalesce(sum(t.amount) FILTER (WHERE c.type = 'Income'), 0) AS i, coalesce(sum(t.amount) FILTER (WHERE c.type = 'Expense'), 0) AS e
    FROM coinly.transactions t JOIN coinly.subcategories s ON s.id = t.subcategory_id JOIN coinly.categories c ON c.id = s.category_id
    WHERE t.status = 'Paid' GROUP BY 1, 2, 3, 4)
  SELECT count(*) FROM coinly.monthly_summaries s
  FULL JOIN paid p ON p.user_id = s.user_id AND p.y = s.year AND p.m = s.month AND p.c = s.currency_code
  WHERE coalesce(s.total_income, 0) <> coalesce(p.i, 0) OR coalesce(s.total_expense, 0) <> coalesce(p.e, 0);

  -- Budgets only hold paid transactions
  SELECT count(*) FROM coinly.budget_transactions b LEFT JOIN coinly.transactions t ON t.id = b.transaction_id
  WHERE t.id IS NULL OR t.status <> 'Paid';

  SELECT type, error FROM coinly.outbox_messages WHERE NOT is_processed OR error <> '';
  ```

- [x] Detener la API que arrancaste y borrar la base desechable: `docker stop coinly-plan-check`.
- [x] Avisar al usuario, antes de fusionar, de dos cosas:
  - el front tiene que adaptarse a la vez: cambian rutas y campos de transacciones, sin versionado;
  - la migración espera vacías `transactions`, `budget_transactions`, `monthly_summaries`, los mensajes pendientes de `outbox_messages` y las operaciones de transacciones de `wallet_history`. No las vacía ni lo comprueba.
