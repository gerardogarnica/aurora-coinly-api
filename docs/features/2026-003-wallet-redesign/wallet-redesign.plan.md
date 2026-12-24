# Wallets de uso diario y de ahorro — Plan de implementación

**Fecha:** 2026-12-24
**Estado:** Implementado
**Tickets:** COI-9, COI-10, COI-11, COI-12
**Rama:** `feature/wallet-redesign` · **PR:** #15
**Spec:** `docs/features/2026-003-wallet-redesign/wallet-redesign.design.md`

**Objetivo:** que cada wallet tenga un único saldo, un tipo con reglas propias y un historial cuyos montos sumen siempre ese saldo.

**Arquitectura:** `Wallet` gana un tipo (`Daily`, `Savings` con propósito), se archiva en lugar de eliminarse, y concentra las reglas de pagar, transferir y ajustar. Una transferencia son dos operaciones de historial, una por wallet, con monto con signo y referencia al otro. No hay tablas ni eventos nuevos. Una migración ajustada a mano convierte los datos actuales.

## Restricciones globales

- Reglas de `CLAUDE.md` y de `.claude/rules/` (en especial `domain-model.md`, `ef-core-queries.md`, `unit-tests.md` y `startup-and-migrations.md`): warnings como errores, handlers y validators `internal sealed`, filtro por `UserId`, `IDateTimeService` en lugar de `DateTime.UtcNow`, `Result` en lugar de excepciones.
- Cada tarea se implementa siguiendo la skill indicada en su línea **Skill:**. Invócala (Skill tool) antes de escribir el código de la tarea, aunque empieces sin contexto. Los tests de Application siguen `.claude/rules/unit-tests.md`, porque la skill `unit-testing` solo cubre Domain.
- Las skills y las rules aún describen los wallets antiguos (`AvailableAmount`, `IsDeleted`, un solo `{Entity}DomainEvents.cs`) hasta la tarea 16. Si contradicen este plan, manda el plan.
- Se ejecuta con la skill `execute-plan`. Aprobar el plan (`**Estado:** Aprobado`) autoriza un commit por tarea; nunca push ni PR sin que el usuario lo pida.
- Los commits añaden los ficheros uno por uno (`git add <fichero>`, `git rm <fichero>` para los borrados), nunca `git add -A` ni `git add .`. Los mensajes terminan con las líneas de atribución que indique la sesión.
- **No entran en ningún commit** `docs/reviews/short-term-remediation.md`, `docs/Egresos_clasificados.xlsx` (nunca se versiona), el borrado de `docs/features/.gitkeep`, `src/Aurora.Coinly.Api/appsettings.Development.json` ni `.claude/settings.local.json`.
- **Cómo leer el código:** los ficheros nuevos o muy cambiados están completos. Los demás van en bloques `diff` con su contexto: se quitan las líneas con `-` y se añaden las líneas con `+`. Cada `diff` parte del fichero tal como lo dejó la tarea anterior.
- **El código ya se probó** el 2026-12-24 en una copia del repo, desde `staging` en `4b73e4b`: tests, migración sobre una base desechable y peticiones HTTP. Los números de tests son los de esa copia: si `staging` ha avanzado, pueden ser mayores.
- **La solución completa no compila entre la tarea 4 y la tarea 12**, porque el cambio de modelo cruza todas las capas. Mientras tanto, cada tarea verifica con el proyecto de su capa: `test/Aurora.Coinly.Domain.UnitTests` (tareas 4 a 7), `test/Aurora.Coinly.Application.UnitTests` (tareas 8 a 11) y `src/Aurora.Coinly.Infrastructure` (tarea 12). Vuelve a compilar en la tarea 13. No hagas push de la rama antes.
- **No arranques la API entre la tarea 3 y la 14:** el modelo no coincide con la última migración, y `MigrateAsync` falla.
- Cada tarea dice cómo fallan sus tests antes de implementar. Si el fallo es otro, para.
- Si `dotnet build` falla con `MSB3021`/`MSB3027`, la API está corriendo: pide que la detengan. No pares los contenedores `Aurora.Coinly.*` del usuario; las pruebas de este plan usan una base y un puerto propios.

## Mapa de ficheros

| Fichero | Acción | Responsabilidad | Tareas |
|---|---|---|---|
| `src/Aurora.Coinly.Domain/Categories/Icon.cs` | Borrar | Value object `Icon`, ahora compartido | 1 |
| `src/Aurora.Coinly.Domain/Categories/IconErrors.cs` | Borrar | Errores `Icon.*`, ahora compartidos | 1 |
| `src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs` | Modificar | Rechaza wallets de ahorro y archivados | 4, 5 |
| `src/Aurora.Coinly.Domain/Shared/Icon.cs` | Crear | Value object `Icon`, ahora compartido | 1 |
| `src/Aurora.Coinly.Domain/Shared/IconErrors.cs` | Crear | Errores `Icon.*`, ahora compartidos | 1 |
| `src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs` | Modificar | Resumen mensual sin ahorro | 3 |
| `src/Aurora.Coinly.Domain/Transactions/Transaction.cs` | Modificar | `Pay` consulta las reglas del wallet | 4, 5 |
| `src/Aurora.Coinly.Domain/Wallets/SavingsPurpose.cs` | Crear | Propósitos de ahorro | 4 |
| `src/Aurora.Coinly.Domain/Wallets/Wallet.cs` | Modificar | Agregado: saldo único, reglas por tipo, transferir, ajustar, archivar | 3, 4, 6, 7 |
| `src/Aurora.Coinly.Domain/Wallets/WalletDomainEvents.cs` | Borrar | `Wallets` se queda sin eventos | 3, 4 |
| `src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs` | Modificar | Catálogo de errores nuevo | 3, 4, 6, 7 |
| `src/Aurora.Coinly.Domain/Wallets/WalletHistory.cs` | Modificar | Operación con monto con signo y el otro wallet | 3, 4 |
| `src/Aurora.Coinly.Domain/Wallets/WalletHistoryType.cs` | Modificar | Tipos de operación | 3, 4 |
| `src/Aurora.Coinly.Domain/Wallets/WalletType.cs` | Modificar | `Daily` y `Savings` | 4 |
| `src/Aurora.Coinly.Application/Abstractions/Validations/MoneyRuleExtensions.cs` | Modificar | Regla para un monto con signo | 9 |
| `src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs` | Modificar | Catálogo inicial sin ahorro | 2 |
| `src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs` | Modificar | Un saldo por wallet, con tipo e icono, y sin cifras de ahorro | 3, 8, 11 |
| `src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs` | Modificar | Un saldo por wallet, con tipo e icono, y sin cifras de ahorro | 3, 8, 11 |
| `src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdHandler.cs` | Modificar | Wallet con icono y saldo único | 8, 11 |
| `src/Aurora.Coinly.Application/Methods/GetById/PaymentMethodResponse.cs` | Modificar | Wallet con icono y saldo único | 11 |
| `src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs` | Modificar | Wallet con icono y saldo único | 8, 11 |
| `src/Aurora.Coinly.Application/Methods/GetList/PaymentMethodSummaryResponse.cs` | Modificar | Wallet con icono y saldo único | 11 |
| `src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionHandler.cs` | Modificar | Resumen mensual sin ahorro | 3 |
| `src/Aurora.Coinly.Application/Summary/MonthlySummaryModel.cs` | Modificar | Resumen mensual sin ahorro | 3 |
| `src/Aurora.Coinly.Application/Summary/UpdateSavings/UpdateSummarySavingsCommand.cs` | Borrar | El ahorro mensual desaparece | 3 |
| `src/Aurora.Coinly.Application/Summary/UpdateSavings/UpdateSummarySavingsHandler.cs` | Borrar | El ahorro mensual desaparece | 3 |
| `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs` | Modificar | Wallet con icono | 11 |
| `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs` | Modificar | Wallet con icono | 11 |
| `src/Aurora.Coinly.Application/Transactions/TransactionModel.cs` | Modificar | Wallet con icono | 11 |
| `src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceCommand.cs` | Crear | Ajustar el saldo | 9 |
| `src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceHandler.cs` | Crear | Ajustar el saldo | 9 |
| `src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceValidator.cs` | Crear | Ajustar el saldo | 9 |
| `src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletCommand.cs` | Crear | Archivar | 8 |
| `src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletHandler.cs` | Crear | Archivar | 8 |
| `src/Aurora.Coinly.Application/Wallets/AssignToAvailable/AssignToAvailableCommand.cs` | Borrar | Asignar a ahorro o a disponible desaparece | 3 |
| `src/Aurora.Coinly.Application/Wallets/AssignToAvailable/AssignToAvailableHandler.cs` | Borrar | Asignar a ahorro o a disponible desaparece | 3 |
| `src/Aurora.Coinly.Application/Wallets/AssignToAvailable/AssignToAvailableValidator.cs` | Borrar | Asignar a ahorro o a disponible desaparece | 3 |
| `src/Aurora.Coinly.Application/Wallets/AssignToSavings/AssignToSavingsCommand.cs` | Borrar | Asignar a ahorro o a disponible desaparece | 3 |
| `src/Aurora.Coinly.Application/Wallets/AssignToSavings/AssignToSavingsHandler.cs` | Borrar | Asignar a ahorro o a disponible desaparece | 3 |
| `src/Aurora.Coinly.Application/Wallets/AssignToSavings/AssignToSavingsValidator.cs` | Borrar | Asignar a ahorro o a disponible desaparece | 3 |
| `src/Aurora.Coinly.Application/Wallets/AssignToSavings/UpdateSummaryOnSavingsAssignedEventHandler.cs` | Borrar | Asignar a ahorro o a disponible desaparece | 3 |
| `src/Aurora.Coinly.Application/Wallets/Create/CreateWalletCommand.cs` | Modificar | Crear por tipo | 8 |
| `src/Aurora.Coinly.Application/Wallets/Create/CreateWalletHandler.cs` | Modificar | Crear por tipo | 8 |
| `src/Aurora.Coinly.Application/Wallets/Create/CreateWalletValidator.cs` | Modificar | Crear por tipo | 8 |
| `src/Aurora.Coinly.Application/Wallets/Delete/DeleteWalletCommand.cs` | Borrar | Eliminar se reemplaza por archivar | 8 |
| `src/Aurora.Coinly.Application/Wallets/Delete/DeleteWalletHandler.cs` | Borrar | Eliminar se reemplaza por archivar | 8 |
| `src/Aurora.Coinly.Application/Wallets/GetById/GetWalletByIdHandler.cs` | Modificar | Detalle con su respuesta | 8, 10 |
| `src/Aurora.Coinly.Application/Wallets/GetById/GetWalletByIdQuery.cs` | Modificar | Detalle con su respuesta | 10 |
| `src/Aurora.Coinly.Application/Wallets/GetById/WalletResponse.cs` | Crear | Detalle con su respuesta | 10 |
| `src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryHandler.cs` | Modificar | Historial proyectado en SQL | 8, 10 |
| `src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryQuery.cs` | Modificar | Historial proyectado en SQL | 10 |
| `src/Aurora.Coinly.Application/Wallets/GetHistory/WalletOperationResponse.cs` | Crear | Historial proyectado en SQL | 10 |
| `src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListHandler.cs` | Modificar | Lista con su respuesta y el filtro de archivados | 8, 10 |
| `src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListQuery.cs` | Modificar | Lista con su respuesta y el filtro de archivados | 8, 10 |
| `src/Aurora.Coinly.Application/Wallets/GetList/WalletSummaryResponse.cs` | Crear | Lista con su respuesta y el filtro de archivados | 10 |
| `src/Aurora.Coinly.Application/Wallets/Reactivate/ReactivateWalletCommand.cs` | Crear | Reactivar | 8 |
| `src/Aurora.Coinly.Application/Wallets/Reactivate/ReactivateWalletHandler.cs` | Crear | Reactivar | 8 |
| `src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsCommand.cs` | Modificar | Transferir con las reglas del dominio | 8 |
| `src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsHandler.cs` | Modificar | Transferir con las reglas del dominio | 8 |
| `src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsValidator.cs` | Modificar | Transferir con las reglas del dominio | 9 |
| `src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletCommand.cs` | Modificar | Editar sin tipo, moneda ni saldo | 8 |
| `src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletHandler.cs` | Modificar | Editar sin tipo, moneda ni saldo | 8 |
| `src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletValidator.cs` | Modificar | Editar sin tipo, moneda ni saldo | 8 |
| `src/Aurora.Coinly.Application/Wallets/WalletModel.cs` | Borrar | Se divide en una respuesta por consulta | 8, 10 |
| `src/Aurora.Coinly.Application/Wallets/WalletTransactionModel.cs` | Borrar | Se divide en una respuesta por consulta | 8, 10 |
| `src/Aurora.Coinly.Infrastructure/Configurations/MonthlySummaryConfiguration.cs` | Modificar | Resumen mensual sin ahorro | 3 |
| `src/Aurora.Coinly.Infrastructure/Configurations/WalletConfiguration.cs` | Modificar | Mapeo de EF Core | 12 |
| `src/Aurora.Coinly.Infrastructure/Configurations/WalletHistoryConfiguration.cs` | Modificar | Mapeo de EF Core | 12 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignWallets.cs` | Crear | Migración con conversión de datos | 14 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignWallets.Designer.cs` | Crear | Migración con conversión de datos | 14 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs` | Modificar | Migración con conversión de datos | 14 |
| `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` | Modificar | Peticiones de ejemplo | 13 |
| `src/Aurora.Coinly.Api/DependencyInjection.cs` | Modificar | 400 para un cuerpo ilegible | 15 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/AdjustWalletBalance.cs` | Crear | `PUT wallets/{id}/balance` | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/ArchiveWallet.cs` | Crear | `PUT wallets/{id}/archive` | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/AssignToAvailableWallet.cs` | Borrar | La ruta desaparece | 3 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/AssignToSavingsWallet.cs` | Borrar | La ruta desaparece | 3 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/CreateWallet.cs` | Modificar | `POST wallets` | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/DeleteWallet.cs` | Borrar | La ruta desaparece | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/GetWalletById.cs` | Modificar | `GET wallets/{id}` | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/GetWalletHistory.cs` | Modificar | `GET wallets/{id}/history` | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/GetWallets.cs` | Modificar | `GET wallets?archived=` | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/ReactivateWallet.cs` | Crear | `PUT wallets/{id}/reactivate` | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/TransferBetweenWallets.cs` | Modificar | `POST wallets/transfer` | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Wallets/UpdateWallet.cs` | Modificar | `PUT wallets/{id}` | 13 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs` | Modificar | Tests | 2 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs` | Modificar | Tests | 2 |
| `test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs` | Modificar | Tests | 11 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/GetById/GetPaymentMethodByIdHandlerTests.cs` | Modificar | Tests | 11 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/GetList/GetPaymentMethodListHandlerTests.cs` | Modificar | Tests | 11 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/PaymentMethodCommandData.cs` | Modificar | Datos para los tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Methods/Reactivate/ReactivatePaymentMethodHandlerTests.cs` | Modificar | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs` | Modificar | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/Process/ProcessTransactionPaymentHandlerTests.cs` | Modificar | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/AdjustBalance/AdjustWalletBalanceHandlerTests.cs` | Crear | Tests | 9 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/AdjustBalance/AdjustWalletBalanceValidatorTests.cs` | Crear | Tests | 9 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/Archive/ArchiveWalletHandlerTests.cs` | Crear | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/Create/CreateWalletHandlerTests.cs` | Crear | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/Create/CreateWalletValidatorTests.cs` | Crear | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/GetById/GetWalletByIdHandlerTests.cs` | Crear | Tests | 10 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/GetHistory/GetWalletHistoryHandlerTests.cs` | Crear | Tests | 10 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/GetList/GetWalletListHandlerTests.cs` | Crear | Tests | 10 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/Reactivate/ReactivateWalletHandlerTests.cs` | Crear | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/Transfer/TransferBetweenWalletsHandlerTests.cs` | Crear | Tests | 9 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/Transfer/TransferBetweenWalletsValidatorTests.cs` | Crear | Tests | 9 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/Update/UpdateWalletHandlerTests.cs` | Crear | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/WalletCommandData.cs` | Crear | Datos para los tests | 8 |
| `test/Aurora.Coinly.Domain.UnitTests/Categories/IconTests.cs` | Borrar | Tests | 1 |
| `test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodTests.cs` | Modificar | Tests | 4, 5 |
| `test/Aurora.Coinly.Domain.UnitTests/Shared/IconTests.cs` | Crear | Tests | 1 |
| `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` | Modificar | Tests | 4, 5 |
| `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletData.cs` | Modificar | Datos para los tests | 4 |
| `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs` | Modificar | Tests | 3, 4, 6, 7 |
| `.claude/agents/code-reviewer.md` | Modificar | Documentación | 16 |
| `.claude/rules/architecture-tests.md` | Modificar | Documentación | 16 |
| `.claude/rules/concurrency.md` | Modificar | Documentación | 16 |
| `.claude/rules/documentation.md` | Modificar | Documentación | 16 |
| `.claude/rules/domain-events-outbox.md` | Modificar | Documentación | 16 |
| `.claude/rules/domain-model.md` | Modificar | Documentación | 16 |
| `.claude/rules/ef-core-queries.md` | Modificar | Documentación | 16 |
| `.claude/rules/health-and-observability.md` | Modificar | Documentación | 16 |
| `.claude/rules/startup-and-migrations.md` | Modificar | Documentación | 16 |
| `.claude/rules/unit-tests.md` | Modificar | Documentación | 16 |
| `.claude/skills/create-feature/references/command-slice.md` | Modificar | Documentación | 16 |
| `.claude/skills/create-feature/references/endpoint.md` | Modificar | Documentación | 16 |
| `.claude/skills/create-feature/references/query-slice.md` | Modificar | Documentación | 16 |
| `.claude/skills/create-feature/SKILL.md` | Modificar | Documentación | 16 |
| `.claude/skills/domain-entity/references/aggregate-root.md` | Modificar | Documentación | 16 |
| `.claude/skills/domain-entity/references/ef-configuration.md` | Modificar | Documentación | 16 |
| `.claude/skills/domain-entity/references/errors-and-events.md` | Modificar | Documentación | 16 |
| `.claude/skills/domain-entity/references/value-objects.md` | Modificar | Documentación | 16 |
| `.claude/skills/domain-entity/SKILL.md` | Modificar | Documentación | 16 |
| `.claude/skills/unit-testing/SKILL.md` | Modificar | Documentación | 16 |
| `CLAUDE.md` | Modificar | Documentación | 16 |
| `README.md` | Modificar | Documentación | 16 |

## Tareas

### Tarea 1: mover `Icon` a `Shared`

**Skill:** `domain-entity`

**Ficheros:**
- Mover: `src/Aurora.Coinly.Domain/Categories/Icon.cs` → `src/Aurora.Coinly.Domain/Shared/Icon.cs`
- Mover: `src/Aurora.Coinly.Domain/Categories/IconErrors.cs` → `src/Aurora.Coinly.Domain/Shared/IconErrors.cs`
- Test (mover): `test/Aurora.Coinly.Domain.UnitTests/Categories/IconTests.cs` → `test/Aurora.Coinly.Domain.UnitTests/Shared/IconTests.cs`

`Icon` lo van a usar dos agregados: categorías y wallets. Es un movimiento sin cambio de comportamiento, así que no hay test que falle antes: los que existen tienen que seguir pasando. `Aurora.Coinly.Domain.Shared` ya está en los `GlobalUsings.cs` de cada proyecto.

- [x] Mover los tres ficheros

```bash
mkdir -p test/Aurora.Coinly.Domain.UnitTests/Shared
git mv src/Aurora.Coinly.Domain/Categories/Icon.cs src/Aurora.Coinly.Domain/Shared/Icon.cs
git mv src/Aurora.Coinly.Domain/Categories/IconErrors.cs src/Aurora.Coinly.Domain/Shared/IconErrors.cs
git mv test/Aurora.Coinly.Domain.UnitTests/Categories/IconTests.cs test/Aurora.Coinly.Domain.UnitTests/Shared/IconTests.cs
```

- [x] Cambiar solo el namespace de cada uno

`Icon.cs` e `IconErrors.cs`:

```diff
-namespace Aurora.Coinly.Domain.Categories;
+namespace Aurora.Coinly.Domain.Shared;
```

`IconTests.cs`:

```diff
-namespace Aurora.Coinly.Domain.UnitTests.Categories;
+namespace Aurora.Coinly.Domain.UnitTests.Shared;
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 397 tests, 0 fallos

- [x] Commit: `Move Icon to the shared domain folder` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Shared/Icon.cs
git add src/Aurora.Coinly.Domain/Shared/IconErrors.cs
git add test/Aurora.Coinly.Domain.UnitTests/Shared/IconTests.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Move Icon to the shared domain folder"
```

### Tarea 2: quitar el ahorro del catálogo inicial

**Skill:** `unit-testing`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs`

Ahorrar deja de ser un gasto: es una transferencia a un wallet de ahorro. "Bienes raíces" pasa a "Finanzas e impuestos" (COI-9.5).

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs` (cambios):

```diff
@@ -27,7 +27,7 @@
 
         // Assert
         result.IsSuccessful.Should().BeTrue();
-        added.Should().HaveCount(17);
+        added.Should().HaveCount(16);
         added.Should().OnlyContain(x =>
             x.UserId == CategoryCommandData.UserId &&
             !x.IsArchived &&
@@ -93,7 +93,7 @@
 
         // Assert
         result.IsSuccessful.Should().BeTrue();
-        added.Should().HaveCount(17);
+        added.Should().HaveCount(16);
         added.Should().OnlyContain(x => x.UserId == CategoryCommandData.UserId);
     }
 
```

`test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs` (cambios):

```diff
@@ -33,7 +33,7 @@
     }
 
     [Theory]
-    [InlineData(TransactionType.Expense, 14, 72)]
+    [InlineData(TransactionType.Expense, 13, 69)]
     [InlineData(TransactionType.Income, 3, 10)]
     public void Should_HaveExpectedCounts_When_GroupedByType(
         TransactionType type,
@@ -60,6 +60,18 @@
         groups.Should().OnlyContain(x => x.Count() == 1);
     }
 
+    [Fact]
+    public void Should_NotOfferSavingAsExpense_When_ListingExpenses()
+    {
+        // Act
+        var expenses = StarterCategoryCatalog.Categories.Where(x => x.Type is TransactionType.Expense).ToList();
+
+        // Assert
+        expenses.Should().NotContain(x => x.Name == "Ahorro e inversión");
+        expenses.SelectMany(x => x.Subcategories).Should().NotContain(["Ahorro", "Fondo de emergencia", "Inversiones"]);
+        expenses.Single(x => x.Subcategories.Contains("Bienes raíces")).Name.Should().Be("Finanzas e impuestos");
+    }
+
     [Fact]
     public void Should_GiveEachCategoryADistinctColor_When_ComparingAllEntries()
     {
@@ -67,7 +79,7 @@
         var colors = StarterCategoryCatalog.Categories.Select(x => x.Color.ToUpperInvariant()).ToList();
 
         // Assert
-        colors.Should().HaveCount(17);
+        colors.Should().HaveCount(16);
         colors.Should().OnlyHaveUniqueItems();
     }
 }
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 5 fallos de 86: `Should_NotOfferSavingAsExpense_When_ListingExpenses`, `Should_HaveExpectedCounts_When_GroupedByType` (gasto, 13 y 69), `Should_GiveEachCategoryADistinctColor_When_ComparingAllEntries`, `Should_LoadCatalog_When_OnlyOtherUsersHaveCategories` y `Should_AddEveryCatalogCategory_When_UserHasNoCategories`

- [x] Implementar

`src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs` (cambios):

```diff
@@ -71,19 +71,13 @@
             TransactionType.Expense,
             "landmark",
             "#64748B",
-            ["Comisiones bancarias", "Intereses", "Préstamos", "Impuestos", "Seguridad social", "Seguro de vida", "Seguros de tarjetas", "Trámites"]),
+            ["Comisiones bancarias", "Intereses", "Préstamos", "Impuestos", "Seguridad social", "Seguro de vida", "Seguros de tarjetas", "Bienes raíces", "Trámites"]),
         new(
             "Trabajo y negocio",
             TransactionType.Expense,
             "briefcase",
             "#A16207",
             ["Herramientas y software", "Equipos de trabajo", "Servicios profesionales", "Comisiones"]),
-        new(
-            "Ahorro e inversión",
-            TransactionType.Expense,
-            "piggy-bank",
-            "#10B981",
-            ["Ahorro", "Fondo de emergencia", "Inversiones", "Bienes raíces"]),
         new(
             "Otros",
             TransactionType.Expense,
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 398 tests, 0 fallos

- [x] Commit: `Drop savings from the starter category catalog` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Drop savings from the starter category catalog"
```

### Tarea 3: quitar la asignación a ahorro y sus cifras

**Skill:** `domain-entity`

**Ficheros:**
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Wallets/AssignToAvailableWallet.cs`
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Wallets/AssignToSavingsWallet.cs`
- Modificar: `src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs`
- Modificar: `src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Summary/MonthlySummaryModel.cs`
- Borrar: `src/Aurora.Coinly.Application/Summary/UpdateSavings/UpdateSummarySavingsCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Summary/UpdateSavings/UpdateSummarySavingsHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Wallets/AssignToAvailable/AssignToAvailableCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Wallets/AssignToAvailable/AssignToAvailableHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Wallets/AssignToAvailable/AssignToAvailableValidator.cs`
- Borrar: `src/Aurora.Coinly.Application/Wallets/AssignToSavings/AssignToSavingsCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Wallets/AssignToSavings/AssignToSavingsHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Wallets/AssignToSavings/AssignToSavingsValidator.cs`
- Borrar: `src/Aurora.Coinly.Application/Wallets/AssignToSavings/UpdateSummaryOnSavingsAssignedEventHandler.cs`
- Modificar: `src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/Wallet.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletDomainEvents.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletHistory.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletHistoryType.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/MonthlySummaryConfiguration.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs`

Solo se quita código: las dos asignaciones, su evento, el ahorro del resumen mensual y el del dashboard. No hay test que falle antes: se borran los que cubrían lo eliminado y el resto tiene que seguir pasando. Desde aquí **no arranques la API** hasta la tarea 14: el modelo ya no coincide con la última migración y `MigrateAsync` lanzaría una excepción.

- [x] Quitar los tests de lo que desaparece

`test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs` (cambios):

```diff
@@ -106,147 +106,6 @@
         result.Error.Should().Be(WalletErrors.IsDeleted);
     }
 
-    [Fact]
-    public void AssignToSavings_Should_SetProperties()
-    {
-        // Arrange
-        var wallet = WalletData.GetWallet();
-        var amount = new Money(5.0m, Currency.Usd);
-        var availableAmount = wallet.AvailableAmount - amount;
-        var savingAmount = wallet.SavingsAmount + amount;
-
-        // Act
-        var result = wallet.AssignToSavings(amount, DateOnly.FromDateTime(DateTime.Now), DateTime.UtcNow);
-
-        // Assert
-        result.IsSuccessful.Should().BeTrue();
-        wallet.AvailableAmount.Should().Be(availableAmount);
-        wallet.SavingsAmount.Should().Be(savingAmount);
-        wallet.UpdatedOnUtc.Should().NotBeNull();
-    }
-
-    [Fact]
-    public void AssignToSavings_Should_Fail_WhenIsNotAvailableForWithdrawal()
-    {
-        // Arrange
-        var wallet = WalletData.GetWallet();
-        var amount = new Money(500.0m, Currency.Usd);
-
-        // Act
-        var result = wallet.AssignToSavings(amount, DateOnly.FromDateTime(DateTime.Now), DateTime.UtcNow);
-
-        // Assert
-        result.IsSuccessful.Should().BeFalse();
-        result.Error.Should().Be(WalletErrors.UnableToAssignToSavings);
-    }
-
-    [Fact]
-    public void AssignToSavings_Should_RaiseWalletSavingsUpdatedEvent()
-    {
-        // Arrange
-        var wallet = WalletData.GetWallet();
-        var amount = new Money(5.0m, Currency.Usd);
-
-        // Act
-        var result = wallet.AssignToSavings(amount, DateOnly.FromDateTime(DateTime.Now), DateTime.UtcNow);
-
-        // Assert
-        result.IsSuccessful.Should().BeTrue();
-        var domainEvent = AssertDomainEventWasPublished<WalletSavingsUpdatedEvent>(wallet);
-        domainEvent.Should().NotBeNull();
-        domainEvent.WalletId.Should().Be(wallet.Id);
-    }
-
-    [Fact]
-    public void AssignToSavings_Should_SetAssignedToSavingsOperation()
-    {
-        // Arrange
-        var wallet = WalletData.GetWallet();
-        var amount = new Money(5.0m, Currency.Usd);
-
-        // Act
-        var result = wallet.AssignToSavings(amount, DateOnly.FromDateTime(DateTime.Now), DateTime.UtcNow);
-
-        // Assert
-        result.IsSuccessful.Should().BeTrue();
-        wallet.Operations.LastOrDefault()!.Type.Should().Be(WalletHistoryType.AssignedToSavings);
-        wallet.Operations.LastOrDefault()!.Amount.Should().Be(amount);
-    }
-
-    [Fact]
-    public void AssignToAvailable_Should_SetProperties()
-    {
-        // Arrange
-        var wallet = WalletData.GetWallet();
-        wallet.AssignToSavings(new Money(5.0m, Currency.Usd), DateOnly.FromDateTime(DateTime.Now), DateTime.UtcNow);
-
-        var amount = new Money(5.0m, Currency.Usd);
-        var availableAmount = wallet.AvailableAmount + amount;
-        var savingAmount = wallet.SavingsAmount - amount;
-
-        // Act
-        var result = wallet.AssignToAvailable(amount, DateOnly.FromDateTime(DateTime.Now), DateTime.UtcNow);
-
-        // Assert
-        result.IsSuccessful.Should().BeTrue();
-        wallet.AvailableAmount.Should().Be(availableAmount);
-        wallet.SavingsAmount.Should().Be(savingAmount);
-        wallet.UpdatedOnUtc.Should().NotBeNull();
-    }
-
-    [Fact]
-    public void AssignToAvailable_Should_RaiseWalletSavingsUpdatedEvent()
-    {
-        // Arrange
-        var wallet = WalletData.GetWallet();
-        wallet.AssignToSavings(new Money(5.0m, Currency.Usd), DateOnly.FromDateTime(DateTime.Now), DateTime.UtcNow);
-
-        var amount = new Money(5.0m, Currency.Usd);
-        wallet.ClearDomainEvents();
-
-        // Act
-        var result = wallet.AssignToAvailable(amount, DateOnly.FromDateTime(DateTime.Now), DateTime.UtcNow);
-
-        // Assert
-        result.IsSuccessful.Should().BeTrue();
-        var domainEvent = AssertDomainEventWasPublished<WalletSavingsUpdatedEvent>(wallet);
-        domainEvent.Should().NotBeNull();
-        domainEvent.WalletId.Should().Be(wallet.Id);
-    }
-
-    [Fact]
-    public void AssignToAvailable_Should_SetAssignedToAvailableOperation()
-    {
-        // Arrange
-        var wallet = WalletData.GetWallet();
-        wallet.AssignToSavings(new Money(5.0m, Currency.Usd), DateOnly.FromDateTime(DateTime.Now), DateTime.UtcNow);
-
-        var amount = new Money(5.0m, Currency.Usd);
-
-        // Act
-        var result = wallet.AssignToAvailable(amount, DateOnly.FromDateTime(DateTime.Now), DateTime.UtcNow);
-
-        // Assert
-        result.IsSuccessful.Should().BeTrue();
-        wallet.Operations.LastOrDefault()!.Type.Should().Be(WalletHistoryType.AssignedToAvailable);
-        wallet.Operations.LastOrDefault()!.Amount.Should().Be(amount);
-    }
-
-    [Fact]
-    public void AssignToAvailable_Should_Fail_WhenUnableToAssignToAvailable()
-    {
-        // Arrange
-        var wallet = WalletData.GetWallet();
-        var amount = wallet.SavingsAmount + new Money(5.0m, Currency.Usd);
-
-        // Act
-        var result = wallet.AssignToAvailable(amount, DateOnly.FromDateTime(DateTime.Now), DateTime.UtcNow);
-
-        // Assert
-        result.IsSuccessful.Should().BeFalse();
-        result.Error.Should().Be(WalletErrors.UnableToAssignToAvailable);
-    }
-
     [Fact]
     public void DepositTransaction_Should_SetProperties()
     {
```

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Api/Endpoints/Wallets/AssignToAvailableWallet.cs
git rm src/Aurora.Coinly.Api/Endpoints/Wallets/AssignToSavingsWallet.cs
git rm src/Aurora.Coinly.Application/Summary/UpdateSavings/UpdateSummarySavingsCommand.cs
git rm src/Aurora.Coinly.Application/Summary/UpdateSavings/UpdateSummarySavingsHandler.cs
git rm src/Aurora.Coinly.Application/Wallets/AssignToAvailable/AssignToAvailableCommand.cs
git rm src/Aurora.Coinly.Application/Wallets/AssignToAvailable/AssignToAvailableHandler.cs
git rm src/Aurora.Coinly.Application/Wallets/AssignToAvailable/AssignToAvailableValidator.cs
git rm src/Aurora.Coinly.Application/Wallets/AssignToSavings/AssignToSavingsCommand.cs
git rm src/Aurora.Coinly.Application/Wallets/AssignToSavings/AssignToSavingsHandler.cs
git rm src/Aurora.Coinly.Application/Wallets/AssignToSavings/AssignToSavingsValidator.cs
git rm src/Aurora.Coinly.Application/Wallets/AssignToSavings/UpdateSummaryOnSavingsAssignedEventHandler.cs
```

`src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs` (cambios):

```diff
@@ -5,7 +5,6 @@
     decimal TotalBalance,
     SummaryCard TotalIncome,
     SummaryCard TotalExpenses,
-    SummaryCard TotalSavings,
     List<MonthlyTrend> MonthlyTrends,
     List<CategoryExpense> ExpensesByCategory,
     List<DashboardTransactionModel> RecentTransactions,
@@ -20,8 +19,7 @@
     int Year,
     int Month,
     decimal Income,
-    decimal Expenses,
-    decimal Savings);
+    decimal Expenses);
 
 public sealed record CategoryExpense(
     Guid? CategoryId,
```

`src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs` (cambios):

```diff
@@ -62,7 +62,6 @@
             await totalBalanceTask,
             GetSummaryCard(currentPeriod.TotalIncome, previousPeriod.TotalIncome),
             GetSummaryCard(currentPeriod.TotalExpense, previousPeriod.TotalExpense),
-            GetSummaryCard(currentPeriod.Savings, previousPeriod.Savings),
             await monthlyTrendsTask,
             await categoryExpensesTask,
             await recentTransactionsTask,
@@ -101,7 +100,7 @@
 
         return summary
             ?? MonthlySummary
-                .Create(userContext.UserId, date.Year, CurrencyCode, decimal.Zero)
+                .Create(userContext.UserId, date.Year, CurrencyCode)
                 .ToList()
                 .Find(x => x.Month == date.Month);
     }
@@ -144,8 +143,7 @@
                 x.Year,
                 x.Month,
                 x.TotalIncome,
-                x.TotalExpense,
-                x.Savings))
+                x.TotalExpense))
             .ToListAsync(cancellationToken);
     }
 
```

`src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionHandler.cs` (cambios):

```diff
@@ -32,20 +32,11 @@
         List<MonthlySummary> summaries = [];
         if (!existsSummary)
         {
-            // Get savings from the wallets
-            List<Wallet> wallets = await dbContext
-                .Wallets
-                .Where(x => x.UserId == transaction.UserId && !x.IsDeleted)
-                .ToListAsync(cancellationToken);
-
-            decimal savingsAmount = wallets.Sum(x => x.SavingsAmount.Amount);
-
             // Create summaries for all months in the year
             summaries = [.. MonthlySummary.Create(
                 transaction.UserId,
                 transaction.PaymentDate!.Value.Year,
-                transaction.Amount.Currency.Code,
-                savingsAmount)];
+                transaction.Amount.Currency.Code)];
         }
 
         // Get monthly summary
```

`src/Aurora.Coinly.Application/Summary/MonthlySummaryModel.cs` (cambios):

```diff
@@ -6,8 +6,7 @@
     string CurrencyCode,
     decimal TotalIncome,
     decimal TotalExpense,
-    decimal Balance,
-    decimal Savings);
+    decimal Balance);
 
 internal static class MonthlySummaryModelExtensions
 {
@@ -19,7 +18,6 @@
             summary.CurrencyCode,
             summary.TotalIncome,
             summary.TotalExpense,
-            summary.Balance,
-            summary.Savings);
+            summary.Balance);
     }
 }
```

`src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs` (cambios):

```diff
@@ -11,15 +11,13 @@
     public decimal TotalIncome { get; private set; }
     public decimal TotalExpense { get; private set; }
     public decimal Balance => TotalIncome - TotalExpense;
-    public decimal Savings { get; private set; }
 
     private MonthlySummary() : base(Guid.NewGuid()) { }
 
     public static IList<MonthlySummary> Create(
         Guid userId,
         int year,
-        string currencyCode,
-        decimal savingsAmount)
+        string currencyCode)
     {
         List<MonthlySummary> summaries = [];
 
@@ -32,8 +30,7 @@
                 Month = month,
                 CurrencyCode = currencyCode,
                 TotalIncome = decimal.Zero,
-                TotalExpense = decimal.Zero,
-                Savings = savingsAmount
+                TotalExpense = decimal.Zero
             };
 
             summaries.Add(summary);
@@ -100,13 +97,6 @@
         return this;
     }
 
-    public void UpdateSavings(Money amount, bool isIncrement)
-    {
-        Savings = isIncrement
-            ? Savings + amount.Amount
-            : Savings - amount.Amount;
-    }
-
     private DateRange GetSummaryPeriod()
     {
         DateOnly firstDayOfMonth = new(Year, Month, 1);
```

`src/Aurora.Coinly.Domain/Wallets/Wallet.cs` (cambios):

```diff
@@ -95,52 +95,6 @@
         return this;
     }
 
-    public Result<Wallet> AssignToSavings(Money amount, DateOnly assignedOn, DateTime updatedOnUtc)
-    {
-        if (!IsAvailableForWithdrawal(amount))
-        {
-            return Result.Fail<Wallet>(WalletErrors.UnableToAssignToSavings);
-        }
-
-        AvailableAmount -= amount;
-        SavingsAmount += amount;
-        UpdatedOnUtc = updatedOnUtc;
-
-        AddOperation(
-            WalletHistoryType.AssignedToSavings,
-            "Assigned to savings",
-            amount,
-            assignedOn,
-            updatedOnUtc);
-
-        AddDomainEvent(new WalletSavingsUpdatedEvent(Id, UserId, amount, assignedOn, true));
-
-        return this;
-    }
-
-    public Result<Wallet> AssignToAvailable(Money amount, DateOnly assignedOn, DateTime updatedOnUtc)
-    {
-        if (SavingsAmount < amount)
-        {
-            return Result.Fail<Wallet>(WalletErrors.UnableToAssignToAvailable);
-        }
-
-        SavingsAmount -= amount;
-        AvailableAmount += amount;
-        UpdatedOnUtc = updatedOnUtc;
-
-        AddOperation(
-            WalletHistoryType.AssignedToAvailable,
-            "Assigned to available",
-            amount,
-            assignedOn,
-            updatedOnUtc);
-
-        AddDomainEvent(new WalletSavingsUpdatedEvent(Id, UserId, amount, assignedOn, false));
-
-        return this;
-    }
-
     public Result<Wallet> Deposit(Transaction transaction, DateTime updatedOnUtc)
     {
         if (!transaction.IsPaid)
```

`src/Aurora.Coinly.Domain/Wallets/WalletDomainEvents.cs` (completo):

```csharp
namespace Aurora.Coinly.Domain.Wallets;

public sealed class WalletBalanceUpdatedEvent(Guid walletId) : DomainEvent
{
    public Guid WalletId { get; init; } = walletId;
}
```

`src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs` (cambios):

```diff
@@ -25,12 +25,4 @@
     public static readonly BaseError TransactionNotBelongs = BaseError.Validation(
         "Wallet.TransactionNotBelongs",
         "The transaction does not belong to the wallet");
-
-    public static readonly BaseError UnableToAssignToAvailable = BaseError.Validation(
-        "Wallet.UnableToAssignToAvailable",
-        "Insufficient funds to assign to available amount");
-
-    public static readonly BaseError UnableToAssignToSavings = BaseError.Validation(
-        "Wallet.UnableToAssignToSavings",
-        "Insufficient funds to assign to savings");
 }
```

`src/Aurora.Coinly.Domain/Wallets/WalletHistory.cs` (cambios):

```diff
@@ -11,7 +11,7 @@
     public Money Amount { get; private set; }
     public Money AvailableBalance { get; private set; }
     public Money SavingsBalance { get; private set; }
-    public bool IsIncrement => Type is WalletHistoryType.Created or WalletHistoryType.Deposit or WalletHistoryType.AssignedToAvailable;
+    public bool IsIncrement => Type is WalletHistoryType.Created or WalletHistoryType.Deposit;
     public DateTime CreatedOnUtc { get; private set; }
 
     private WalletHistory() { }
```

`src/Aurora.Coinly.Domain/Wallets/WalletHistoryType.cs` (cambios):

```diff
@@ -4,7 +4,5 @@
 {
     Created,
     Deposit,
-    Withdrawal,
-    AssignedToSavings,
-    AssignedToAvailable
+    Withdrawal
 }
```

`src/Aurora.Coinly.Infrastructure/Configurations/MonthlySummaryConfiguration.cs` (cambios):

```diff
@@ -13,7 +13,6 @@
         builder.Property(x => x.CurrencyCode).HasMaxLength(3);
         builder.Property(x => x.TotalIncome).HasMoneyColumnType();
         builder.Property(x => x.TotalExpense).HasMoneyColumnType();
-        builder.Property(x => x.Savings).HasMoneyColumnType();
 
         builder.Ignore(x => x.Balance);
     }
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 390 tests, 0 fallos

- [x] Commit: `Remove savings assignment and savings figures` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs
git add src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs
git add src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionHandler.cs
git add src/Aurora.Coinly.Application/Summary/MonthlySummaryModel.cs
git add src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs
git add src/Aurora.Coinly.Domain/Wallets/Wallet.cs
git add src/Aurora.Coinly.Domain/Wallets/WalletDomainEvents.cs
git add src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs
git add src/Aurora.Coinly.Domain/Wallets/WalletHistory.cs
git add src/Aurora.Coinly.Domain/Wallets/WalletHistoryType.cs
git add src/Aurora.Coinly.Infrastructure/Configurations/MonthlySummaryConfiguration.cs
git add test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Remove savings assignment and savings figures"
```

### Tarea 4: wallet con un solo saldo, tipo y archivado

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Crear: `src/Aurora.Coinly.Domain/Wallets/SavingsPurpose.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/Wallet.cs`
- Borrar: `src/Aurora.Coinly.Domain/Wallets/WalletDomainEvents.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletHistory.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletHistoryType.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletType.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletData.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs`

Reescribe el agregado con la forma de dos constructores. Todo cambio de saldo pasa por `ApplyOperation`, que añade la operación al historial: así la suma del historial es siempre el saldo. `PaymentMethod` y `Transaction` solo se adaptan a los nombres nuevos; sus reglas cambian en la tarea 5. **La solución deja de compilar aquí** y vuelve a hacerlo en la tarea 13.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodTests.cs` (cambios):

```diff
@@ -111,18 +111,18 @@
     }
 
     [Fact]
-    public void Create_Should_Fail_WhenImmediateHasDeletedWallet()
+    public void Create_Should_Fail_WhenImmediateHasArchivedWallet()
     {
         // Arrange
-        var wallet = WalletData.GetWallet();
-        wallet.Delete(PaymentMethodData.CreatedOnUtc);
+        var wallet = WalletData.GetEmptyWallet();
+        wallet.Archive(PaymentMethodData.CreatedOnUtc);
 
         // Act
         var result = PaymentMethodData.CreatePaymentMethod(PaymentMethodType.Immediate, wallet, null);
 
         // Assert
         result.IsSuccessful.Should().BeFalse();
-        result.Error.Should().Be(WalletErrors.IsDeleted);
+        result.Error.Should().Be(WalletErrors.IsArchived);
     }
 
     [Fact]
@@ -341,20 +341,20 @@
     }
 
     [Fact]
-    public void Reactivate_Should_Fail_WhenWalletIsDeleted()
+    public void Reactivate_Should_Fail_WhenWalletIsArchived()
     {
         // Arrange
-        var wallet = WalletData.GetWallet();
+        var wallet = WalletData.GetEmptyWallet();
         var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
         paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);
-        wallet.Delete(PaymentMethodData.CreatedOnUtc);
+        wallet.Archive(PaymentMethodData.CreatedOnUtc);
 
         // Act
         var result = paymentMethod.Reactivate(null, PaymentMethodData.UpdatedOnUtc);
 
         // Assert
         result.IsSuccessful.Should().BeFalse();
-        result.Error.Should().Be(WalletErrors.IsDeleted);
+        result.Error.Should().Be(WalletErrors.IsArchived);
         paymentMethod.IsArchived.Should().BeTrue();
     }
 
@@ -362,10 +362,10 @@
     public void Reactivate_Should_ReplaceWallet_WhenWalletIsGiven()
     {
         // Arrange
-        var wallet = WalletData.GetWallet();
+        var wallet = WalletData.GetEmptyWallet();
         var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
         paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);
-        wallet.Delete(PaymentMethodData.CreatedOnUtc);
+        wallet.Archive(PaymentMethodData.CreatedOnUtc);
         var newWallet = WalletData.GetWallet();
 
         // Act
```

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` (cambios):

```diff
@@ -344,7 +344,7 @@
         // Assert
         result.IsSuccessful.Should().BeFalse();
         result.Error.Should().Be(WalletErrors.InsufficientFunds);
-        wallet.AvailableAmount.Should().Be(new Money(5.0m, Currency.Usd));
+        wallet.Balance.Should().Be(new Money(5.0m, Currency.Usd));
     }
 
     [Fact]
@@ -359,7 +359,7 @@
 
         // Assert
         result.IsSuccessful.Should().BeTrue();
-        wallet.AvailableAmount.Should().Be(new Money(-5.0m, Currency.Usd));
+        wallet.Balance.Should().Be(new Money(-5.0m, Currency.Usd));
     }
 
     [Fact]
```

`test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletData.cs` (completo):

```csharp
using System.Runtime.CompilerServices;
using Aurora.Coinly.Domain.UnitTests.Users;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Wallets;

internal static class WalletData
{
    public const string Name = "Name of the wallet";
    public static readonly Money InitialBalance = new(100.0m, Currency.Usd);
    public const bool AllowNegative = false;
    public const SavingsPurpose Purpose = SavingsPurpose.EmergencyFund;
    public const string? Notes = "Notes of the wallet";
    public static readonly DateOnly OpenedOn = new(2026, 3, 1);
    public static readonly DateTime CreatedOnUtc = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    public static Icon Icon => Icon.Create("wallet").Value;
    public static Color Color => Color.Create("#000000").Value;

    public static Wallet GetWallet() => GetWallet(InitialBalance, AllowNegative);

    public static Wallet GetWallet(Money initialBalance, bool allowNegative) =>
        CreateWallet(WalletType.Daily, null, initialBalance, allowNegative).Value;

    public static Wallet GetEmptyWallet() => GetWallet(Money.Zero(Currency.Usd), AllowNegative);

    public static Wallet GetSavingsWallet() => GetSavingsWallet(InitialBalance);

    public static Wallet GetSavingsWallet(Money initialBalance) =>
        CreateWallet(WalletType.Savings, Purpose, initialBalance, false).Value;

    public static Wallet GetArchivedWallet()
    {
        Wallet wallet = GetEmptyWallet();
        wallet.Archive(CreatedOnUtc);

        return wallet;
    }

    public static Result<Wallet> CreateWallet(
        WalletType type,
        SavingsPurpose? purpose,
        Money initialBalance,
        bool allowNegative,
        string name = Name) => Wallet.Create(
            UserData.GetUser().Id,
            name,
            initialBalance,
            type,
            purpose,
            allowNegative,
            Icon,
            Color,
            Notes,
            OpenedOn,
            CreatedOnUtc);

    // Only EF Core fills Wallet.Methods, so a test that needs them loaded adds them to the backing field
    public static void AttachPaymentMethod(Wallet wallet, PaymentMethod paymentMethod) =>
        GetMethods(wallet).Add(paymentMethod);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_methods")]
    private static extern ref List<PaymentMethod> GetMethods(Wallet wallet);
}
```

`test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs` (completo):

```csharp
using Aurora.Coinly.Domain.UnitTests.Categories;
using Aurora.Coinly.Domain.UnitTests.Methods;
using Aurora.Coinly.Domain.UnitTests.Transactions;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Wallets;

public class WalletTests : BaseTest
{
    private static readonly DateOnly OperationDate = new(2026, 3, 10);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Create_Should_SetProperties_WhenTypeIsDaily(bool allowNegative)
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, null, WalletData.InitialBalance, allowNegative);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Id.Should().NotBeEmpty();
        result.Value.Name.Should().Be(WalletData.Name);
        result.Value.Balance.Should().Be(WalletData.InitialBalance);
        result.Value.Type.Should().Be(WalletType.Daily);
        result.Value.Purpose.Should().BeNull();
        result.Value.AllowNegative.Should().Be(allowNegative);
        result.Value.Icon.Should().Be(WalletData.Icon);
        result.Value.Color.Should().Be(WalletData.Color);
        result.Value.Notes.Should().Be(WalletData.Notes);
        result.Value.OpenedOn.Should().Be(WalletData.OpenedOn);
        result.Value.LastOperationOn.Should().Be(WalletData.OpenedOn);
        result.Value.CreatedOnUtc.Should().Be(WalletData.CreatedOnUtc);
        result.Value.UpdatedOnUtc.Should().BeNull();
        result.Value.IsArchived.Should().BeFalse();
        result.Value.ArchivedOnUtc.Should().BeNull();
    }

    [Fact]
    public void Create_Should_SetPurpose_WhenTypeIsSavings()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Savings, SavingsPurpose.SpecificGoal, WalletData.InitialBalance, false);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Type.Should().Be(WalletType.Savings);
        result.Value.Purpose.Should().Be(SavingsPurpose.SpecificGoal);
        result.Value.AllowNegative.Should().BeFalse();
    }

    [Fact]
    public void Create_Should_AddInitialBalanceOperation()
    {
        // Arrange

        // Act
        var wallet = WalletData.GetWallet();

        // Assert
        var operation = wallet.Operations.Should().ContainSingle().Subject;
        operation.WalletId.Should().Be(wallet.Id);
        operation.Type.Should().Be(WalletHistoryType.InitialBalance);
        operation.Amount.Should().Be(WalletData.InitialBalance);
        operation.Description.Should().Be("Initial balance");
        operation.Date.Should().Be(WalletData.OpenedOn);
        operation.TransactionId.Should().BeNull();
        operation.CounterpartWalletId.Should().BeNull();
    }

    [Fact]
    public void Create_Should_TrimName()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, null, WalletData.InitialBalance, false, "  Banco  ");

        // Assert
        result.Value.Name.Should().Be("Banco");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_Fail_WhenNameIsEmpty(string name)
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, null, WalletData.InitialBalance, false, name);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NameRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenNameIsTooLong()
    {
        // Arrange
        string name = new('a', Wallet.MaxNameLength + 1);

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, null, WalletData.InitialBalance, false, name);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NameTooLong);
    }

    [Fact]
    public void Create_Should_Fail_WhenDailyHasPurpose()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, WalletData.Purpose, WalletData.InitialBalance, false);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenSavingsHasNoPurpose()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Savings, null, WalletData.InitialBalance, false);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenSavingsAllowsNegative()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Savings, WalletData.Purpose, WalletData.InitialBalance, true);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NegativeBalanceNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenInitialBalanceIsNegative()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, null, new Money(-1.0m, Currency.Usd), true);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NegativeBalanceNotAllowed);
    }

    [Fact]
    public void Update_Should_SetProperties_WhenTypeIsDaily()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var icon = Icon.Create("landmark").Value;
        var color = Color.Create("#FF5733").Value;

        // Act
        var result = wallet.Update("  Updated name  ", null, true, icon, color, "Updated notes", WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Name.Should().Be("Updated name");
        wallet.AllowNegative.Should().BeTrue();
        wallet.Icon.Should().Be(icon);
        wallet.Color.Should().Be(color);
        wallet.Notes.Should().Be("Updated notes");
        wallet.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
        wallet.Type.Should().Be(WalletType.Daily);
        wallet.Balance.Should().Be(WalletData.InitialBalance);
        wallet.Operations.Should().ContainSingle();
    }

    [Fact]
    public void Update_Should_ChangePurpose_WhenTypeIsSavings()
    {
        // Arrange
        var wallet = WalletData.GetSavingsWallet();

        // Act
        var result = Update(wallet, SavingsPurpose.LongTerm, false);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Purpose.Should().Be(SavingsPurpose.LongTerm);
    }

    [Fact]
    public void Update_Should_Fail_WhenDailyHasPurpose()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = Update(wallet, WalletData.Purpose, false);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeNotAllowed);
        wallet.Purpose.Should().BeNull();
    }

    [Fact]
    public void Update_Should_Fail_WhenSavingsHasNoPurpose()
    {
        // Arrange
        var wallet = WalletData.GetSavingsWallet();

        // Act
        var result = Update(wallet, null, false);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeRequired);
        wallet.Purpose.Should().Be(WalletData.Purpose);
    }

    [Fact]
    public void Update_Should_Fail_WhenSavingsAllowsNegative()
    {
        // Arrange
        var wallet = WalletData.GetSavingsWallet();

        // Act
        var result = Update(wallet, WalletData.Purpose, true);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NegativeBalanceNotAllowed);
        wallet.AllowNegative.Should().BeFalse();
    }

    [Fact]
    public void Update_Should_Fail_WhenWalletIsArchived()
    {
        // Arrange
        var wallet = WalletData.GetArchivedWallet();

        // Act
        var result = Update(wallet, null, false);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsArchived);
    }

    [Theory]
    [InlineData(WalletType.Daily)]
    [InlineData(WalletType.Savings)]
    public void Deposit_Should_IncreaseBalance_WhenIncomeIsPaid(WalletType type)
    {
        // Arrange
        var wallet = type is WalletType.Daily ? WalletData.GetWallet() : WalletData.GetSavingsWallet();
        var income = GetTransaction(TransactionType.Income);

        // Act
        var result = income.Pay(wallet, OperationDate, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Should().Be(new Money(110.0m, Currency.Usd));
        wallet.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);

        var operation = wallet.Operations.Last();
        operation.Type.Should().Be(WalletHistoryType.Income);
        operation.Amount.Should().Be(new Money(10.0m, Currency.Usd));
        operation.Description.Should().Be(TransactionData.Description);
        operation.Date.Should().Be(OperationDate);
        operation.TransactionId.Should().Be(income.Id);
        AssertHistoryAddsUpToBalance(wallet);
    }

    [Fact]
    public void Deposit_Should_Fail_WhenTransactionIsNotPaid()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = wallet.Deposit(GetTransaction(TransactionType.Income), WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotPaid);
    }

    [Fact]
    public void Withdraw_Should_DecreaseBalance_WhenExpenseIsPaid()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var expense = GetTransaction(TransactionType.Expense);

        // Act
        var result = expense.Pay(wallet, OperationDate, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Should().Be(new Money(90.0m, Currency.Usd));

        var operation = wallet.Operations.Last();
        operation.Type.Should().Be(WalletHistoryType.Expense);
        operation.Amount.Should().Be(new Money(-10.0m, Currency.Usd));
        operation.TransactionId.Should().Be(expense.Id);
        AssertHistoryAddsUpToBalance(wallet);
    }

    [Fact]
    public void Withdraw_Should_Fail_WhenTransactionIsNotPaid()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = wallet.Withdraw(GetTransaction(TransactionType.Expense), WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotPaid);
    }

    [Fact]
    public void LastOperationOn_Should_NotGoBack_WhenOperationIsOlder()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        GetTransaction(TransactionType.Income).Pay(wallet, OperationDate.AddDays(5), WalletData.UpdatedOnUtc);

        // Act
        GetTransaction(TransactionType.Income).Pay(wallet, OperationDate, WalletData.UpdatedOnUtc);

        // Assert
        wallet.Operations.Last().Date.Should().Be(OperationDate);
        wallet.LastOperationOn.Should().Be(OperationDate.AddDays(5));
    }

    [Fact]
    public void Archive_Should_SetProperties_WhenBalanceIsZero()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();

        // Act
        bool canBeArchived = wallet.CanBeArchived();
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        canBeArchived.Should().BeTrue();
        result.IsSuccessful.Should().BeTrue();
        wallet.IsArchived.Should().BeTrue();
        wallet.ArchivedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
        wallet.Operations.Should().ContainSingle();
    }

    [Theory]
    [InlineData(5.0)]
    [InlineData(-5.0)]
    public void Archive_Should_Fail_WhenBalanceIsNotZero(double balance)
    {
        // Arrange: a payment leaves the wallet with the given balance
        var wallet = WalletData.GetWallet(new Money((decimal)balance + TransactionData.Amount.Amount, Currency.Usd), true);
        GetTransaction(TransactionType.Expense).Pay(wallet, OperationDate, WalletData.CreatedOnUtc);

        // Act
        bool canBeArchived = wallet.CanBeArchived();
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        canBeArchived.Should().BeFalse();
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.BalanceNotZero);
        wallet.IsArchived.Should().BeFalse();
    }

    [Fact]
    public void Archive_Should_Fail_WhenHasActivePaymentMethod()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();
        WalletData.AttachPaymentMethod(wallet, PaymentMethodData.GetImmediatePaymentMethod(wallet));

        // Act
        bool canBeArchived = wallet.CanBeArchived();
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        canBeArchived.Should().BeFalse();
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.HasActivePaymentMethods);
        wallet.IsArchived.Should().BeFalse();
    }

    [Fact]
    public void Archive_Should_ReportBalanceFirst_WhenBothConditionsFail()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        WalletData.AttachPaymentMethod(wallet, PaymentMethodData.GetImmediatePaymentMethod(wallet));

        // Act
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        result.Error.Should().Be(WalletErrors.BalanceNotZero);
    }

    [Fact]
    public void Archive_Should_Succeed_WhenPaymentMethodsAreArchived()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
        paymentMethod.Archive(WalletData.CreatedOnUtc);
        WalletData.AttachPaymentMethod(wallet, paymentMethod);

        // Act
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.IsArchived.Should().BeTrue();
    }

    [Fact]
    public void Archive_Should_Fail_WhenWalletIsArchived()
    {
        // Arrange
        var wallet = WalletData.GetArchivedWallet();

        // Act
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsArchived);
        wallet.ArchivedOnUtc.Should().Be(WalletData.CreatedOnUtc);
    }

    [Fact]
    public void Reactivate_Should_KeepDataAndPaymentMethodsArchived()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
        paymentMethod.Archive(WalletData.CreatedOnUtc);
        WalletData.AttachPaymentMethod(wallet, paymentMethod);
        wallet.Archive(WalletData.CreatedOnUtc);

        // Act
        var result = wallet.Reactivate(WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.IsArchived.Should().BeFalse();
        wallet.ArchivedOnUtc.Should().BeNull();
        wallet.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
        wallet.Name.Should().Be(WalletData.Name);
        wallet.Balance.Should().Be(Money.Zero(Currency.Usd));
        paymentMethod.IsArchived.Should().BeTrue();
    }

    [Fact]
    public void Reactivate_Should_Fail_WhenWalletIsActive()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = wallet.Reactivate(WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsNotArchived);
    }

    private static Result<Wallet> Update(Wallet wallet, SavingsPurpose? purpose, bool allowNegative) => wallet.Update(
        WalletData.Name,
        purpose,
        allowNegative,
        WalletData.Icon,
        WalletData.Color,
        WalletData.Notes,
        WalletData.UpdatedOnUtc);

    private static Transaction GetTransaction(TransactionType type) => TransactionData.CreateTransaction(
        CategoryData.GetCategory(type).Subcategories.First(),
        null,
        WalletData.OpenedOn).Value;

    private static void AssertHistoryAddsUpToBalance(Wallet wallet) =>
        wallet.Operations.Sum(x => x.Amount.Amount).Should().Be(wallet.Balance.Amount);
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → errores de compilación `CS0246` y `CS0103` (`SavingsPurpose`) y `CS0117` (`WalletType.Daily`, `WalletType.Savings`)

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Domain/Wallets/WalletDomainEvents.cs
```

`src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs` (cambios):

```diff
@@ -116,7 +116,7 @@
         return this;
     }
 
-    // The current wallet must be loaded: an immediate method can't come back with a deleted one
+    // The current wallet must be loaded: an immediate method can't come back with an archived one
     public Result<PaymentMethod> Reactivate(Wallet? wallet, DateTime updatedOnUtc)
     {
         if (!IsArchived)
@@ -200,7 +200,7 @@
             return PaymentMethodErrors.WalletRequired;
         }
 
-        return wallet.IsDeleted ? WalletErrors.IsDeleted : null;
+        return wallet.IsArchived ? WalletErrors.IsArchived : null;
     }
 
     private static BaseError? ValidateBillingCycle(PaymentMethodType type, BillingCycle? billingCycle)
```

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (cambios):

```diff
@@ -87,12 +87,12 @@
             return Result.Fail<Transaction>(TransactionErrors.NotPending);
         }
 
-        if (wallet.IsDeleted)
+        if (wallet.IsArchived)
         {
-            return Result.Fail<Transaction>(WalletErrors.IsDeleted);
+            return Result.Fail<Transaction>(WalletErrors.IsArchived);
         }
 
-        if (wallet.AvailableAmount.Currency != Amount.Currency)
+        if (wallet.Balance.Currency != Amount.Currency)
         {
             return Result.Fail<Transaction>(WalletErrors.CurrenciesNotMatch);
         }
@@ -179,7 +179,7 @@
     {
         return Type switch
         {
-            TransactionType.Expense => wallet.IsAvailableForWithdrawal(Amount),
+            TransactionType.Expense => wallet.HasSufficientFunds(Amount),
             TransactionType.Income => true,
             _ => false
         };
@@ -189,7 +189,7 @@
     {
         return Type switch
         {
-            TransactionType.Income => Wallet?.IsAvailableForWithdrawal(Amount) ?? false,
+            TransactionType.Income => Wallet?.HasSufficientFunds(Amount) ?? false,
             TransactionType.Expense => true,
             _ => false
         };
```

`src/Aurora.Coinly.Domain/Wallets/SavingsPurpose.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Wallets;

public enum SavingsPurpose
{
    EmergencyFund,
    OccasionalExpenses,
    SpecificGoal,
    LongTerm,
    General
}
```

`src/Aurora.Coinly.Domain/Wallets/Wallet.cs` (completo):

```csharp
using Aurora.Coinly.Domain.Methods;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Domain.Wallets;

public sealed class Wallet : BaseEntity
{
    public const int MaxNameLength = 100;
    public const int MaxNotesLength = 1000;

    private const string InitialBalanceDescription = "Initial balance";

    private readonly List<WalletHistory> _operations = [];
    private readonly List<PaymentMethod> _methods = [];

    public Guid UserId { get; private set; }
    public string Name { get; private set; }
    public Money Balance { get; private set; }
    public WalletType Type { get; private set; }
    public SavingsPurpose? Purpose { get; private set; }
    public bool AllowNegative { get; private set; }
    public Icon Icon { get; private set; }
    public Color Color { get; private set; }
    public DateOnly OpenedOn { get; private set; }
    public DateOnly LastOperationOn { get; private set; }
    public string? Notes { get; private set; }
    public bool IsArchived { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public DateTime? ArchivedOnUtc { get; private set; }
    public IReadOnlyCollection<WalletHistory> Operations => _operations.AsReadOnly();
    public IReadOnlyCollection<PaymentMethod> Methods => _methods.AsReadOnly();

    private Wallet() : base(Guid.Empty) { } // EF Core

    private Wallet(
        Guid id,
        Guid userId,
        string name,
        Currency currency,
        WalletType type,
        SavingsPurpose? purpose,
        bool allowNegative,
        Icon icon,
        Color color,
        string? notes,
        DateOnly openedOn,
        DateTime createdOnUtc) : base(id)
    {
        UserId = userId;
        Name = name;
        Balance = Money.Zero(currency);
        Type = type;
        Purpose = purpose;
        AllowNegative = allowNegative;
        Icon = icon;
        Color = color;
        Notes = notes;
        OpenedOn = openedOn;
        LastOperationOn = openedOn;
        IsArchived = false;
        CreatedOnUtc = createdOnUtc;
    }

    public static Result<Wallet> Create(
        Guid userId,
        string name,
        Money initialBalance,
        WalletType type,
        SavingsPurpose? purpose,
        bool allowNegative,
        Icon icon,
        Color color,
        string? notes,
        DateOnly openedOn,
        DateTime createdOnUtc)
    {
        BaseError? error = ValidateName(name) ?? ValidateTypeData(type, purpose, allowNegative);
        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        if (initialBalance.Amount < 0)
        {
            return Result.Fail<Wallet>(WalletErrors.NegativeBalanceNotAllowed);
        }

        Wallet wallet = new(
            Guid.NewGuid(),
            userId,
            name.Trim(),
            initialBalance.Currency,
            type,
            purpose,
            allowNegative,
            icon,
            color,
            notes,
            openedOn,
            createdOnUtc);

        wallet.ApplyOperation(
            WalletHistoryType.InitialBalance,
            InitialBalanceDescription,
            initialBalance.Amount,
            openedOn,
            createdOnUtc);

        return wallet;
    }

    public Result<Wallet> Update(
        string name,
        SavingsPurpose? purpose,
        bool allowNegative,
        Icon icon,
        Color color,
        string? notes,
        DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<Wallet>(WalletErrors.IsArchived);
        }

        BaseError? error = ValidateName(name) ?? ValidateTypeData(Type, purpose, allowNegative);
        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        Name = name.Trim();
        Purpose = purpose;
        AllowNegative = allowNegative;
        Icon = icon;
        Color = color;
        Notes = notes;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<Wallet> Deposit(Transaction transaction, DateTime updatedOnUtc)
    {
        BaseError? error = transaction.IsPaid
            ? ValidateDeposit(transaction.Amount)
            : TransactionErrors.NotPaid;

        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        ApplyOperation(
            WalletHistoryType.Income,
            transaction.Description,
            transaction.Amount.Amount,
            transaction.PaymentDate!.Value,
            updatedOnUtc,
            transaction.Id);

        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<Wallet> Withdraw(Transaction transaction, DateTime updatedOnUtc)
    {
        BaseError? error = transaction.IsPaid
            ? ValidateWithdrawal(transaction.Amount)
            : TransactionErrors.NotPaid;

        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        ApplyOperation(
            WalletHistoryType.Expense,
            transaction.Description,
            -transaction.Amount.Amount,
            transaction.PaymentDate!.Value,
            updatedOnUtc,
            transaction.Id);

        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    // Methods must be loaded: an active method would lose the wallet it pays from
    public Result<Wallet> Archive(DateTime archivedOnUtc)
    {
        BaseError? error = ValidateArchiving();
        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        IsArchived = true;
        ArchivedOnUtc = archivedOnUtc;
        UpdatedOnUtc = archivedOnUtc;

        return this;
    }

    public Result<Wallet> Reactivate(DateTime updatedOnUtc)
    {
        if (!IsArchived)
        {
            return Result.Fail<Wallet>(WalletErrors.IsNotArchived);
        }

        IsArchived = false;
        ArchivedOnUtc = null;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public bool CanBeArchived() => ValidateArchiving() is null;

    internal BaseError? ValidateDeposit(Money amount)
    {
        if (IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        return amount.Currency == Balance.Currency ? null : WalletErrors.CurrenciesNotMatch;
    }

    internal BaseError? ValidateWithdrawal(Money amount)
    {
        if (IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        if (Type is WalletType.Savings)
        {
            return WalletErrors.SavingsCannotPay;
        }

        if (amount.Currency != Balance.Currency)
        {
            return WalletErrors.CurrenciesNotMatch;
        }

        return HasSufficientFunds(amount) ? null : WalletErrors.InsufficientFunds;
    }

    internal bool HasSufficientFunds(Money amount) => AllowNegative || Balance >= amount;

    // Every balance change goes through here, so the history always adds up to the balance
    private void ApplyOperation(
        WalletHistoryType type,
        string description,
        decimal signedAmount,
        DateOnly date,
        DateTime createdOnUtc,
        Guid? transactionId = null)
    {
        // A new instance: EF Core doesn't let two entities share an owned value
        Money amount = new(signedAmount, Balance.Currency);

        Balance += amount;

        if (date > LastOperationOn)
        {
            LastOperationOn = date;
        }

        _operations.Add(WalletHistory.Create(
            Id,
            transactionId,
            null,
            type,
            description,
            date,
            amount,
            createdOnUtc));
    }

    private BaseError? ValidateArchiving()
    {
        if (IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        if (!Balance.IsZero())
        {
            return WalletErrors.BalanceNotZero;
        }

        return _methods.Exists(x => !x.IsArchived) ? WalletErrors.HasActivePaymentMethods : null;
    }

    private static BaseError? ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return WalletErrors.NameRequired;
        }

        return name.Trim().Length > MaxNameLength ? WalletErrors.NameTooLong : null;
    }

    private static BaseError? ValidateTypeData(WalletType type, SavingsPurpose? purpose, bool allowNegative)
    {
        if (type is WalletType.Daily)
        {
            return purpose is null ? null : WalletErrors.PurposeNotAllowed;
        }

        if (purpose is null)
        {
            return WalletErrors.PurposeRequired;
        }

        return allowNegative ? WalletErrors.NegativeBalanceNotAllowed : null;
    }
}
```

`src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs` (completo):

```csharp
namespace Aurora.Coinly.Domain.Wallets;

public static class WalletErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "Wallet.NotFound",
        "The wallet with the specified identifier was not found");

    public static readonly BaseError NameRequired = BaseError.Validation(
        "Wallet.NameRequired",
        "The wallet name is required");

    public static readonly BaseError NameTooLong = BaseError.Validation(
        "Wallet.NameTooLong",
        $"The wallet name cannot exceed {Wallet.MaxNameLength} characters");

    public static readonly BaseError PurposeRequired = BaseError.Validation(
        "Wallet.PurposeRequired",
        "A savings wallet requires a purpose");

    public static readonly BaseError PurposeNotAllowed = BaseError.Validation(
        "Wallet.PurposeNotAllowed",
        "Only a savings wallet can have a purpose");

    public static readonly BaseError NegativeBalanceNotAllowed = BaseError.Validation(
        "Wallet.NegativeBalanceNotAllowed",
        "The wallet cannot have a negative balance");

    public static readonly BaseError SavingsCannotPay = BaseError.Validation(
        "Wallet.SavingsCannotPay",
        "A savings wallet cannot pay expenses or be linked to a payment method");

    public static readonly BaseError CurrenciesNotMatch = BaseError.Validation(
        "Wallet.CurrenciesNotMatch",
        "The currencies do not match");

    public static readonly BaseError InsufficientFunds = BaseError.Validation(
        "Wallet.InsufficientFunds",
        "The wallet does not have sufficient funds to perform this operation");

    public static readonly BaseError BalanceNotZero = BaseError.Validation(
        "Wallet.BalanceNotZero",
        "The wallet balance must be zero to archive it");

    public static readonly BaseError HasActivePaymentMethods = BaseError.Validation(
        "Wallet.HasActivePaymentMethods",
        "The wallet has active payment methods");

    public static readonly BaseError IsArchived = BaseError.Validation(
        "Wallet.IsArchived",
        "The wallet is archived");

    public static readonly BaseError IsNotArchived = BaseError.Validation(
        "Wallet.IsNotArchived",
        "The wallet is not archived");
}
```

`src/Aurora.Coinly.Domain/Wallets/WalletHistory.cs` (completo):

```csharp
namespace Aurora.Coinly.Domain.Wallets;

public sealed class WalletHistory
{
    public const int MaxDescriptionLength = 100;

    public Guid Id { get; private set; }
    public Guid WalletId { get; private set; }
    public Guid? TransactionId { get; private set; }
    public Guid? CounterpartWalletId { get; private set; }
    public WalletHistoryType Type { get; private set; }
    public string Description { get; private set; }
    public DateOnly Date { get; private set; }
    public Money Amount { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public Wallet? CounterpartWallet { get; private set; }

    private WalletHistory() { } // EF Core

    private WalletHistory(
        Guid id,
        Guid walletId,
        Guid? transactionId,
        Wallet? counterpartWallet,
        WalletHistoryType type,
        string description,
        DateOnly date,
        Money amount,
        DateTime createdOnUtc)
    {
        Id = id;
        WalletId = walletId;
        TransactionId = transactionId;
        CounterpartWalletId = counterpartWallet?.Id;
        CounterpartWallet = counterpartWallet;
        Type = type;
        Description = description;
        Date = date;
        Amount = amount;
        CreatedOnUtc = createdOnUtc;
    }

    // The amount is signed: positive when the money enters the wallet, negative when it leaves
    internal static WalletHistory Create(
        Guid walletId,
        Guid? transactionId,
        Wallet? counterpartWallet,
        WalletHistoryType type,
        string description,
        DateOnly date,
        Money amount,
        DateTime createdOnUtc) => new(
            Guid.NewGuid(),
            walletId,
            transactionId,
            counterpartWallet,
            type,
            description,
            date,
            amount,
            createdOnUtc);
}
```

`src/Aurora.Coinly.Domain/Wallets/WalletHistoryType.cs` (completo):

```csharp
namespace Aurora.Coinly.Domain.Wallets;

public enum WalletHistoryType
{
    InitialBalance,
    Income,
    Expense,
    Transfer,
    Adjustment
}
```

`src/Aurora.Coinly.Domain/Wallets/WalletType.cs` (completo):

```csharp
namespace Aurora.Coinly.Domain.Wallets;

public enum WalletType
{
    Daily,
    Savings
}
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → 267 tests, 0 fallos

- [x] Commit: `Give wallets a single balance, a type and archiving` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs
git add src/Aurora.Coinly.Domain/Transactions/Transaction.cs
git add src/Aurora.Coinly.Domain/Wallets/SavingsPurpose.cs
git add src/Aurora.Coinly.Domain/Wallets/Wallet.cs
git add src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs
git add src/Aurora.Coinly.Domain/Wallets/WalletHistory.cs
git add src/Aurora.Coinly.Domain/Wallets/WalletHistoryType.cs
git add src/Aurora.Coinly.Domain/Wallets/WalletType.cs
git add test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletData.cs
git add test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Give wallets a single balance, a type and archiving"
```

### Tarea 5: pagar solo desde wallets de uso diario

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`

`Transaction.Pay` pregunta al wallet si admite el movimiento antes de cambiar nada, y `PaymentMethod` rechaza un wallet archivado o de ahorro (COI-9.4, COI-12.3).

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodTests.cs` (cambios):

```diff
@@ -358,6 +358,77 @@
         paymentMethod.IsArchived.Should().BeTrue();
     }
 
+    [Fact]
+    public void Create_Should_Fail_WhenImmediateHasSavingsWallet()
+    {
+        // Arrange
+
+        // Act
+        var result = PaymentMethodData.CreatePaymentMethod(PaymentMethodType.Immediate, WalletData.GetSavingsWallet(), null);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(WalletErrors.SavingsCannotPay);
+    }
+
+    [Fact]
+    public void Update_Should_Fail_WhenNewWalletIsSavings()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
+
+        // Act
+        var result = paymentMethod.Update(
+            PaymentMethodData.Name,
+            WalletData.GetSavingsWallet(),
+            null,
+            PaymentMethodData.Notes,
+            PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(WalletErrors.SavingsCannotPay);
+        paymentMethod.WalletId.Should().Be(wallet.Id);
+    }
+
+    [Fact]
+    public void Update_Should_Fail_WhenNewWalletIsArchived()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
+
+        // Act
+        var result = paymentMethod.Update(
+            PaymentMethodData.Name,
+            WalletData.GetArchivedWallet(),
+            null,
+            PaymentMethodData.Notes,
+            PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(WalletErrors.IsArchived);
+        paymentMethod.WalletId.Should().Be(wallet.Id);
+    }
+
+    [Fact]
+    public void Reactivate_Should_Fail_WhenNewWalletIsSavings()
+    {
+        // Arrange
+        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod();
+        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);
+
+        // Act
+        var result = paymentMethod.Reactivate(WalletData.GetSavingsWallet(), PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(WalletErrors.SavingsCannotPay);
+        paymentMethod.IsArchived.Should().BeTrue();
+    }
+
     [Fact]
     public void Reactivate_Should_ReplaceWallet_WhenWalletIsGiven()
     {
```

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` (cambios):

```diff
@@ -362,6 +362,63 @@
         wallet.Balance.Should().Be(new Money(-5.0m, Currency.Usd));
     }
 
+    [Fact]
+    public void Pay_Should_Fail_WhenExpenseIsPaidFromSavingsWallet()
+    {
+        // Arrange
+        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
+        var wallet = WalletData.GetSavingsWallet();
+
+        // Act
+        var result = transaction.Pay(wallet, TransactionDate, PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(WalletErrors.SavingsCannotPay);
+        transaction.Status.Should().Be(TransactionStatus.Pending);
+        transaction.WalletId.Should().BeNull();
+        wallet.Balance.Should().Be(WalletData.InitialBalance);
+        wallet.Operations.Should().ContainSingle();
+    }
+
+    [Theory]
+    [InlineData(TransactionType.Income)]
+    [InlineData(TransactionType.Expense)]
+    public void Pay_Should_Fail_WhenWalletIsArchived(TransactionType type)
+    {
+        // Arrange
+        var transaction = TransactionData.CreateTransaction(
+            CategoryData.GetCategory(type).Subcategories.First(),
+            null,
+            TransactionDate).Value;
+        var wallet = WalletData.GetArchivedWallet();
+
+        // Act
+        var result = transaction.Pay(wallet, TransactionDate, PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(WalletErrors.IsArchived);
+        transaction.Status.Should().Be(TransactionStatus.Pending);
+        wallet.Operations.Should().ContainSingle();
+    }
+
+    [Fact]
+    public void Pay_Should_ChangeNothing_WhenPaymentDateIsBeforeTransactionDate()
+    {
+        // Arrange
+        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
+        var wallet = WalletData.GetWallet();
+
+        // Act
+        var result = transaction.Pay(wallet, TransactionDate.AddDays(-1), PaymentMethodData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        transaction.Status.Should().Be(TransactionStatus.Pending);
+        wallet.Balance.Should().Be(WalletData.InitialBalance);
+    }
+
     [Fact]
     public void UndoPayment_Should_Fail_WhenPaymentMethodIsImmediate()
     {
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → compila, con 4 fallos de 275: `Pay_Should_Fail_WhenExpenseIsPaidFromSavingsWallet`, `Create_Should_Fail_WhenImmediateHasSavingsWallet`, `Update_Should_Fail_WhenNewWalletIsSavings` y `Reactivate_Should_Fail_WhenNewWalletIsSavings`. Los demás tests nuevos ya pasan: fijan las reglas del wallet archivado, que ya se cumplían

- [x] Implementar

`src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs` (cambios):

```diff
@@ -200,7 +200,12 @@
             return PaymentMethodErrors.WalletRequired;
         }
 
-        return wallet.IsArchived ? WalletErrors.IsArchived : null;
+        if (wallet.IsArchived)
+        {
+            return WalletErrors.IsArchived;
+        }
+
+        return wallet.Type is WalletType.Savings ? WalletErrors.SavingsCannotPay : null;
     }
 
     private static BaseError? ValidateBillingCycle(PaymentMethodType type, BillingCycle? billingCycle)
```

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (cambios):

```diff
@@ -87,19 +87,13 @@
             return Result.Fail<Transaction>(TransactionErrors.NotPending);
         }
 
-        if (wallet.IsArchived)
-        {
-            return Result.Fail<Transaction>(WalletErrors.IsArchived);
-        }
+        BaseError? walletError = Type is TransactionType.Income
+            ? wallet.ValidateDeposit(Amount)
+            : wallet.ValidateWithdrawal(Amount);
 
-        if (wallet.Balance.Currency != Amount.Currency)
+        if (walletError is not null)
         {
-            return Result.Fail<Transaction>(WalletErrors.CurrenciesNotMatch);
-        }
-
-        if (!WalletIsAvailableForPayment(wallet))
-        {
-            return Result.Fail<Transaction>(WalletErrors.InsufficientFunds);
+            return Result.Fail<Transaction>(walletError);
         }
 
         if (paymentDate < TransactionDate)
@@ -175,16 +169,6 @@
         return this;
     }
 
-    private bool WalletIsAvailableForPayment(Wallet wallet)
-    {
-        return Type switch
-        {
-            TransactionType.Expense => wallet.HasSufficientFunds(Amount),
-            TransactionType.Income => true,
-            _ => false
-        };
-    }
-
     private bool WalletIsAvailableForUndoPayment()
     {
         return Type switch
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → 275 tests, 0 fallos

- [x] Commit: `Let only daily wallets pay expenses` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs
git add src/Aurora.Coinly.Domain/Transactions/Transaction.cs
git add test/Aurora.Coinly.Domain.UnitTests/Methods/PaymentMethodTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Let only daily wallets pay expenses"
```

### Tarea 6: transferir dinero entre wallets en Domain

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Wallets/Wallet.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs`

`TransferTo` comprueba todo antes de tocar ningún wallet, y luego cambia los dos y añade una operación a cada uno (COI-10.1 a COI-10.3).

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs` (cambios):

```diff
@@ -268,7 +268,7 @@
     public void Deposit_Should_IncreaseBalance_WhenIncomeIsPaid(WalletType type)
     {
         // Arrange
-        var wallet = type is WalletType.Daily ? WalletData.GetWallet() : WalletData.GetSavingsWallet();
+        var wallet = GetWallet(type);
         var income = GetTransaction(TransactionType.Income);
 
         // Act
@@ -352,6 +352,142 @@
         wallet.LastOperationOn.Should().Be(OperationDate.AddDays(5));
     }
 
+    [Theory]
+    [InlineData(WalletType.Daily, WalletType.Savings)]
+    [InlineData(WalletType.Savings, WalletType.Daily)]
+    [InlineData(WalletType.Daily, WalletType.Daily)]
+    [InlineData(WalletType.Savings, WalletType.Savings)]
+    public void TransferTo_Should_MoveMoneyBetweenWallets(WalletType sourceType, WalletType destinationType)
+    {
+        // Arrange
+        var source = GetWallet(sourceType);
+        var destination = GetWallet(destinationType);
+
+        // Act
+        var result = source.TransferTo(destination, new Money(40.0m, Currency.Usd), OperationDate, WalletData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        source.Balance.Should().Be(new Money(60.0m, Currency.Usd));
+        destination.Balance.Should().Be(new Money(140.0m, Currency.Usd));
+        source.LastOperationOn.Should().Be(OperationDate);
+        destination.LastOperationOn.Should().Be(OperationDate);
+        source.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
+        destination.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
+        source.DomainEvents.Should().BeEmpty();
+        destination.DomainEvents.Should().BeEmpty();
+        AssertHistoryAddsUpToBalance(source);
+        AssertHistoryAddsUpToBalance(destination);
+    }
+
+    [Fact]
+    public void TransferTo_Should_NameTheOtherWallet_WhenAddingOperations()
+    {
+        // Arrange
+        var source = WalletData.GetWallet();
+        var destination = WalletData.GetSavingsWallet();
+
+        // Act
+        source.TransferTo(destination, new Money(40.0m, Currency.Usd), OperationDate, WalletData.UpdatedOnUtc);
+
+        // Assert
+        var outgoing = source.Operations.Last();
+        outgoing.Type.Should().Be(WalletHistoryType.Transfer);
+        outgoing.Amount.Should().Be(new Money(-40.0m, Currency.Usd));
+        outgoing.Description.Should().Be("Transfer");
+        outgoing.Date.Should().Be(OperationDate);
+        outgoing.CounterpartWalletId.Should().Be(destination.Id);
+        outgoing.TransactionId.Should().BeNull();
+
+        var incoming = destination.Operations.Last();
+        incoming.Type.Should().Be(WalletHistoryType.Transfer);
+        incoming.Amount.Should().Be(new Money(40.0m, Currency.Usd));
+        incoming.CounterpartWalletId.Should().Be(source.Id);
+    }
+
+    [Fact]
+    public void TransferTo_Should_LeaveNegativeBalance_WhenSourceAllowsNegative()
+    {
+        // Arrange
+        var source = WalletData.GetWallet(WalletData.InitialBalance, true);
+
+        // Act
+        var result = source.TransferTo(
+            WalletData.GetSavingsWallet(),
+            new Money(150.0m, Currency.Usd),
+            OperationDate,
+            WalletData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        source.Balance.Should().Be(new Money(-50.0m, Currency.Usd));
+    }
+
+    [Theory]
+    [InlineData(WalletType.Daily)]
+    [InlineData(WalletType.Savings)]
+    public void TransferTo_Should_Fail_WhenSourceHasInsufficientFunds(WalletType sourceType)
+    {
+        // Arrange
+        var source = GetWallet(sourceType);
+
+        // Act & Assert
+        AssertTransferFails(source, WalletData.GetWallet(), new Money(100.01m, Currency.Usd), WalletErrors.InsufficientFunds);
+    }
+
+    [Theory]
+    [InlineData(0.0)]
+    [InlineData(-10.0)]
+    public void TransferTo_Should_Fail_WhenAmountIsNotPositive(double amount)
+    {
+        // Arrange
+        var source = WalletData.GetWallet();
+
+        // Act & Assert
+        AssertTransferFails(source, WalletData.GetWallet(), new Money((decimal)amount, Currency.Usd), WalletErrors.InvalidTransferAmount);
+    }
+
+    [Fact]
+    public void TransferTo_Should_Fail_WhenWalletsAreTheSame()
+    {
+        // Arrange
+        var source = WalletData.GetWallet();
+
+        // Act & Assert
+        AssertTransferFails(source, source, new Money(10.0m, Currency.Usd), WalletErrors.SameWalletTransfer);
+    }
+
+    [Fact]
+    public void TransferTo_Should_Fail_WhenCurrenciesAreDifferent()
+    {
+        // Arrange
+        var source = WalletData.GetWallet();
+        var destination = WalletData.GetWallet(new Money(100.0m, Currency.Eur), false);
+
+        // Act & Assert
+        AssertTransferFails(source, destination, new Money(10.0m, Currency.Usd), WalletErrors.CurrenciesNotMatch);
+    }
+
+    [Fact]
+    public void TransferTo_Should_Fail_WhenSourceIsArchived()
+    {
+        // Arrange
+        var source = WalletData.GetArchivedWallet();
+
+        // Act & Assert
+        AssertTransferFails(source, WalletData.GetWallet(), new Money(10.0m, Currency.Usd), WalletErrors.IsArchived);
+    }
+
+    [Fact]
+    public void TransferTo_Should_Fail_WhenDestinationIsArchived()
+    {
+        // Arrange
+        var source = WalletData.GetWallet();
+
+        // Act & Assert
+        AssertTransferFails(source, WalletData.GetArchivedWallet(), new Money(10.0m, Currency.Usd), WalletErrors.IsArchived);
+    }
+
     [Fact]
     public void Archive_Should_SetProperties_WhenBalanceIsZero()
     {
@@ -500,6 +636,24 @@
         WalletData.Notes,
         WalletData.UpdatedOnUtc);
 
+    private static Wallet GetWallet(WalletType type) =>
+        type is WalletType.Daily ? WalletData.GetWallet() : WalletData.GetSavingsWallet();
+
+    private static void AssertTransferFails(Wallet source, Wallet destination, Money amount, BaseError error)
+    {
+        Money sourceBalance = source.Balance;
+        Money destinationBalance = destination.Balance;
+
+        var result = source.TransferTo(destination, amount, OperationDate, WalletData.UpdatedOnUtc);
+
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(error);
+        source.Balance.Should().Be(sourceBalance);
+        destination.Balance.Should().Be(destinationBalance);
+        source.Operations.Should().ContainSingle();
+        destination.Operations.Should().ContainSingle();
+    }
+
     private static Transaction GetTransaction(TransactionType type) => TransactionData.CreateTransaction(
         CategoryData.GetCategory(type).Subcategories.First(),
         null,
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → errores de compilación `CS1061` (`Wallet.TransferTo`) y `CS0117` (`SameWalletTransfer`, `InvalidTransferAmount`)

- [x] Implementar

`src/Aurora.Coinly.Domain/Wallets/Wallet.cs` (cambios):

```diff
@@ -9,6 +9,7 @@
     public const int MaxNotesLength = 1000;
 
     private const string InitialBalanceDescription = "Initial balance";
+    private const string TransferDescription = "Transfer";
 
     private readonly List<WalletHistory> _operations = [];
     private readonly List<PaymentMethod> _methods = [];
@@ -189,6 +190,25 @@
         return this;
     }
 
+    // Changes both wallets, so a transfer can't be left halfway
+    public Result<Wallet> TransferTo(
+        Wallet destination,
+        Money amount,
+        DateOnly transferredOn,
+        DateTime updatedOnUtc)
+    {
+        BaseError? error = ValidateTransfer(destination, amount);
+        if (error is not null)
+        {
+            return Result.Fail<Wallet>(error);
+        }
+
+        ApplyTransfer(destination, -amount.Amount, transferredOn, updatedOnUtc);
+        destination.ApplyTransfer(this, amount.Amount, transferredOn, updatedOnUtc);
+
+        return this;
+    }
+
     // Methods must be loaded: an active method would lose the wallet it pays from
     public Result<Wallet> Archive(DateTime archivedOnUtc)
     {
@@ -253,6 +273,19 @@
 
     internal bool HasSufficientFunds(Money amount) => AllowNegative || Balance >= amount;
 
+    private void ApplyTransfer(Wallet counterpart, decimal signedAmount, DateOnly date, DateTime updatedOnUtc)
+    {
+        ApplyOperation(
+            WalletHistoryType.Transfer,
+            TransferDescription,
+            signedAmount,
+            date,
+            updatedOnUtc,
+            counterpartWallet: counterpart);
+
+        UpdatedOnUtc = updatedOnUtc;
+    }
+
     // Every balance change goes through here, so the history always adds up to the balance
     private void ApplyOperation(
         WalletHistoryType type,
@@ -260,7 +293,8 @@
         decimal signedAmount,
         DateOnly date,
         DateTime createdOnUtc,
-        Guid? transactionId = null)
+        Guid? transactionId = null,
+        Wallet? counterpartWallet = null)
     {
         // A new instance: EF Core doesn't let two entities share an owned value
         Money amount = new(signedAmount, Balance.Currency);
@@ -275,7 +309,7 @@
         _operations.Add(WalletHistory.Create(
             Id,
             transactionId,
-            null,
+            counterpartWallet,
             type,
             description,
             date,
@@ -283,6 +317,31 @@
             createdOnUtc));
     }
 
+    private BaseError? ValidateTransfer(Wallet destination, Money amount)
+    {
+        if (amount.Amount <= 0)
+        {
+            return WalletErrors.InvalidTransferAmount;
+        }
+
+        if (destination.Id == Id)
+        {
+            return WalletErrors.SameWalletTransfer;
+        }
+
+        if (IsArchived || destination.IsArchived)
+        {
+            return WalletErrors.IsArchived;
+        }
+
+        if (amount.Currency != Balance.Currency || destination.Balance.Currency != Balance.Currency)
+        {
+            return WalletErrors.CurrenciesNotMatch;
+        }
+
+        return HasSufficientFunds(amount) ? null : WalletErrors.InsufficientFunds;
+    }
+
     private BaseError? ValidateArchiving()
     {
         if (IsArchived)
```

`src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs` (cambios):

```diff
@@ -30,6 +30,14 @@
         "Wallet.SavingsCannotPay",
         "A savings wallet cannot pay expenses or be linked to a payment method");
 
+    public static readonly BaseError SameWalletTransfer = BaseError.Validation(
+        "Wallet.SameWalletTransfer",
+        "The source and destination wallets must be different");
+
+    public static readonly BaseError InvalidTransferAmount = BaseError.Validation(
+        "Wallet.InvalidTransferAmount",
+        "The transfer amount must be greater than zero");
+
     public static readonly BaseError CurrenciesNotMatch = BaseError.Validation(
         "Wallet.CurrenciesNotMatch",
         "The currencies do not match");
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → 289 tests, 0 fallos

- [x] Commit: `Transfer money between wallets in the domain` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Wallets/Wallet.cs
git add src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs
git add test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Transfer money between wallets in the domain"
```

### Tarea 7: ajustar el saldo al real en Domain

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Wallets/Wallet.cs`
- Modificar: `src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs`

`AdjustBalance` recibe el saldo real y guarda la diferencia como operación (COI-11.1 a COI-11.4).

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs` (cambios):

```diff
@@ -488,6 +488,107 @@
         AssertTransferFails(source, WalletData.GetArchivedWallet(), new Money(10.0m, Currency.Usd), WalletErrors.IsArchived);
     }
 
+    [Theory]
+    [InlineData(WalletType.Daily, 85.0)]
+    [InlineData(WalletType.Daily, 0.0)]
+    [InlineData(WalletType.Savings, 130.5)]
+    public void AdjustBalance_Should_SetBalanceAndRecordDifference(WalletType type, double balance)
+    {
+        // Arrange
+        var wallet = GetWallet(type);
+        var newBalance = new Money((decimal)balance, Currency.Usd);
+
+        // Act
+        var result = wallet.AdjustBalance(newBalance, "  Gastos menores  ", OperationDate, WalletData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        wallet.Balance.Should().Be(newBalance);
+        wallet.LastOperationOn.Should().Be(OperationDate);
+        wallet.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
+        wallet.DomainEvents.Should().BeEmpty();
+
+        var operation = wallet.Operations.Last();
+        operation.Type.Should().Be(WalletHistoryType.Adjustment);
+        operation.Amount.Should().Be(newBalance - WalletData.InitialBalance);
+        operation.Description.Should().Be("Gastos menores");
+        operation.Date.Should().Be(OperationDate);
+        operation.TransactionId.Should().BeNull();
+        operation.CounterpartWalletId.Should().BeNull();
+        AssertHistoryAddsUpToBalance(wallet);
+    }
+
+    [Theory]
+    [InlineData(null)]
+    [InlineData("   ")]
+    public void AdjustBalance_Should_UseDefaultDescription_WhenThereAreNoNotes(string? notes)
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+
+        // Act
+        wallet.AdjustBalance(new Money(85.0m, Currency.Usd), notes, OperationDate, WalletData.UpdatedOnUtc);
+
+        // Assert
+        wallet.Operations.Last().Description.Should().Be("Balance adjustment");
+    }
+
+    [Fact]
+    public void AdjustBalance_Should_AcceptNegative_WhenWalletAllowsIt()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet(WalletData.InitialBalance, true);
+
+        // Act
+        var result = wallet.AdjustBalance(new Money(-50.0m, Currency.Usd), null, OperationDate, WalletData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        wallet.Balance.Should().Be(new Money(-50.0m, Currency.Usd));
+    }
+
+    [Theory]
+    [InlineData(WalletType.Daily)]
+    [InlineData(WalletType.Savings)]
+    public void AdjustBalance_Should_Fail_WhenNegativeIsNotAllowed(WalletType type)
+    {
+        // Arrange
+        var wallet = GetWallet(type);
+
+        // Act & Assert
+        AssertAdjustmentFails(wallet, new Money(-50.0m, Currency.Usd), WalletErrors.NegativeBalanceNotAllowed);
+    }
+
+    [Fact]
+    public void AdjustBalance_Should_Fail_WhenBalanceIsTheSame()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+
+        // Act & Assert
+        AssertAdjustmentFails(wallet, WalletData.InitialBalance, WalletErrors.BalanceUnchanged);
+    }
+
+    [Fact]
+    public void AdjustBalance_Should_Fail_WhenCurrencyIsDifferent()
+    {
+        // Arrange
+        var wallet = WalletData.GetWallet();
+
+        // Act & Assert
+        AssertAdjustmentFails(wallet, new Money(85.0m, Currency.Eur), WalletErrors.CurrenciesNotMatch);
+    }
+
+    [Fact]
+    public void AdjustBalance_Should_Fail_WhenWalletIsArchived()
+    {
+        // Arrange
+        var wallet = WalletData.GetArchivedWallet();
+
+        // Act & Assert
+        AssertAdjustmentFails(wallet, new Money(85.0m, Currency.Usd), WalletErrors.IsArchived);
+    }
+
     [Fact]
     public void Archive_Should_SetProperties_WhenBalanceIsZero()
     {
@@ -654,6 +755,18 @@
         destination.Operations.Should().ContainSingle();
     }
 
+    private static void AssertAdjustmentFails(Wallet wallet, Money balance, BaseError error)
+    {
+        Money previousBalance = wallet.Balance;
+
+        var result = wallet.AdjustBalance(balance, null, OperationDate, WalletData.UpdatedOnUtc);
+
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(error);
+        wallet.Balance.Should().Be(previousBalance);
+        wallet.Operations.Should().ContainSingle();
+    }
+
     private static Transaction GetTransaction(TransactionType type) => TransactionData.CreateTransaction(
         CategoryData.GetCategory(type).Subcategories.First(),
         null,
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → errores de compilación `CS1061` (`Wallet.AdjustBalance`) y `CS0117` (`BalanceUnchanged`)

- [x] Implementar

`src/Aurora.Coinly.Domain/Wallets/Wallet.cs` (cambios):

```diff
@@ -10,6 +10,7 @@
 
     private const string InitialBalanceDescription = "Initial balance";
     private const string TransferDescription = "Transfer";
+    private const string AdjustmentDescription = "Balance adjustment";
 
     private readonly List<WalletHistory> _operations = [];
     private readonly List<PaymentMethod> _methods = [];
@@ -209,6 +210,30 @@
         return this;
     }
 
+    public Result<Wallet> AdjustBalance(
+        Money balance,
+        string? notes,
+        DateOnly adjustedOn,
+        DateTime updatedOnUtc)
+    {
+        BaseError? error = ValidateAdjustment(balance);
+        if (error is not null)
+        {
+            return Result.Fail<Wallet>(error);
+        }
+
+        ApplyOperation(
+            WalletHistoryType.Adjustment,
+            string.IsNullOrWhiteSpace(notes) ? AdjustmentDescription : notes.Trim(),
+            balance.Amount - Balance.Amount,
+            adjustedOn,
+            updatedOnUtc);
+
+        UpdatedOnUtc = updatedOnUtc;
+
+        return this;
+    }
+
     // Methods must be loaded: an active method would lose the wallet it pays from
     public Result<Wallet> Archive(DateTime archivedOnUtc)
     {
@@ -342,6 +367,26 @@
         return HasSufficientFunds(amount) ? null : WalletErrors.InsufficientFunds;
     }
 
+    private BaseError? ValidateAdjustment(Money balance)
+    {
+        if (IsArchived)
+        {
+            return WalletErrors.IsArchived;
+        }
+
+        if (balance.Currency != Balance.Currency)
+        {
+            return WalletErrors.CurrenciesNotMatch;
+        }
+
+        if (balance == Balance)
+        {
+            return WalletErrors.BalanceUnchanged;
+        }
+
+        return balance.Amount < 0 && !AllowNegative ? WalletErrors.NegativeBalanceNotAllowed : null;
+    }
+
     private BaseError? ValidateArchiving()
     {
         if (IsArchived)
```

`src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs` (cambios):

```diff
@@ -46,6 +46,10 @@
         "Wallet.InsufficientFunds",
         "The wallet does not have sufficient funds to perform this operation");
 
+    public static readonly BaseError BalanceUnchanged = BaseError.Validation(
+        "Wallet.BalanceUnchanged",
+        "The wallet already has that balance");
+
     public static readonly BaseError BalanceNotZero = BaseError.Validation(
         "Wallet.BalanceNotZero",
         "The wallet balance must be zero to archive it");
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → 300 tests, 0 fallos

- [x] Commit: `Adjust a wallet balance to the real one in the domain` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Wallets/Wallet.cs
git add src/Aurora.Coinly.Domain/Wallets/WalletErrors.cs
git add test/Aurora.Coinly.Domain.UnitTests/Wallets/WalletTests.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Adjust a wallet balance to the real one in the domain"
```

### Tarea 8: crear, editar, archivar y reactivar wallets en Application

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs`
- Modificar: `src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/Create/CreateWalletCommand.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/Create/CreateWalletHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/Create/CreateWalletValidator.cs`
- Borrar: `src/Aurora.Coinly.Application/Wallets/Delete/DeleteWalletCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Wallets/Delete/DeleteWalletHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/GetById/GetWalletByIdHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListQuery.cs`
- Crear: `src/Aurora.Coinly.Application/Wallets/Reactivate/ReactivateWalletCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Wallets/Reactivate/ReactivateWalletHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsCommand.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletCommand.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/WalletModel.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/WalletTransactionModel.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Methods/PaymentMethodCommandData.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Methods/Reactivate/ReactivatePaymentMethodHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Transactions/Process/ProcessTransactionPaymentHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/Archive/ArchiveWalletHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/Create/CreateWalletHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/Create/CreateWalletValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/Reactivate/ReactivateWalletHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/Update/UpdateWalletHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/WalletCommandData.cs`

Archivar sustituye a eliminar. `TransferBetweenWalletsHandler` pasa a usar `TransferTo`; sus tests van en la tarea 9. `WalletModel`, `WalletTransactionModel` y las consultas solo se adaptan para compilar: la tarea 10 las sustituye. Application vuelve a compilar aquí; Infrastructure y Api, todavía no.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Methods/PaymentMethodCommandData.cs` (cambios):

```diff
@@ -11,17 +11,19 @@
 
     public static Wallet GetWallet(
         Guid userId,
-        decimal availableAmount = 100m,
+        decimal initialBalance = 100m,
         string currencyCode = "USD") => Wallet.Create(
             userId,
             "Banco",
-            new Money(availableAmount, Currency.FromCode(currencyCode)),
-            WalletType.Bank,
+            new Money(initialBalance, Currency.FromCode(currencyCode)),
+            WalletType.Daily,
+            null,
             false,
+            Icon.Create("landmark").Value,
             Color.Create("#000000").Value,
             null,
             Today,
-            UtcNow);
+            UtcNow).Value;
 
     public static PaymentMethod GetImmediateMethod(Wallet wallet, bool isDefault = false) => PaymentMethod.Create(
         wallet.UserId,
```

`test/Aurora.Coinly.Application.UnitTests/Methods/Reactivate/ReactivatePaymentMethodHandlerTests.cs` (cambios):

```diff
@@ -34,15 +34,15 @@
     }
 
     [Fact]
-    public async Task Should_ReplaceDeletedWallet_When_OtherWalletIsGiven()
+    public async Task Should_ReplaceArchivedWallet_When_OtherWalletIsGiven()
     {
         // Arrange
-        Wallet deletedWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
+        Wallet archivedWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId, 0m);
         Wallet newWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
-        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(deletedWallet);
+        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(archivedWallet);
         method.Archive(PaymentMethodCommandData.UtcNow);
-        deletedWallet.Delete(PaymentMethodCommandData.UtcNow);
-        _dbContext.Seed(c => c.Wallets, deletedWallet, newWallet);
+        archivedWallet.Archive(PaymentMethodCommandData.UtcNow);
+        _dbContext.Seed(c => c.Wallets, archivedWallet, newWallet);
         _dbContext.Seed(c => c.PaymentMethods, method);
 
         // Act
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs` (cambios):

```diff
@@ -99,8 +99,8 @@
             x.WalletId == wallet.Id &&
             x.PaymentDate == CategoryCommandData.Today &&
             x.MaxPaymentDate == CategoryCommandData.Today));
-        wallet.AvailableAmount.Should().Be(new Money(75m, Currency.Usd));
-        wallet.Operations.Should().Contain(x => x.Type == WalletHistoryType.Withdrawal);
+        wallet.Balance.Should().Be(new Money(75m, Currency.Usd));
+        wallet.Operations.Should().Contain(x => x.Type == WalletHistoryType.Expense);
         await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
     }
 
```

`test/Aurora.Coinly.Application.UnitTests/Transactions/Process/ProcessTransactionPaymentHandlerTests.cs` (cambios):

```diff
@@ -33,7 +33,7 @@
         // Assert
         result.IsSuccessful.Should().BeTrue();
         transaction.IsPaid.Should().BeTrue();
-        wallet.AvailableAmount.Should().Be(new Money(75m, Currency.Usd));
+        wallet.Balance.Should().Be(new Money(75m, Currency.Usd));
     }
 
     [Fact]
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/Archive/ArchiveWalletHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.Archive;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Archive;

public sealed class ArchiveWalletHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ArchiveWalletHandler _handler;

    public ArchiveWalletHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _handler = new ArchiveWalletHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ArchiveWallet_When_BalanceIsZero()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId, 0m);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ArchiveWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.IsArchived.Should().BeTrue();
        wallet.ArchivedOnUtc.Should().Be(WalletCommandData.UtcNow);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_BalanceIsNotZero()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ArchiveWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.BalanceNotZero);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.OtherUserId, 0m);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ArchiveWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        wallet.IsArchived.Should().BeFalse();
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/Create/CreateWalletHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.Create;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Create;

public sealed class CreateWalletHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DbSet<Wallet> _wallets;
    private readonly CreateWalletHandler _handler;

    public CreateWalletHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _wallets = _dbContext.Seed(c => c.Wallets);
        _handler = new CreateWalletHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Theory]
    [InlineData(WalletType.Daily, null)]
    [InlineData(WalletType.Savings, SavingsPurpose.EmergencyFund)]
    public async Task Should_AddWallet_When_DataIsValid(WalletType type, SavingsPurpose? purpose)
    {
        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(type, purpose), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _wallets.Received(1).Add(Arg.Is<Wallet>(x =>
            x.Id == result.Value &&
            x.UserId == WalletCommandData.UserId &&
            x.Type == type &&
            x.Purpose == purpose &&
            x.Balance == new Money(500m, Currency.Usd) &&
            x.Icon.Value == WalletCommandData.IconValue));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_DomainRejectsTheData()
    {
        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(WalletType.Savings, null), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeRequired);
        _wallets.DidNotReceive().Add(Arg.Any<Wallet>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static CreateWalletCommand GetCommand(WalletType type, SavingsPurpose? purpose) => new(
        "Banco",
        "USD",
        500m,
        type,
        purpose,
        false,
        WalletCommandData.IconValue,
        WalletCommandData.ColorValue,
        null,
        WalletCommandData.Today);
}
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/Create/CreateWalletValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.Create;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Create;

public sealed class CreateWalletValidatorTests
{
    private static readonly CreateWalletCommand ValidCommand = new(
        "Banco",
        "USD",
        500m,
        WalletType.Daily,
        null,
        false,
        WalletCommandData.IconValue,
        WalletCommandData.ColorValue,
        null,
        WalletCommandData.Today);

    private readonly CreateWalletValidator _validator = new();

    [Fact]
    public void Should_BeValid_When_DataIsComplete()
    {
        // Act & Assert
        _validator.Validate(ValidCommand).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Should_BeInvalid_When_TypeIsMissing()
    {
        // Act & Assert
        AssertInvalid(ValidCommand with { Type = null }, nameof(CreateWalletCommand.Type));
    }

    [Fact]
    public void Should_BeInvalid_When_TypeIsNotInTheList()
    {
        // Act & Assert
        AssertInvalid(ValidCommand with { Type = (WalletType)99 }, nameof(CreateWalletCommand.Type));
    }

    [Fact]
    public void Should_BeInvalid_When_PurposeIsNotInTheList()
    {
        // Act & Assert
        AssertInvalid(ValidCommand with { Purpose = (SavingsPurpose)99 }, nameof(CreateWalletCommand.Purpose));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Not Valid")]
    public void Should_BeInvalid_When_IconIsMissingOrMalformed(string? icon)
    {
        // Act & Assert
        AssertInvalid(ValidCommand with { Icon = icon! }, nameof(CreateWalletCommand.Icon));
    }

    [Fact]
    public void Should_BeInvalid_When_InitialBalanceIsNegative()
    {
        // Act & Assert
        AssertInvalid(ValidCommand with { Amount = -1m }, nameof(CreateWalletCommand.Amount));
    }

    private void AssertInvalid(CreateWalletCommand command, string propertyName)
    {
        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().OnlyContain(x => x.PropertyName == propertyName);
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/Reactivate/ReactivateWalletHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.Reactivate;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Reactivate;

public sealed class ReactivateWalletHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ReactivateWalletHandler _handler;

    public ReactivateWalletHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _handler = new ReactivateWalletHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ReactivateWallet_When_WalletIsArchived()
    {
        // Arrange
        Wallet wallet = GetArchivedWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ReactivateWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.IsArchived.Should().BeFalse();
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_WalletIsActive()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetDailyWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ReactivateWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsNotArchived);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = GetArchivedWallet(WalletCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ReactivateWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        wallet.IsArchived.Should().BeTrue();
    }

    private static Wallet GetArchivedWallet(Guid userId)
    {
        Wallet wallet = WalletCommandData.GetDailyWallet(userId, 0m);
        wallet.Archive(WalletCommandData.UtcNow);

        return wallet;
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/Update/UpdateWalletHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.Update;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Update;

public sealed class UpdateWalletHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly UpdateWalletHandler _handler;

    public UpdateWalletHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _handler = new UpdateWalletHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_UpdateWallet_When_WalletIsOwn()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, SavingsPurpose.LongTerm), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Name.Should().Be("Póliza");
        wallet.Purpose.Should().Be(SavingsPurpose.LongTerm);
        wallet.Icon.Value.Should().Be("piggy-bank");
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_DomainRejectsTheData()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, null), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeRequired);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, SavingsPurpose.LongTerm), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        wallet.Name.Should().Be("Emergencia");
    }

    private static UpdateWalletCommand GetCommand(Guid id, SavingsPurpose? purpose) => new(
        id,
        "Póliza",
        purpose,
        false,
        "piggy-bank",
        WalletCommandData.ColorValue,
        null);
}
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/WalletCommandData.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.UnitTests.Wallets;

internal static class WalletCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);
    public const string IconValue = "landmark";
    public const string ColorValue = "#1E88E5";

    public static Wallet GetDailyWallet(Guid userId, decimal initialBalance = 100m, string name = "Banco") =>
        GetWallet(userId, name, WalletType.Daily, null, initialBalance);

    public static Wallet GetSavingsWallet(Guid userId, decimal initialBalance = 100m, string name = "Emergencia") =>
        GetWallet(userId, name, WalletType.Savings, SavingsPurpose.EmergencyFund, initialBalance);

    private static Wallet GetWallet(
        Guid userId,
        string name,
        WalletType type,
        SavingsPurpose? purpose,
        decimal initialBalance) => Wallet.Create(
            userId,
            name,
            new Money(initialBalance, Currency.Usd),
            type,
            purpose,
            false,
            Icon.Create(IconValue).Value,
            Color.Create(ColorValue).Value,
            null,
            new DateOnly(2026, 3, 1),
            UtcNow).Value;
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila `src/Aurora.Coinly.Application`, con errores como `CS1061` (`Wallet.TotalAmount`, `Wallet.IsDeleted`, `Wallet.AvailableAmount`) y `CS7036` en `Wallet.Create`

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Application/Wallets/Delete/DeleteWalletCommand.cs
git rm src/Aurora.Coinly.Application/Wallets/Delete/DeleteWalletHandler.cs
```

`src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs` (cambios):

```diff
@@ -62,7 +62,5 @@
     Guid WalletId,
     string Name,
     string CurrencyCode,
-    decimal AvailableAmount,
-    decimal SavingsAmount,
-    decimal TotalAmount,
+    decimal Balance,
     string Color);
```

`src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs` (cambios):

```diff
@@ -77,11 +77,11 @@
 
         List<Wallet> wallets = await dbContext
             .Wallets
-            .Where(x => x.UserId == userContext.UserId && !x.IsDeleted)
+            .Where(x => x.UserId == userContext.UserId && !x.IsArchived)
             .AsNoTracking()
             .ToListAsync(cancellationToken);
 
-        return wallets.Sum(x => x.TotalAmount.Amount);
+        return wallets.Sum(x => x.Balance.Amount);
     }
 
     private async Task<MonthlySummary> GetMonthlySummary(DateOnly date, CancellationToken cancellationToken)
@@ -289,15 +289,13 @@
         return await dbContext
             .Wallets
             .AsNoTracking()
-            .Where(x => x.UserId == userContext.UserId && !x.IsDeleted)
+            .Where(x => x.UserId == userContext.UserId && !x.IsArchived)
             .OrderBy(x => x.Name)
             .Select(x => new DashboardWalletModel(
                 x.Id,
                 x.Name,
-                x.TotalAmount.Currency.Code,
-                x.AvailableAmount.Amount,
-                x.SavingsAmount.Amount,
-                x.TotalAmount.Amount,
+                x.Balance.Currency.Code,
+                x.Balance.Amount,
                 x.Color.Value))
             .ToListAsync(cancellationToken);
     }
```

`src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdHandler.cs` (cambios):

```diff
@@ -40,5 +40,5 @@
             wallet.Name,
             wallet.Type,
             wallet.Color,
-            wallet.AvailableAmount.Currency.Code);
+            wallet.Balance.Currency.Code);
 }
```

`src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs` (cambios):

```diff
@@ -46,5 +46,5 @@
             wallet.Name,
             wallet.Type,
             wallet.Color,
-            wallet.AvailableAmount.Currency.Code);
+            wallet.Balance.Currency.Code);
 }
```

`src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Wallets.Archive;

public sealed record ArchiveWalletCommand(Guid Id) : ICommand;
```

`src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Wallets.Archive;

internal sealed class ArchiveWalletHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ArchiveWalletCommand>
{
    public async Task<Result> Handle(
        ArchiveWalletCommand command,
        CancellationToken cancellationToken)
    {
        // Get wallet with its methods: an active one prevents archiving it
        Wallet? wallet = await dbContext
            .Wallets
            .Include(x => x.Methods)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail(WalletErrors.NotFound);
        }

        // Archive wallet
        Result<Wallet> result = wallet.Archive(dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/Wallets/Create/CreateWalletCommand.cs` (cambios):

```diff
@@ -1,11 +1,13 @@
-namespace Aurora.Coinly.Application.Wallets.Create;
+namespace Aurora.Coinly.Application.Wallets.Create;
 
 public sealed record CreateWalletCommand(
     string Name,
     string CurrencyCode,
     decimal Amount,
-    WalletType Type,
+    WalletType? Type,
+    SavingsPurpose? Purpose,
     bool AllowNegative,
+    string Icon,
     string Color,
     string? Notes,
     DateOnly OpenedOn) : ICommand<Guid>;
```

`src/Aurora.Coinly.Application/Wallets/Create/CreateWalletHandler.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.Create;

internal sealed class CreateWalletHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateWalletCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateWalletCommand command,
        CancellationToken cancellationToken)
    {
        Result<Icon> icon = Icon.Create(command.Icon);
        if (!icon.IsSuccessful)
        {
            return Result.Fail<Guid>(icon.Error);
        }

        Result<Color> color = Color.Create(command.Color);
        if (!color.IsSuccessful)
        {
            return Result.Fail<Guid>(color.Error);
        }

        // Create wallet
        Result<Wallet> result = Wallet.Create(
            userContext.UserId,
            command.Name,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            command.Type!.Value,
            command.Purpose,
            command.AllowNegative,
            icon.Value,
            color.Value,
            command.Notes,
            command.OpenedOn,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        dbContext.Wallets.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
```

`src/Aurora.Coinly.Application/Wallets/Create/CreateWalletValidator.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.Create;

internal sealed class CreateWalletValidator : AbstractValidator<CreateWalletCommand>
{
    public CreateWalletValidator()
    {
        RuleFor(x => x.Name).MustBeValidName(Wallet.MaxNameLength);

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBeNonNegativeAmount();

        RuleFor(x => x.Type)
            .NotNull()
            .IsInEnum();

        RuleFor(x => x.Purpose).IsInEnum();

        RuleFor(x => x.Icon).MustBeValidIcon();

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Wallet.MaxNotesLength);
    }
}
```

`src/Aurora.Coinly.Application/Wallets/GetById/GetWalletByIdHandler.cs` (cambios):

```diff
@@ -20,6 +20,6 @@
         }
 
         // Return wallet model
-        return wallet.ToModel();
+        return wallet.ToModel([]);
     }
 }
```

`src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryHandler.cs` (cambios):

```diff
@@ -35,9 +35,7 @@
             .ThenBy(x => x.CreatedOnUtc)
             .ToListAsync(cancellationToken);
 
-        wallet.SetOperations(operations);
-
         // Return wallet model
-        return wallet.ToModel();
+        return wallet.ToModel(operations);
     }
 }
```

`src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListHandler.cs` (cambios):

```diff
@@ -16,14 +16,14 @@
             .AsNoTracking()
             .AsQueryable();
 
-        if (!request.ShowDeleted)
+        if (!request.ShowArchived)
         {
-            query = query.Where(x => !x.IsDeleted);
+            query = query.Where(x => !x.IsArchived);
         }
 
         List<Wallet> wallets = await query.OrderBy(x => x.Name).ToListAsync(cancellationToken);
 
         // Return wallet models
-        return wallets.Select(x => x.ToModel()).ToList();
+        return wallets.Select(x => x.ToModel([])).ToList();
     }
 }
```

`src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListQuery.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.GetList;

public sealed record GetWalletListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<WalletModel>>;
```

`src/Aurora.Coinly.Application/Wallets/Reactivate/ReactivateWalletCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Wallets.Reactivate;

public sealed record ReactivateWalletCommand(Guid Id) : ICommand;
```

`src/Aurora.Coinly.Application/Wallets/Reactivate/ReactivateWalletHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Wallets.Reactivate;

internal sealed class ReactivateWalletHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ReactivateWalletCommand>
{
    public async Task<Result> Handle(
        ReactivateWalletCommand command,
        CancellationToken cancellationToken)
    {
        // Get wallet
        Wallet? wallet = await dbContext
            .Wallets
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail(WalletErrors.NotFound);
        }

        // Reactivate wallet
        Result<Wallet> result = wallet.Reactivate(dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsCommand.cs` (cambios):

```diff
@@ -1,7 +1,7 @@
-namespace Aurora.Coinly.Application.Wallets.Transfer;
+namespace Aurora.Coinly.Application.Wallets.Transfer;
 
 public sealed record TransferBetweenWalletsCommand(
     Guid SourceWalletId,
     Guid DestinationWalletId,
     decimal Amount,
-    DateOnly TransferedOn) : ICommand;
+    DateOnly TransferredOn) : ICommand;
```

`src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsHandler.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.Transfer;

internal sealed class TransferBetweenWalletsHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<TransferBetweenWalletsCommand>
{
    public async Task<Result> Handle(
        TransferBetweenWalletsCommand command,
        CancellationToken cancellationToken)
    {
        // Get source wallet
        Wallet? sourceWallet = await dbContext
            .Wallets
            .SingleOrDefaultAsync(x => x.Id == command.SourceWalletId && x.UserId == userContext.UserId, cancellationToken);

        if (sourceWallet is null)
        {
            return Result.Fail(WalletErrors.NotFound);
        }

        // Get destination wallet
        Wallet? destinationWallet = await dbContext
            .Wallets
            .SingleOrDefaultAsync(x => x.Id == command.DestinationWalletId && x.UserId == userContext.UserId, cancellationToken);

        if (destinationWallet is null)
        {
            return Result.Fail(WalletErrors.NotFound);
        }

        // Transfer the money
        Result<Wallet> result = sourceWallet.TransferTo(
            destinationWallet,
            new Money(command.Amount, sourceWallet.Balance.Currency),
            command.TransferredOn,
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

`src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletCommand.cs` (cambios):

```diff
@@ -1,8 +1,10 @@
-namespace Aurora.Coinly.Application.Wallets.Update;
+namespace Aurora.Coinly.Application.Wallets.Update;
 
 public sealed record UpdateWalletCommand(
     Guid Id,
     string Name,
+    SavingsPurpose? Purpose,
     bool AllowNegative,
+    string Icon,
     string Color,
     string? Notes) : ICommand;
```

`src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletHandler.cs` (cambios):

```diff
@@ -1,4 +1,4 @@
-namespace Aurora.Coinly.Application.Wallets.Update;
+namespace Aurora.Coinly.Application.Wallets.Update;
 
 internal sealed class UpdateWalletHandler(
     ICoinlyDbContext dbContext,
@@ -6,31 +6,39 @@
     IDateTimeService dateTimeService) : ICommandHandler<UpdateWalletCommand>
 {
     public async Task<Result> Handle(
-        UpdateWalletCommand request,
+        UpdateWalletCommand command,
         CancellationToken cancellationToken)
     {
         // Get wallet
         Wallet? wallet = await dbContext
             .Wallets
-            .SingleOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);
+            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);
 
         if (wallet is null)
         {
             return Result.Fail(WalletErrors.NotFound);
         }
 
-        Result<Color> color = Color.Create(request.Color);
+        Result<Icon> icon = Icon.Create(command.Icon);
+        if (!icon.IsSuccessful)
+        {
+            return Result.Fail(icon.Error);
+        }
+
+        Result<Color> color = Color.Create(command.Color);
         if (!color.IsSuccessful)
         {
             return Result.Fail(color.Error);
         }
 
         // Update wallet
-        var result = wallet.Update(
-            request.Name,
-            request.AllowNegative,
+        Result<Wallet> result = wallet.Update(
+            command.Name,
+            command.Purpose,
+            command.AllowNegative,
+            icon.Value,
             color.Value,
-            request.Notes,
+            command.Notes,
             dateTimeService.UtcNow);
 
         if (!result.IsSuccessful)
```

`src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletValidator.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.Update;

internal sealed class UpdateWalletValidator : AbstractValidator<UpdateWalletCommand>
{
    public UpdateWalletValidator()
    {
        RuleFor(x => x.Name).MustBeValidName(Wallet.MaxNameLength);

        RuleFor(x => x.Purpose).IsInEnum();

        RuleFor(x => x.Icon).MustBeValidIcon();

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Wallet.MaxNotesLength);
    }
}
```

`src/Aurora.Coinly.Application/Wallets/WalletModel.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets;

public sealed record WalletModel(
    Guid WalletId,
    string Name,
    string CurrencyCode,
    decimal Balance,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    bool AllowNegative,
    string Color,
    bool CanArchive,
    bool IsArchived,
    string? Notes,
    DateOnly OpenedOn,
    DateOnly LastOperationOn,
    List<WalletTransactionModel> Transactions);

internal static class WalletModelExtensions
{
    internal static WalletModel ToModel(this Wallet wallet, IEnumerable<WalletHistory> operations) => new(
        wallet.Id,
        wallet.Name,
        wallet.Balance.Currency.Code,
        wallet.Balance.Amount,
        wallet.Type,
        wallet.AllowNegative,
        wallet.Color,
        wallet.CanBeArchived(),
        wallet.IsArchived,
        wallet.Notes,
        wallet.OpenedOn,
        wallet.LastOperationOn,
        [.. operations.Select(x => x.ToModel()).OrderBy(x => x.Date)]);
}
```

`src/Aurora.Coinly.Application/Wallets/WalletTransactionModel.cs` (cambios):

```diff
@@ -6,8 +6,6 @@
     WalletHistoryType Type,
     string Description,
     decimal Amount,
-    decimal AvailableBalance,
-    decimal SavingsBalance,
     DateOnly Date);
 
 internal static class WalletTransactionModelExtensions
@@ -16,8 +14,6 @@
         walletHistory.Id,
         walletHistory.Type,
         walletHistory.Description,
-        walletHistory.IsIncrement ? walletHistory.Amount.Amount : -walletHistory.Amount.Amount,
-        walletHistory.AvailableBalance.Amount,
-        walletHistory.SavingsBalance.Amount,
+        walletHistory.Amount.Amount,
         walletHistory.Date);
 }
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 106 tests, 0 fallos

- [x] Commit: `Create, edit, archive and reactivate wallets by type` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs
git add src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs
git add src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdHandler.cs
git add src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs
git add src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletCommand.cs
git add src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletHandler.cs
git add src/Aurora.Coinly.Application/Wallets/Create/CreateWalletCommand.cs
git add src/Aurora.Coinly.Application/Wallets/Create/CreateWalletHandler.cs
git add src/Aurora.Coinly.Application/Wallets/Create/CreateWalletValidator.cs
git add src/Aurora.Coinly.Application/Wallets/GetById/GetWalletByIdHandler.cs
git add src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryHandler.cs
git add src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListHandler.cs
git add src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListQuery.cs
git add src/Aurora.Coinly.Application/Wallets/Reactivate/ReactivateWalletCommand.cs
git add src/Aurora.Coinly.Application/Wallets/Reactivate/ReactivateWalletHandler.cs
git add src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsCommand.cs
git add src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsHandler.cs
git add src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletCommand.cs
git add src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletHandler.cs
git add src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletValidator.cs
git add src/Aurora.Coinly.Application/Wallets/WalletModel.cs
git add src/Aurora.Coinly.Application/Wallets/WalletTransactionModel.cs
git add test/Aurora.Coinly.Application.UnitTests/Methods/PaymentMethodCommandData.cs
git add test/Aurora.Coinly.Application.UnitTests/Methods/Reactivate/ReactivatePaymentMethodHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Transactions/Process/ProcessTransactionPaymentHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/Archive/ArchiveWalletHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/Create/CreateWalletHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/Create/CreateWalletValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/Reactivate/ReactivateWalletHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/Update/UpdateWalletHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/WalletCommandData.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Create, edit, archive and reactivate wallets by type"
```

### Tarea 9: validar transferencias y ajustar el saldo en Application

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Abstractions/Validations/MoneyRuleExtensions.cs`
- Crear: `src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsValidator.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/AdjustBalance/AdjustWalletBalanceHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/AdjustBalance/AdjustWalletBalanceValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/Transfer/TransferBetweenWalletsHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/Transfer/TransferBetweenWalletsValidatorTests.cs`

`Today` es UTC, así que el ajuste acepta hoy y ayer: en Ecuador, el día local puede ir uno por detrás. Las fechas se comparan con lambdas (`_ => dateTimeService.Today`) para evaluarlas en cada llamada.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Wallets/AdjustBalance/AdjustWalletBalanceHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.AdjustBalance;

namespace Aurora.Coinly.Application.UnitTests.Wallets.AdjustBalance;

public sealed class AdjustWalletBalanceHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly AdjustWalletBalanceHandler _handler;

    public AdjustWalletBalanceHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _handler = new AdjustWalletBalanceHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_AdjustBalance_When_WalletIsOwn()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetDailyWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, 85m), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Amount.Should().Be(85m);
        wallet.Operations.Should().Contain(x =>
            x.Type == WalletHistoryType.Adjustment &&
            x.Amount.Amount == -15m &&
            x.Date == WalletCommandData.Today &&
            x.Description == "Gastos menores sin registrar");
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_BalanceIsTheSame()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetDailyWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, 100m), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.BalanceUnchanged);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetDailyWallet(WalletCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, 85m), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        wallet.Balance.Amount.Should().Be(100m);
    }

    private static AdjustWalletBalanceCommand GetCommand(Guid id, decimal balance) =>
        new(id, balance, WalletCommandData.Today, "Gastos menores sin registrar");
}
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/AdjustBalance/AdjustWalletBalanceValidatorTests.cs` (nuevo):

```csharp
using System.Globalization;
using Aurora.Coinly.Application.Wallets.AdjustBalance;

namespace Aurora.Coinly.Application.UnitTests.Wallets.AdjustBalance;

public sealed class AdjustWalletBalanceValidatorTests
{
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly AdjustWalletBalanceValidator _validator;

    public AdjustWalletBalanceValidatorTests()
    {
        _dateTimeService.Today.Returns(WalletCommandData.Today);
        _validator = new AdjustWalletBalanceValidator(_dateTimeService);
    }

    [Theory]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Should_AcceptOnlyTodayOrYesterday_When_ValidatingAdjustedOn(int daysFromToday, bool isValid)
    {
        // Arrange
        var command = new AdjustWalletBalanceCommand(
            Guid.NewGuid(),
            85m,
            WalletCommandData.Today.AddDays(daysFromToday),
            null);

        // Act & Assert
        _validator.Validate(command).IsValid.Should().Be(isValid);
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("-50.25", true)]
    [InlineData("9999999.99", true)]
    [InlineData("-9999999.99", true)]
    [InlineData("10000000", false)]
    [InlineData("-10000000", false)]
    [InlineData("85.123", false)]
    public void Should_AcceptSignedAmounts_When_TheyFitTheColumn(string balance, bool isValid)
    {
        // Arrange
        var command = new AdjustWalletBalanceCommand(
            Guid.NewGuid(),
            decimal.Parse(balance, CultureInfo.InvariantCulture),
            WalletCommandData.Today,
            null);

        // Act & Assert
        _validator.Validate(command).IsValid.Should().Be(isValid);
    }

    [Theory]
    [InlineData(WalletHistory.MaxDescriptionLength, true)]
    [InlineData(WalletHistory.MaxDescriptionLength + 1, false)]
    public void Should_LimitTheNotes_When_TheyAreTooLong(int length, bool isValid)
    {
        // Arrange
        var command = new AdjustWalletBalanceCommand(
            Guid.NewGuid(),
            85m,
            WalletCommandData.Today,
            new string('a', length));

        // Act & Assert
        _validator.Validate(command).IsValid.Should().Be(isValid);
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/Transfer/TransferBetweenWalletsHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.Transfer;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Transfer;

public sealed class TransferBetweenWalletsHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly TransferBetweenWalletsHandler _handler;

    public TransferBetweenWalletsHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _handler = new TransferBetweenWalletsHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_MoveMoneyInOneSave_When_WalletsAreOwn()
    {
        // Arrange
        Wallet source = WalletCommandData.GetDailyWallet(WalletCommandData.UserId, 500m);
        Wallet destination = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, source, destination);

        // Act
        Result result = await _handler.Handle(GetCommand(source, destination), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        source.Balance.Amount.Should().Be(300m);
        destination.Balance.Amount.Should().Be(300m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_FundsAreInsufficient()
    {
        // Arrange
        Wallet source = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        Wallet destination = WalletCommandData.GetDailyWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, source, destination);

        // Act
        Result result = await _handler.Handle(GetCommand(source, destination), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.InsufficientFunds);
        destination.Balance.Amount.Should().Be(100m);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Should_ReturnNotFoundError_When_OneWalletBelongsToOtherUser(bool sourceIsOwn)
    {
        // Arrange
        Wallet source = WalletCommandData.GetDailyWallet(
            sourceIsOwn ? WalletCommandData.UserId : WalletCommandData.OtherUserId,
            500m);
        Wallet destination = WalletCommandData.GetSavingsWallet(
            sourceIsOwn ? WalletCommandData.OtherUserId : WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, source, destination);

        // Act
        Result result = await _handler.Handle(GetCommand(source, destination), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        source.Balance.Amount.Should().Be(500m);
        destination.Balance.Amount.Should().Be(100m);
    }

    private static TransferBetweenWalletsCommand GetCommand(Wallet source, Wallet destination) =>
        new(source.Id, destination.Id, 200m, WalletCommandData.Today);
}
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/Transfer/TransferBetweenWalletsValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.Transfer;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Transfer;

public sealed class TransferBetweenWalletsValidatorTests
{
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly TransferBetweenWalletsValidator _validator;

    public TransferBetweenWalletsValidatorTests()
    {
        _dateTimeService.Today.Returns(WalletCommandData.Today);
        _validator = new TransferBetweenWalletsValidator(_dateTimeService);
    }

    [Theory]
    [InlineData(-30, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Should_RejectOnlyFutureDates_When_ValidatingTransferredOn(int daysFromToday, bool isValid)
    {
        // Arrange
        TransferBetweenWalletsCommand command = GetCommand(200m, WalletCommandData.Today.AddDays(daysFromToday));

        // Act & Assert
        _validator.Validate(command).IsValid.Should().Be(isValid);
    }

    [Fact]
    public void Should_BeInvalid_When_DateIsMissing()
    {
        // Act & Assert
        _validator.Validate(GetCommand(200m, default)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Should_BeInvalid_When_AmountIsNotPositive(int amount)
    {
        // Act & Assert
        _validator.Validate(GetCommand(amount, WalletCommandData.Today)).IsValid.Should().BeFalse();
    }

    private static TransferBetweenWalletsCommand GetCommand(decimal amount, DateOnly transferredOn) =>
        new(Guid.NewGuid(), Guid.NewGuid(), amount, transferredOn);
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → errores de compilación `CS0234` (`Wallets.AdjustBalance`) y `CS0246` (`AdjustWalletBalanceCommand`, `AdjustWalletBalanceHandler`, `AdjustWalletBalanceValidator`)

- [x] Implementar

`src/Aurora.Coinly.Application/Abstractions/Validations/MoneyRuleExtensions.cs` (cambios):

```diff
@@ -11,4 +11,7 @@
         ruleBuilder
             .GreaterThan(0)
             .PrecisionScale(Money.Precision, Money.Scale, true);
+
+    internal static IRuleBuilderOptions<T, decimal> MustBeValidSignedAmount<T>(this IRuleBuilder<T, decimal> ruleBuilder) =>
+        ruleBuilder.PrecisionScale(Money.Precision, Money.Scale, true);
 }
```

`src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Wallets.AdjustBalance;

public sealed record AdjustWalletBalanceCommand(
    Guid Id,
    decimal Balance,
    DateOnly AdjustedOn,
    string? Notes) : ICommand;
```

`src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Wallets.AdjustBalance;

internal sealed class AdjustWalletBalanceHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<AdjustWalletBalanceCommand>
{
    public async Task<Result> Handle(
        AdjustWalletBalanceCommand command,
        CancellationToken cancellationToken)
    {
        // Get wallet
        Wallet? wallet = await dbContext
            .Wallets
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail(WalletErrors.NotFound);
        }

        // Adjust balance
        Result<Wallet> result = wallet.AdjustBalance(
            new Money(command.Balance, wallet.Balance.Currency),
            command.Notes,
            command.AdjustedOn,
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

`src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Wallets.AdjustBalance;

internal sealed class AdjustWalletBalanceValidator : AbstractValidator<AdjustWalletBalanceCommand>
{
    public AdjustWalletBalanceValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Balance).MustBeValidSignedAmount();

        // Today is in UTC, so the person's local day can still be yesterday
        RuleFor(x => x.AdjustedOn)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today);

        RuleFor(x => x.Notes).MaximumLength(WalletHistory.MaxDescriptionLength);
    }
}
```

`src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsValidator.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.Transfer;

internal sealed class TransferBetweenWalletsValidator : AbstractValidator<TransferBetweenWalletsCommand>
{
    public TransferBetweenWalletsValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.SourceWalletId).NotEmpty();

        RuleFor(x => x.DestinationWalletId).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.TransferredOn)
            .NotEmpty()
            .LessThanOrEqualTo(_ => dateTimeService.Today)
            .WithMessage("'{PropertyName}' must be today or in the past.");
    }
}
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 132 tests, 0 fallos

- [x] Commit: `Validate transfers and adjust wallet balances` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Abstractions/Validations/MoneyRuleExtensions.cs
git add src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceCommand.cs
git add src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceHandler.cs
git add src/Aurora.Coinly.Application/Wallets/AdjustBalance/AdjustWalletBalanceValidator.cs
git add src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsValidator.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/AdjustBalance/AdjustWalletBalanceHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/AdjustBalance/AdjustWalletBalanceValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/Transfer/TransferBetweenWalletsHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/Transfer/TransferBetweenWalletsValidatorTests.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Validate transfers and adjust wallet balances"
```

### Tarea 10: una respuesta propia por consulta de wallets

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Wallets/GetById/GetWalletByIdHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/GetById/GetWalletByIdQuery.cs`
- Crear: `src/Aurora.Coinly.Application/Wallets/GetById/WalletResponse.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryQuery.cs`
- Crear: `src/Aurora.Coinly.Application/Wallets/GetHistory/WalletOperationResponse.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListQuery.cs`
- Crear: `src/Aurora.Coinly.Application/Wallets/GetList/WalletSummaryResponse.cs`
- Borrar: `src/Aurora.Coinly.Application/Wallets/WalletModel.cs`
- Borrar: `src/Aurora.Coinly.Application/Wallets/WalletTransactionModel.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/GetById/GetWalletByIdHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/GetHistory/GetWalletHistoryHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Wallets/GetList/GetWalletListHandlerTests.cs`

El historial comprueba primero que el wallet es de la persona y luego proyecta en SQL solo las columnas que muestra (COI-10.4, COI-10.5). El nombre del otro wallet se lee en cada consulta, así que es siempre el actual.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Wallets/GetById/GetWalletByIdHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.GetById;

namespace Aurora.Coinly.Application.UnitTests.Wallets.GetById;

public sealed class GetWalletByIdHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetWalletByIdHandler _handler;

    public GetWalletByIdHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _handler = new GetWalletByIdHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnWallet_When_WalletIsArchived()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId, 0m);
        wallet.Archive(WalletCommandData.UtcNow);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<WalletResponse> result = await _handler.Handle(new GetWalletByIdQuery(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.WalletId.Should().Be(wallet.Id);
        result.Value.Type.Should().Be(WalletType.Savings);
        result.Value.Purpose.Should().Be(SavingsPurpose.EmergencyFund);
        result.Value.Icon.Should().Be(WalletCommandData.IconValue);
        result.Value.IsArchived.Should().BeTrue();
        result.Value.CanArchive.Should().BeFalse();
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetDailyWallet(WalletCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<WalletResponse> result = await _handler.Handle(new GetWalletByIdQuery(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/GetHistory/GetWalletHistoryHandlerTests.cs` (nuevo):

```csharp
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
        _dbContext.Seed(c => c.Wallets, wallets);
        _dbContext.Seed(c => c.WalletHistories, wallets.SelectMany(x => x.Operations));
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/GetList/GetWalletListHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.GetList;

namespace Aurora.Coinly.Application.UnitTests.Wallets.GetList;

public sealed class GetWalletListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetWalletListHandler _handler;

    public GetWalletListHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _handler = new GetWalletListHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_HideArchivedWallets_When_ArchivedAreNotRequested()
    {
        // Arrange
        SeedWallets();

        // Act
        Result<IReadOnlyCollection<WalletSummaryResponse>> result = await _handler.Handle(new GetWalletListQuery(false), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Select(x => x.Name).Should().Equal("Banco", "Emergencia");

        WalletSummaryResponse savings = result.Value.Last();
        savings.Type.Should().Be(WalletType.Savings);
        savings.Purpose.Should().Be(SavingsPurpose.EmergencyFund);
        savings.Balance.Should().Be(100m);
        savings.CanArchive.Should().BeFalse();
    }

    [Fact]
    public async Task Should_ReturnArchivedWallets_When_ArchivedAreRequested()
    {
        // Arrange
        SeedWallets();

        // Act
        Result<IReadOnlyCollection<WalletSummaryResponse>> result = await _handler.Handle(new GetWalletListQuery(true), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Select(x => (x.Name, x.IsArchived)).Should().Equal(
            ("Banco", false),
            ("Emergencia", false),
            ("Viaje", true));
    }

    // Two active wallets, an archived one, and one that belongs to another person
    private void SeedWallets()
    {
        Wallet trip = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId, 0m, "Viaje");
        trip.Archive(WalletCommandData.UtcNow);

        _dbContext.Seed(
            c => c.Wallets,
            trip,
            WalletCommandData.GetSavingsWallet(WalletCommandData.UserId),
            WalletCommandData.GetDailyWallet(WalletCommandData.UserId),
            WalletCommandData.GetDailyWallet(WalletCommandData.OtherUserId, name: "Ajeno"));
    }
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → errores de compilación `CS0246` (`WalletResponse`, `WalletSummaryResponse`, `WalletOperationResponse`)

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Application/Wallets/WalletModel.cs
git rm src/Aurora.Coinly.Application/Wallets/WalletTransactionModel.cs
```

`src/Aurora.Coinly.Application/Wallets/GetById/GetWalletByIdHandler.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.GetById;

internal sealed class GetWalletByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetWalletByIdQuery, WalletResponse>
{
    public async Task<Result<WalletResponse>> Handle(
        GetWalletByIdQuery query,
        CancellationToken cancellationToken)
    {
        // Get wallet with its methods: they decide whether it can be archived
        Wallet? wallet = await dbContext
            .Wallets
            .Include(x => x.Methods)
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail<WalletResponse>(WalletErrors.NotFound);
        }

        // Return wallet response
        return new WalletResponse(
            wallet.Id,
            wallet.Name,
            wallet.Balance.Currency.Code,
            wallet.Balance.Amount,
            wallet.Type,
            wallet.Purpose,
            wallet.AllowNegative,
            wallet.Icon,
            wallet.Color,
            wallet.CanBeArchived(),
            wallet.IsArchived,
            wallet.Notes,
            wallet.OpenedOn,
            wallet.LastOperationOn);
    }
}
```

`src/Aurora.Coinly.Application/Wallets/GetById/GetWalletByIdQuery.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.GetById;

public sealed record GetWalletByIdQuery(Guid Id) : IQuery<WalletResponse>;
```

`src/Aurora.Coinly.Application/Wallets/GetById/WalletResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Wallets.GetById;

public sealed record WalletResponse(
    Guid WalletId,
    string Name,
    string CurrencyCode,
    decimal Balance,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    SavingsPurpose? Purpose,
    bool AllowNegative,
    string Icon,
    string Color,
    bool CanArchive,
    bool IsArchived,
    string? Notes,
    DateOnly OpenedOn,
    DateOnly LastOperationOn);
```

`src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryHandler.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.GetHistory;

internal sealed class GetWalletHistoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetWalletHistoryQuery, IReadOnlyCollection<WalletOperationResponse>>
{
    public async Task<Result<IReadOnlyCollection<WalletOperationResponse>>> Handle(
        GetWalletHistoryQuery query,
        CancellationToken cancellationToken)
    {
        // Check that the wallet belongs to the user
        bool existsWallet = await dbContext
            .Wallets
            .AnyAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        if (!existsWallet)
        {
            return Result.Fail<IReadOnlyCollection<WalletOperationResponse>>(WalletErrors.NotFound);
        }

        Result<DateRange> dateRangeResult = DateRange.Create(query.DateFrom, query.DateTo);
        if (!dateRangeResult.IsSuccessful)
        {
            return Result.Fail<IReadOnlyCollection<WalletOperationResponse>>(dateRangeResult.Error);
        }

        DateRange dateRange = dateRangeResult.Value;

        // Get the operations of the period
        List<WalletOperationResponse> operations = await dbContext
            .WalletHistories
            .AsNoTracking()
            .Where(x => x.WalletId == query.Id && x.Date >= dateRange.Start && x.Date <= dateRange.End)
            .OrderBy(x => x.Date)
            .ThenBy(x => x.CreatedOnUtc)
            .Select(x => new WalletOperationResponse(
                x.Id,
                x.Type,
                x.Description,
                x.Date,
                x.Amount.Amount,
                x.TransactionId,
                x.CounterpartWallet == null
                    ? null
                    : new WalletOperationCounterpartResponse(x.CounterpartWallet.Id, x.CounterpartWallet.Name)))
            .ToListAsync(cancellationToken);

        return operations;
    }
}
```

`src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryQuery.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.GetHistory;

public sealed record GetWalletHistoryQuery(
    Guid Id,
    DateOnly DateFrom,
    DateOnly DateTo) : IQuery<IReadOnlyCollection<WalletOperationResponse>>;
```

`src/Aurora.Coinly.Application/Wallets/GetHistory/WalletOperationResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Wallets.GetHistory;

public sealed record WalletOperationResponse(
    Guid OperationId,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletHistoryType Type,
    string Description,
    DateOnly Date,
    decimal Amount,
    Guid? TransactionId,
    WalletOperationCounterpartResponse? CounterpartWallet);

public sealed record WalletOperationCounterpartResponse(
    Guid WalletId,
    string Name);
```

`src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListHandler.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.GetList;

internal sealed class GetWalletListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetWalletListQuery, IReadOnlyCollection<WalletSummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<WalletSummaryResponse>>> Handle(
        GetWalletListQuery query,
        CancellationToken cancellationToken)
    {
        // Get wallets with their methods: they decide whether each one can be archived
        IQueryable<Wallet> walletsQuery = dbContext
            .Wallets
            .Include(x => x.Methods)
            .Where(x => x.UserId == userContext.UserId)
            .AsNoTracking();

        if (!query.ShowArchived)
        {
            walletsQuery = walletsQuery.Where(x => !x.IsArchived);
        }

        List<Wallet> wallets = await walletsQuery
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        // Return wallet summaries
        return wallets.Select(ToResponse).ToList();
    }

    private static WalletSummaryResponse ToResponse(Wallet wallet) => new(
        wallet.Id,
        wallet.Name,
        wallet.Balance.Currency.Code,
        wallet.Balance.Amount,
        wallet.Type,
        wallet.Purpose,
        wallet.AllowNegative,
        wallet.Icon,
        wallet.Color,
        wallet.CanBeArchived(),
        wallet.IsArchived,
        wallet.Notes,
        wallet.OpenedOn,
        wallet.LastOperationOn);
}
```

`src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListQuery.cs` (completo):

```csharp
namespace Aurora.Coinly.Application.Wallets.GetList;

public sealed record GetWalletListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<WalletSummaryResponse>>;
```

`src/Aurora.Coinly.Application/Wallets/GetList/WalletSummaryResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Wallets.GetList;

public sealed record WalletSummaryResponse(
    Guid WalletId,
    string Name,
    string CurrencyCode,
    decimal Balance,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    WalletType Type,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    SavingsPurpose? Purpose,
    bool AllowNegative,
    string Icon,
    string Color,
    bool CanArchive,
    bool IsArchived,
    string? Notes,
    DateOnly OpenedOn,
    DateOnly LastOperationOn);
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 139 tests, 0 fallos

- [x] Commit: `Give each wallet query its own response` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Application/Wallets/GetById/GetWalletByIdHandler.cs
git add src/Aurora.Coinly.Application/Wallets/GetById/GetWalletByIdQuery.cs
git add src/Aurora.Coinly.Application/Wallets/GetById/WalletResponse.cs
git add src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryHandler.cs
git add src/Aurora.Coinly.Application/Wallets/GetHistory/GetWalletHistoryQuery.cs
git add src/Aurora.Coinly.Application/Wallets/GetHistory/WalletOperationResponse.cs
git add src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListHandler.cs
git add src/Aurora.Coinly.Application/Wallets/GetList/GetWalletListQuery.cs
git add src/Aurora.Coinly.Application/Wallets/GetList/WalletSummaryResponse.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/GetById/GetWalletByIdHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/GetHistory/GetWalletHistoryHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/GetList/GetWalletListHandlerTests.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Give each wallet query its own response"
```

### Tarea 11: mostrar el icono y el tipo donde aparece un wallet

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs`
- Modificar: `src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/GetById/PaymentMethodResponse.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Methods/GetList/PaymentMethodSummaryResponse.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Transactions/TransactionModel.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Methods/GetById/GetPaymentMethodByIdHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Methods/GetList/GetPaymentMethodListHandlerTests.cs`

Dashboard, métodos de pago y transacciones. En las proyecciones de EF se usa `x.Wallet.Icon.Value`: EF no traduce la conversión implícita a `string`.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs` (cambios):

```diff
@@ -1,6 +1,7 @@
 using Aurora.Coinly.Application.Dashboard;
 using Aurora.Coinly.Application.Dashboard.GetSummary;
 using Aurora.Coinly.Application.UnitTests.Categories;
+using Aurora.Coinly.Application.UnitTests.Wallets;
 
 namespace Aurora.Coinly.Application.UnitTests.Dashboard.GetSummary;
 
@@ -11,6 +12,7 @@
     private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
     private readonly List<Transaction> _transactions = [];
     private readonly List<Subcategory> _subcategories = [];
+    private readonly List<Wallet> _wallets = [];
     private readonly GetDashboardSummaryHandler _handler;
 
     public GetDashboardSummaryHandlerTests()
@@ -132,13 +134,34 @@
         expense.Amount.Should().Be(10m);
     }
 
+    [Fact]
+    public async Task Should_ShowSingleBalancePerWallet_When_ThereAreArchivedWallets()
+    {
+        // Arrange
+        Wallet archived = WalletCommandData.GetSavingsWallet(CategoryCommandData.UserId, 0m, "Viaje");
+        archived.Archive(CategoryCommandData.UtcNow);
+        _wallets.Add(archived);
+        _wallets.Add(WalletCommandData.GetDailyWallet(CategoryCommandData.UserId, 500m));
+        _wallets.Add(WalletCommandData.GetSavingsWallet(CategoryCommandData.UserId, 200m));
+
+        // Act
+        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        result.Value.TotalBalance.Should().Be(700m);
+        result.Value.Wallets.Select(x => (x.Name, x.Balance, x.Type, x.Icon)).Should().Equal(
+            ("Banco", 500m, WalletType.Daily, WalletCommandData.IconValue),
+            ("Emergencia", 200m, WalletType.Savings, WalletCommandData.IconValue));
+    }
+
     private ICoinlyDbContext CreateDbContext()
     {
         ICoinlyDbContext dbContext = Substitute.For<ICoinlyDbContext>();
         dbContext.Seed(c => c.Transactions, _transactions);
         dbContext.Seed(c => c.Subcategories, _subcategories);
         dbContext.Seed(c => c.MonthlySummaries);
-        dbContext.Seed(c => c.Wallets);
+        dbContext.Seed(c => c.Wallets, _wallets);
 
         return dbContext;
     }
```

`test/Aurora.Coinly.Application.UnitTests/Methods/GetById/GetPaymentMethodByIdHandlerTests.cs` (cambios):

```diff
@@ -30,6 +30,7 @@
         result.Value.Type.Should().Be(PaymentMethodType.Immediate);
         result.Value.Wallet!.WalletId.Should().Be(wallet.Id);
         result.Value.Wallet.CurrencyCode.Should().Be("USD");
+        result.Value.Wallet.Icon.Should().Be("landmark");
         result.Value.StatementCutoffDay.Should().BeNull();
     }
 
```

`test/Aurora.Coinly.Application.UnitTests/Methods/GetList/GetPaymentMethodListHandlerTests.cs` (cambios):

```diff
@@ -29,6 +29,7 @@
         debit.Name.Should().Be("Débito");
         debit.Type.Should().Be(PaymentMethodType.Immediate);
         debit.Wallet!.Name.Should().Be("Banco");
+        debit.Wallet.Icon.Should().Be("landmark");
     }
 
     [Fact]
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → errores de compilación `CS1061` (`Icon` en `PaymentMethodWalletResponse`, `PaymentMethodWalletSummaryResponse` y `DashboardWalletModel`, y `Type` en `DashboardWalletModel`)

- [x] Implementar

`src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs` (cambios):

```diff
@@ -63,4 +63,7 @@
     string Name,
     string CurrencyCode,
     decimal Balance,
+    [property: JsonConverter(typeof(JsonStringEnumConverter))]
+    WalletType Type,
+    string Icon,
     string Color);
```

`src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs` (cambios):

```diff
@@ -296,6 +296,8 @@
                 x.Name,
                 x.Balance.Currency.Code,
                 x.Balance.Amount,
+                x.Type,
+                x.Icon.Value,
                 x.Color.Value))
             .ToListAsync(cancellationToken);
     }
```

`src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdHandler.cs` (cambios):

```diff
@@ -39,6 +39,7 @@
             wallet.Id,
             wallet.Name,
             wallet.Type,
+            wallet.Icon,
             wallet.Color,
             wallet.Balance.Currency.Code);
 }
```

`src/Aurora.Coinly.Application/Methods/GetById/PaymentMethodResponse.cs` (cambios):

```diff
@@ -17,5 +17,6 @@
     string Name,
     [property: JsonConverter(typeof(JsonStringEnumConverter))]
     WalletType Type,
+    string Icon,
     string Color,
     string CurrencyCode);
```

`src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs` (cambios):

```diff
@@ -45,6 +45,7 @@
             wallet.Id,
             wallet.Name,
             wallet.Type,
+            wallet.Icon,
             wallet.Color,
             wallet.Balance.Currency.Code);
 }
```

`src/Aurora.Coinly.Application/Methods/GetList/PaymentMethodSummaryResponse.cs` (cambios):

```diff
@@ -17,5 +17,6 @@
     string Name,
     [property: JsonConverter(typeof(JsonStringEnumConverter))]
     WalletType Type,
+    string Icon,
     string Color,
     string CurrencyCode);
```

`src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs` (cambios):

```diff
@@ -50,6 +50,7 @@
                         x.Wallet.Id,
                         x.Wallet.Name,
                         x.Wallet.Type,
+                        x.Wallet.Icon.Value,
                         x.Wallet.Color.Value),
                 x.Notes,
                 x.IsRecurring,
```

`src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs` (cambios):

```diff
@@ -84,6 +84,7 @@
                         x.Wallet.Id,
                         x.Wallet.Name,
                         x.Wallet.Type,
+                        x.Wallet.Icon.Value,
                         x.Wallet.Color.Value),
                 x.Notes,
                 x.IsRecurring,
```

`src/Aurora.Coinly.Application/Transactions/TransactionModel.cs` (cambios):

```diff
@@ -44,4 +44,5 @@
     string Name,
     [property: JsonConverter(typeof(JsonStringEnumConverter))]
     WalletType Type,
+    string Icon,
     string Color);
```

- [x] Ver pasar los tests: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 140 tests, 0 fallos

- [x] Commit: `Show the wallet icon and type wherever a wallet appears` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs
git add src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs
git add src/Aurora.Coinly.Application/Methods/GetById/GetPaymentMethodByIdHandler.cs
git add src/Aurora.Coinly.Application/Methods/GetById/PaymentMethodResponse.cs
git add src/Aurora.Coinly.Application/Methods/GetList/GetPaymentMethodListHandler.cs
git add src/Aurora.Coinly.Application/Methods/GetList/PaymentMethodSummaryResponse.cs
git add src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs
git add src/Aurora.Coinly.Application/Transactions/GetList/GetTransactionListHandler.cs
git add src/Aurora.Coinly.Application/Transactions/TransactionModel.cs
git add test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Methods/GetById/GetPaymentMethodByIdHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Methods/GetList/GetPaymentMethodListHandlerTests.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Show the wallet icon and type wherever a wallet appears"
```

### Tarea 12: mapear el saldo, el propósito y el icono en EF Core

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/WalletConfiguration.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/WalletHistoryConfiguration.cs`

La relación `CounterpartWallet` es opcional y usa `Restrict`. No hay proyecto de tests de Infrastructure: se comprueba que compila, y la migración de la tarea 14 comprueba el mapeo.

- [x] Implementar

`src/Aurora.Coinly.Infrastructure/Configurations/WalletConfiguration.cs` (cambios):

```diff
@@ -1,4 +1,4 @@
-using Aurora.Coinly.Domain.Wallets;
+using Aurora.Coinly.Domain.Wallets;
 
 namespace Aurora.Coinly.Infrastructure.Configurations;
 
@@ -12,10 +12,10 @@
 
         builder.Property(x => x.Name).HasMaxLength(Wallet.MaxNameLength);
 
-        builder.OwnsOne(x => x.AvailableAmount, y =>
+        builder.OwnsOne(x => x.Balance, y =>
         {
             y.Property(x => x.Amount)
-                .HasColumnName("available_amount")
+                .HasColumnName("balance")
                 .HasMoneyColumnType();
 
             y.Property(x => x.Currency)
@@ -23,20 +23,15 @@
                 .HasMaxLength(3);
         });
 
-        builder.OwnsOne(x => x.SavingsAmount, y =>
-        {
-            y.Property(x => x.Amount)
-                .HasColumnName("savings_amount")
-                .HasMoneyColumnType();
-
-            y.Property(x => x.Currency)
-                .HasConversion(x => x.Code, code => Currency.FromCode(code))
-                .HasMaxLength(3);
-        });
+        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);
 
-        builder.Ignore(x => x.TotalAmount);
+        // Optional: only savings wallets have it
+        builder.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(40);
 
-        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);
+        builder.OwnsOne(x => x.Icon, y =>
+        {
+            y.Property(x => x.Value).HasColumnName("icon").HasMaxLength(Icon.MaxLength);
+        });
 
         builder.OwnsOne(x => x.Color, y =>
         {
@@ -44,5 +39,7 @@
         });
 
         builder.Property(x => x.Notes).HasMaxLength(Wallet.MaxNotesLength);
+
+        builder.HasIndex(x => x.UserId);
     }
 }
```

`src/Aurora.Coinly.Infrastructure/Configurations/WalletHistoryConfiguration.cs` (completo):

```csharp
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class WalletHistoryConfiguration : IEntityTypeConfiguration<WalletHistory>
{
    public void Configure(EntityTypeBuilder<WalletHistory> builder)
    {
        builder.ToTable("wallet_history");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);

        builder.Property(x => x.Description).HasMaxLength(WalletHistory.MaxDescriptionLength);

        builder.OwnsOne(x => x.Amount, y =>
        {
            y.Property(x => x.Amount)
                .HasColumnName("amount")
                .HasMoneyColumnType();

            y.Property(x => x.Currency)
                .HasConversion(x => x.Code, code => Currency.FromCode(code))
                .HasMaxLength(3);
        });

        builder
            .HasOne<Wallet>()
            .WithMany(x => x.Operations)
            .HasForeignKey(x => x.WalletId)
            .IsRequired();

        // Optional: only transfers have it. It is read to show the current name of the other wallet
        builder
            .HasOne(x => x.CounterpartWallet)
            .WithMany()
            .HasForeignKey(x => x.CounterpartWalletId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
```

- [x] Verlo compilar: `dotnet build src/Aurora.Coinly.Infrastructure` → 0 errores y 0 warnings

- [x] Commit: `Map the wallet balance, purpose and icon` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Infrastructure/Configurations/WalletConfiguration.cs
git add src/Aurora.Coinly.Infrastructure/Configurations/WalletHistoryConfiguration.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Map the wallet balance, purpose and icon"
```

### Tarea 13: endpoints de wallets

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Wallets/AdjustWalletBalance.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Wallets/ArchiveWallet.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Wallets/CreateWallet.cs`
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Wallets/DeleteWallet.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Wallets/GetWalletById.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Wallets/GetWalletHistory.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Wallets/GetWallets.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Wallets/ReactivateWallet.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Wallets/TransferBetweenWallets.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Wallets/UpdateWallet.cs`

La solución completa vuelve a compilar, y corren otra vez los tests de arquitectura. Todavía no arranques la API: falta la migración.

- [x] Implementar

Se borran:

```bash
git rm src/Aurora.Coinly.Api/Endpoints/Wallets/DeleteWallet.cs
```

`src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (cambios):

```diff
@@ -3,7 +3,9 @@
 @categoryId = <id de una categoría de gasto>
 @subcategoryId = <id de una subcategoría de esa categoría>
 @targetCategoryId = <id de otra categoría de gasto>
-@walletId = <id de un wallet>
+@walletId = <id de un wallet de uso diario>
+@savingsWalletId = <id de un wallet de ahorro>
+@today = <fecha de hoy en UTC, YYYY-MM-DD>
 @methodId = <id de un método de pago>
 @transactionId = <id de una transacción>
 
@@ -105,6 +107,103 @@
 GET {{host}}/transactions?from=2026-12-01&to=2026-12-31&sid={{subcategoryId}}
 Authorization: Bearer {{token}}
 
+### Create a daily wallet
+POST {{host}}/wallets
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "name": "Banco",
+  "currencyCode": "USD",
+  "amount": 500,
+  "type": "Daily",
+  "purpose": null,
+  "allowNegative": false,
+  "icon": "landmark",
+  "color": "#1E88E5",
+  "notes": null,
+  "openedOn": "2026-12-01"
+}
+
+### Create a savings wallet
+POST {{host}}/wallets
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "name": "Emergencia",
+  "currencyCode": "USD",
+  "amount": 100,
+  "type": "Savings",
+  "purpose": "EmergencyFund",
+  "allowNegative": false,
+  "icon": "piggy-bank",
+  "color": "#10B981",
+  "notes": null,
+  "openedOn": "2026-12-01"
+}
+
+### List active wallets
+GET {{host}}/wallets
+Authorization: Bearer {{token}}
+
+### List wallets, archived included
+GET {{host}}/wallets?archived=true
+Authorization: Bearer {{token}}
+
+### Get a wallet
+GET {{host}}/wallets/{{walletId}}
+Authorization: Bearer {{token}}
+
+### Update a savings wallet
+PUT {{host}}/wallets/{{savingsWalletId}}
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "name": "Fondo de emergencia",
+  "purpose": "EmergencyFund",
+  "allowNegative": false,
+  "icon": "piggy-bank",
+  "color": "#10B981",
+  "notes": null
+}
+
+### Transfer between wallets
+POST {{host}}/wallets/transfer
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "sourceWalletId": "{{walletId}}",
+  "destinationWalletId": "{{savingsWalletId}}",
+  "amount": 200,
+  "transferredOn": "2026-12-10"
+}
+
+### Adjust a wallet balance (adjustedOn must be today or yesterday, in UTC)
+PUT {{host}}/wallets/{{walletId}}/balance
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "balance": 285,
+  "adjustedOn": "{{today}}",
+  "notes": "Gastos menores sin registrar"
+}
+
+### Wallet history
+GET {{host}}/wallets/{{walletId}}/history?dateFrom=2026-12-01&dateTo=2026-12-31
+Authorization: Bearer {{token}}
+
+### Archive a wallet
+PUT {{host}}/wallets/{{walletId}}/archive
+Authorization: Bearer {{token}}
+
+### Reactivate a wallet
+PUT {{host}}/wallets/{{walletId}}/reactivate
+Authorization: Bearer {{token}}
+
 ### Create an immediate payment method
 POST {{host}}/methods
 Authorization: Bearer {{token}}
```

`src/Aurora.Coinly.Api/Endpoints/Wallets/AdjustWalletBalance.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.AdjustBalance;

namespace Aurora.Coinly.Api.Endpoints.Wallets;

public sealed class AdjustWalletBalance : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "wallets/{id}/balance",
            async (
                Guid id,
                [FromBody] AdjustWalletBalanceRequest request,
                ICommandHandler<AdjustWalletBalanceCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new AdjustWalletBalanceCommand(
                    id,
                    request.Balance,
                    request.AdjustedOn,
                    request.Notes);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("AdjustWalletBalance")
            .WithTags(EndpointTags.Wallets)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record AdjustWalletBalanceRequest(
        decimal Balance,
        DateOnly AdjustedOn,
        string? Notes);
}
```

`src/Aurora.Coinly.Api/Endpoints/Wallets/ArchiveWallet.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.Archive;

namespace Aurora.Coinly.Api.Endpoints.Wallets;

public sealed class ArchiveWallet : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "wallets/{id}/archive",
            async (
                Guid id,
                ICommandHandler<ArchiveWalletCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ArchiveWalletCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ArchiveWallet")
            .WithTags(EndpointTags.Wallets)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/Wallets/CreateWallet.cs` (cambios):

```diff
@@ -1,4 +1,4 @@
-using Aurora.Coinly.Application.Wallets.Create;
+using Aurora.Coinly.Application.Wallets.Create;
 using Aurora.Coinly.Domain.Wallets;
 
 namespace Aurora.Coinly.Api.Endpoints.Wallets;
@@ -19,7 +19,9 @@
                     request.CurrencyCode,
                     request.Amount,
                     request.Type,
+                    request.Purpose,
                     request.AllowNegative,
+                    request.Icon,
                     request.Color,
                     request.Notes,
                     request.OpenedOn);
@@ -43,8 +45,11 @@
         string CurrencyCode,
         decimal Amount,
         [property: JsonConverter(typeof(JsonStringEnumConverter))]
-        WalletType Type,
+        WalletType? Type,
+        [property: JsonConverter(typeof(JsonStringEnumConverter))]
+        SavingsPurpose? Purpose,
         bool AllowNegative,
+        string Icon,
         string Color,
         string? Notes,
         DateOnly OpenedOn);
```

`src/Aurora.Coinly.Api/Endpoints/Wallets/GetWalletById.cs` (cambios):

```diff
@@ -1,5 +1,4 @@
-using Aurora.Coinly.Application.Wallets;
-using Aurora.Coinly.Application.Wallets.GetById;
+using Aurora.Coinly.Application.Wallets.GetById;
 
 namespace Aurora.Coinly.Api.Endpoints.Wallets;
 
@@ -11,20 +10,20 @@
             "wallets/{id}",
             async (
                 Guid id,
-                IQueryHandler<GetWalletByIdQuery, WalletModel> handler,
+                IQueryHandler<GetWalletByIdQuery, WalletResponse> handler,
                 CancellationToken cancellationToken) =>
             {
                 var query = new GetWalletByIdQuery(id);
 
-                Result<WalletModel> result = await handler.Handle(query, cancellationToken);
+                Result<WalletResponse> result = await handler.Handle(query, cancellationToken);
 
                 return result.Match(Results.Ok, ApiResponses.Problem);
             })
             .RequireAuthorization()
             .WithName("GetWalletById")
             .WithTags(EndpointTags.Wallets)
-            .Produces<WalletModel>(StatusCodes.Status200OK)
-            .Produces<ProblemDetails>(StatusCodes.Status204NoContent)
+            .Produces<WalletResponse>(StatusCodes.Status200OK)
+            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 }
```

`src/Aurora.Coinly.Api/Endpoints/Wallets/GetWalletHistory.cs` (cambios):

```diff
@@ -1,5 +1,4 @@
-using Aurora.Coinly.Application.Wallets;
-using Aurora.Coinly.Application.Wallets.GetHistory;
+using Aurora.Coinly.Application.Wallets.GetHistory;
 
 namespace Aurora.Coinly.Api.Endpoints.Wallets;
 
@@ -13,19 +12,21 @@
                 Guid id,
                 [FromQuery] DateOnly dateFrom,
                 [FromQuery] DateOnly dateTo,
-                IQueryHandler<GetWalletHistoryQuery, WalletModel> handler,
+                IQueryHandler<GetWalletHistoryQuery, IReadOnlyCollection<WalletOperationResponse>> handler,
                 CancellationToken cancellationToken) =>
             {
                 var query = new GetWalletHistoryQuery(id, dateFrom, dateTo);
 
-                Result<WalletModel> result = await handler.Handle(query, cancellationToken);
+                Result<IReadOnlyCollection<WalletOperationResponse>> result = await handler.Handle(query, cancellationToken);
 
                 return result.Match(Results.Ok, ApiResponses.Problem);
             })
             .RequireAuthorization()
             .WithName("GetWalletHistory")
             .WithTags(EndpointTags.Wallets)
-            .Produces<WalletModel>(StatusCodes.Status200OK)
+            .Produces<IReadOnlyCollection<WalletOperationResponse>>(StatusCodes.Status200OK)
+            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
+            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 }
```

`src/Aurora.Coinly.Api/Endpoints/Wallets/GetWallets.cs` (cambios):

```diff
@@ -1,5 +1,4 @@
-using Aurora.Coinly.Application.Wallets;
-using Aurora.Coinly.Application.Wallets.GetList;
+using Aurora.Coinly.Application.Wallets.GetList;
 
 namespace Aurora.Coinly.Api.Endpoints.Wallets;
 
@@ -10,20 +9,20 @@
         app.MapGet(
             "wallets",
             async (
-                [FromQuery(Name = "deleted")] bool showDeleted,
-                IQueryHandler<GetWalletListQuery, IReadOnlyCollection<WalletModel>> handler,
-                CancellationToken cancellationToken) =>
+                IQueryHandler<GetWalletListQuery, IReadOnlyCollection<WalletSummaryResponse>> handler,
+                CancellationToken cancellationToken,
+                [FromQuery(Name = "archived")] bool showArchived = false) =>
             {
-                var query = new GetWalletListQuery(showDeleted);
+                var query = new GetWalletListQuery(showArchived);
 
-                Result<IReadOnlyCollection<WalletModel>> result = await handler.Handle(query, cancellationToken);
+                Result<IReadOnlyCollection<WalletSummaryResponse>> result = await handler.Handle(query, cancellationToken);
 
                 return result.Match(Results.Ok, ApiResponses.Problem);
             })
             .RequireAuthorization()
             .WithName("GetWallets")
             .WithTags(EndpointTags.Wallets)
-            .Produces<IReadOnlyCollection<WalletModel>>(StatusCodes.Status200OK)
+            .Produces<IReadOnlyCollection<WalletSummaryResponse>>(StatusCodes.Status200OK)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 }
```

`src/Aurora.Coinly.Api/Endpoints/Wallets/ReactivateWallet.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Wallets.Reactivate;

namespace Aurora.Coinly.Api.Endpoints.Wallets;

public sealed class ReactivateWallet : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "wallets/{id}/reactivate",
            async (
                Guid id,
                ICommandHandler<ReactivateWalletCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ReactivateWalletCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ReactivateWallet")
            .WithTags(EndpointTags.Wallets)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/Wallets/TransferBetweenWallets.cs` (cambios):

```diff
@@ -17,7 +17,7 @@
                     request.SourceWalletId,
                     request.DestinationWalletId,
                     request.Amount,
-                    request.TransferedOn);
+                    request.TransferredOn);
 
                 Result result = await handler.Handle(command, cancellationToken);
 
@@ -30,6 +30,7 @@
             .WithTags(EndpointTags.Wallets)
             .Produces(StatusCodes.Status201Created)
             .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
+            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 
@@ -37,5 +38,5 @@
         Guid SourceWalletId,
         Guid DestinationWalletId,
         decimal Amount,
-        DateOnly TransferedOn);
+        DateOnly TransferredOn);
 }
```

`src/Aurora.Coinly.Api/Endpoints/Wallets/UpdateWallet.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
-using Aurora.Coinly.Application.Wallets.Update;
+using Aurora.Coinly.Application.Wallets.Update;
+using Aurora.Coinly.Domain.Wallets;
 
 namespace Aurora.Coinly.Api.Endpoints.Wallets;
 
@@ -17,7 +18,9 @@
                 var command = new UpdateWalletCommand(
                     id,
                     request.Name,
+                    request.Purpose,
                     request.AllowNegative,
+                    request.Icon,
                     request.Color,
                     request.Notes);
 
@@ -32,12 +35,16 @@
             .WithTags(EndpointTags.Wallets)
             .Produces(StatusCodes.Status202Accepted)
             .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
+            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 
     internal sealed record UpdateWalletRequest(
         string Name,
+        [property: JsonConverter(typeof(JsonStringEnumConverter))]
+        SavingsPurpose? Purpose,
         bool AllowNegative,
+        string Icon,
         string Color,
         string? Notes);
 }
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 483 tests, 0 fallos (43 son de arquitectura)

- [x] Commit: `Expose wallet types, transfers, adjustments and archiving in the API` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
# Los borrados ya están preparados con git rm
git add src/Aurora.Coinly.Api/Aurora.Coinly.Api.http
git add src/Aurora.Coinly.Api/Endpoints/Wallets/AdjustWalletBalance.cs
git add src/Aurora.Coinly.Api/Endpoints/Wallets/ArchiveWallet.cs
git add src/Aurora.Coinly.Api/Endpoints/Wallets/CreateWallet.cs
git add src/Aurora.Coinly.Api/Endpoints/Wallets/GetWalletById.cs
git add src/Aurora.Coinly.Api/Endpoints/Wallets/GetWalletHistory.cs
git add src/Aurora.Coinly.Api/Endpoints/Wallets/GetWallets.cs
git add src/Aurora.Coinly.Api/Endpoints/Wallets/ReactivateWallet.cs
git add src/Aurora.Coinly.Api/Endpoints/Wallets/TransferBetweenWallets.cs
git add src/Aurora.Coinly.Api/Endpoints/Wallets/UpdateWallet.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Expose wallet types, transfers, adjustments and archiving in the API"
```

### Tarea 14: migración `RedesignWallets`

**Skill:** —

**Ficheros:**
- Crear: `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignWallets.Designer.cs`
- Crear: `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignWallets.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs`

EF genera la migración, y su contenido se sustituye por el de abajo. Tal como sale, borraría `available_amount`, usaría `savings_amount` como saldo y dejaría tipos que la aplicación no puede leer. El `Designer.cs` y el snapshot generados no se tocan.

- [x] Generar la migración

```bash
dotnet ef migrations add RedesignWallets --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --output-dir Database/Migrations
```

EF avisa de una posible pérdida de datos: es lo esperado, y lo resuelve el paso siguiente.

- [x] Sustituir su contenido

`src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignWallets.cs` (nuevo):

```csharp
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aurora.Coinly.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class RedesignWallets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. A single balance: what was available plus what was saved
            migrationBuilder.Sql("UPDATE coinly.wallets SET available_amount = available_amount + savings_amount;");

            migrationBuilder.DropColumn(
                name: "savings_amount",
                schema: "coinly",
                table: "wallets");

            migrationBuilder.DropColumn(
                name: "savings_amount_currency",
                schema: "coinly",
                table: "wallets");

            migrationBuilder.RenameColumn(
                name: "available_amount",
                schema: "coinly",
                table: "wallets",
                newName: "balance");

            migrationBuilder.RenameColumn(
                name: "available_amount_currency",
                schema: "coinly",
                table: "wallets",
                newName: "balance_currency");

            // 2. Archive replaces delete: deleted wallets stay archived
            migrationBuilder.RenameColumn(
                name: "is_deleted",
                schema: "coinly",
                table: "wallets",
                newName: "is_archived");

            migrationBuilder.RenameColumn(
                name: "deleted_on_utc",
                schema: "coinly",
                table: "wallets",
                newName: "archived_on_utc");

            // 3. The old types (Bank, Cash, EMoney) no longer exist: every wallet is for daily use
            migrationBuilder.Sql("UPDATE coinly.wallets SET type = 'Daily';");

            migrationBuilder.AddColumn<string>(
                name: "purpose",
                schema: "coinly",
                table: "wallets",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "icon",
                schema: "coinly",
                table: "wallets",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "wallet");

            migrationBuilder.Sql("ALTER TABLE coinly.wallets ALTER COLUMN icon DROP DEFAULT;");

            migrationBuilder.CreateIndex(
                name: "ix_wallets_user_id",
                schema: "coinly",
                table: "wallets",
                column: "user_id");

            // 4. Signed amounts and the new operation types. Savings assignments never changed the total
            migrationBuilder.Sql("""
                DELETE FROM coinly.wallet_history
                WHERE type IN ('AssignedToSavings', 'AssignedToAvailable');

                UPDATE coinly.wallet_history
                SET amount = -amount
                WHERE type = 'Withdrawal';

                UPDATE coinly.wallet_history
                SET type = CASE
                    WHEN type = 'Created' THEN 'InitialBalance'
                    WHEN transaction_id IS NULL THEN 'Transfer'
                    WHEN type = 'Deposit' THEN 'Income'
                    ELSE 'Expense'
                END;
                """);

            migrationBuilder.DropColumn(
                name: "available_balance_amount",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.DropColumn(
                name: "available_balance_currency",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.DropColumn(
                name: "savings_balance_amount",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.DropColumn(
                name: "savings_balance_currency",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.AddColumn<Guid>(
                name: "counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_wallet_history_counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history",
                column: "counterpart_wallet_id");

            migrationBuilder.AddForeignKey(
                name: "fk_wallet_history_wallets_counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history",
                column: "counterpart_wallet_id",
                principalSchema: "coinly",
                principalTable: "wallets",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // 5. Monthly savings are gone until the dashboard redesign
            migrationBuilder.DropColumn(
                name: "savings",
                schema: "coinly",
                table: "monthly_summaries");

            // 6. The types of these events no longer exist, so their pending messages can't be read
            migrationBuilder.Sql("""
                DELETE FROM coinly.outbox_messages
                WHERE NOT is_processed
                AND type IN ('WalletSavingsUpdatedEvent', 'WalletBalanceUpdatedEvent');
                """);
        }

        // Gives the previous version a schema and values it can read. It doesn't bring back the split between
        // available and savings, the original wallet types, the monthly savings or the deleted rows
        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "savings",
                schema: "coinly",
                table: "monthly_summaries",
                type: "numeric(9,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.DropForeignKey(
                name: "fk_wallet_history_wallets_counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.DropIndex(
                name: "ix_wallet_history_counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.DropColumn(
                name: "counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.Sql("""
                UPDATE coinly.wallet_history
                SET type = CASE
                        WHEN type = 'InitialBalance' THEN 'Created'
                        WHEN amount < 0 THEN 'Withdrawal'
                        ELSE 'Deposit'
                    END,
                    amount = abs(amount);
                """);

            migrationBuilder.AddColumn<decimal>(
                name: "available_balance_amount",
                schema: "coinly",
                table: "wallet_history",
                type: "numeric(9,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "available_balance_currency",
                schema: "coinly",
                table: "wallet_history",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "savings_balance_amount",
                schema: "coinly",
                table: "wallet_history",
                type: "numeric(9,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "savings_balance_currency",
                schema: "coinly",
                table: "wallet_history",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE coinly.wallet_history
                SET available_balance_currency = amount_currency,
                    savings_balance_currency = amount_currency;
                """);

            migrationBuilder.DropIndex(
                name: "ix_wallets_user_id",
                schema: "coinly",
                table: "wallets");

            migrationBuilder.DropColumn(
                name: "icon",
                schema: "coinly",
                table: "wallets");

            migrationBuilder.DropColumn(
                name: "purpose",
                schema: "coinly",
                table: "wallets");

            migrationBuilder.Sql("UPDATE coinly.wallets SET type = 'Bank';");

            migrationBuilder.RenameColumn(
                name: "is_archived",
                schema: "coinly",
                table: "wallets",
                newName: "is_deleted");

            migrationBuilder.RenameColumn(
                name: "archived_on_utc",
                schema: "coinly",
                table: "wallets",
                newName: "deleted_on_utc");

            migrationBuilder.RenameColumn(
                name: "balance",
                schema: "coinly",
                table: "wallets",
                newName: "available_amount");

            migrationBuilder.RenameColumn(
                name: "balance_currency",
                schema: "coinly",
                table: "wallets",
                newName: "available_amount_currency");

            migrationBuilder.AddColumn<decimal>(
                name: "savings_amount",
                schema: "coinly",
                table: "wallets",
                type: "numeric(9,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "savings_amount_currency",
                schema: "coinly",
                table: "wallets",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE coinly.wallets SET savings_amount_currency = available_amount_currency;");
        }
    }
}
```

- [x] Comprobar que el modelo y la migración coinciden: `dotnet build "Aurora Coinly.slnx"` y después `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --no-build` → `No changes have been made to the model since the last migration.`

- [x] Probar la migración sobre una base **desechable**. Los tests no cubren las conversiones, y un fallo aquí tumbaría staging: no te saltes este paso

Arranca una base propia, sin tocar la del usuario, y llévala a la versión anterior. `CS` y `EF` se usan también en los pasos siguientes: defínelas otra vez si cambias de shell.

```bash
docker run -d --rm --name coinly-plan-check -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=coinlycheck -p 55432:5432 postgres:latest
CS="Host=localhost;Port=55432;Database=coinlycheck;Username=postgres;Password=postgres"
EF="--project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --no-build"
dotnet ef database update RedesignPaymentMethods $EF --connection "$CS"
```

Inserta datos con el formato anterior. Ejecútalos con `docker exec -i coinly-plan-check psql -U postgres -d coinlycheck -v ON_ERROR_STOP=1`:

```sql
-- Bank: 500 - 200 to savings + 300 income - 50 expense - 100 transfer = 650 (450 + 200)
INSERT INTO coinly.wallets (id,user_id,name,available_amount,available_amount_currency,savings_amount,savings_amount_currency,type,allow_negative,color,opened_on,last_operation_on,is_deleted,created_on_utc,deleted_on_utc) VALUES
('a0000000-0000-0000-0000-000000000001','11111111-1111-1111-1111-111111111111','Banco',450,'USD',200,'USD','Bank',false,'#1E88E5','2026-12-01','2026-12-05',false,now(),null),
('a0000000-0000-0000-0000-000000000002','11111111-1111-1111-1111-111111111111','Efectivo',110,'USD',0,'USD','Cash',false,'#10B981','2026-12-01','2026-12-05',false,now(),null),
('a0000000-0000-0000-0000-000000000003','11111111-1111-1111-1111-111111111111','Vieja',30,'EUR',5,'EUR','EMoney',false,'#10B981','2026-12-01','2026-12-01',true,now(),now());
INSERT INTO coinly.wallet_history (id,wallet_id,transaction_id,type,description,date,amount,amount_currency,available_balance_amount,available_balance_currency,savings_balance_amount,savings_balance_currency,created_on_utc) VALUES
(gen_random_uuid(),'a0000000-0000-0000-0000-000000000001',null,'Created','Wallet created','2026-12-01',500,'USD',500,'USD',0,'USD',now()),
(gen_random_uuid(),'a0000000-0000-0000-0000-000000000001',null,'AssignedToSavings','Assigned','2026-12-02',250,'USD',250,'USD',250,'USD',now()),
(gen_random_uuid(),'a0000000-0000-0000-0000-000000000001',null,'AssignedToAvailable','Assigned','2026-12-02',50,'USD',300,'USD',200,'USD',now()),
(gen_random_uuid(),'a0000000-0000-0000-0000-000000000001',gen_random_uuid(),'Deposit','Salary','2026-12-03',300,'USD',600,'USD',200,'USD',now()),
(gen_random_uuid(),'a0000000-0000-0000-0000-000000000001',gen_random_uuid(),'Withdrawal','Food','2026-12-04',50,'USD',550,'USD',200,'USD',now()),
(gen_random_uuid(),'a0000000-0000-0000-0000-000000000001',null,'Withdrawal','Transfer','2026-12-05',100,'USD',450,'USD',200,'USD',now()),
(gen_random_uuid(),'a0000000-0000-0000-0000-000000000002',null,'Created','Wallet created','2026-12-01',10,'USD',10,'USD',0,'USD',now()),
(gen_random_uuid(),'a0000000-0000-0000-0000-000000000002',null,'Deposit','Transfer','2026-12-05',100,'USD',110,'USD',0,'USD',now()),
(gen_random_uuid(),'a0000000-0000-0000-0000-000000000003',null,'Created','Wallet created','2026-12-01',35,'EUR',35,'EUR',0,'EUR',now()),
(gen_random_uuid(),'a0000000-0000-0000-0000-000000000003',null,'AssignedToSavings','Assigned','2026-12-01',5,'EUR',30,'EUR',5,'EUR',now());
INSERT INTO coinly.outbox_messages (outbox_id,type,content,occurred_on_utc,is_processed) VALUES
(gen_random_uuid(),'WalletSavingsUpdatedEvent','{}',now(),false),
(gen_random_uuid(),'WalletBalanceUpdatedEvent','{}',now(),false),
(gen_random_uuid(),'WalletSavingsUpdatedEvent','{}',now(),true);
```

Aplica la migración con `dotnet ef database update $EF --connection "$CS"` y comprueba:

```sql
SELECT w.name, w.balance, w.balance_currency, w.type, w.purpose, w.icon, w.is_archived,
       w.balance = (SELECT sum(h.amount) FROM coinly.wallet_history h WHERE h.wallet_id = w.id) AS matches
FROM coinly.wallets w ORDER BY w.name;
SELECT w.name, h.date, h.type, h.amount, h.counterpart_wallet_id FROM coinly.wallet_history h JOIN coinly.wallets w ON w.id=h.wallet_id ORDER BY 1,2;
SELECT type, is_processed FROM coinly.outbox_messages;
```

  - "Banco" tiene 650, "Efectivo" 110 y "Vieja" 35; los tres son `Daily`, sin propósito, con icono `wallet` y `matches = t`. Solo "Vieja" está archivada.
  - El historial de "Banco" es `InitialBalance` 500, `Income` 300, `Expense` -50 y `Transfer` -100. Las tres filas de asignación ya no existen.
  - En `outbox_messages` queda solo el `WalletSavingsUpdatedEvent` ya procesado.

- [x] Probar `Down` y volver a aplicar `Up`: `dotnet ef database update RedesignPaymentMethods $EF --connection "$CS"` → sin error, con 650, 110 y 35 en `available_amount`, 0 en `savings_amount`, tipo `Bank`, "Vieja" con `is_deleted = true` y montos positivos en el historial. Después, `dotnet ef database update $EF --connection "$CS"` → el mismo resultado que antes. Deja la base en marcha: la usan la tarea 15 y la verificación final

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 483 tests, 0 fallos

- [x] Commit: `Add RedesignWallets migration` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add "$(ls src/Aurora.Coinly.Infrastructure/Database/Migrations/*_RedesignWallets.Designer.cs)"
git add "$(ls src/Aurora.Coinly.Infrastructure/Database/Migrations/*_RedesignWallets.cs)"
git add src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Add RedesignWallets migration"
```

### Tarea 15: 400 para un cuerpo que no se puede leer

**Skill:** —

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/DependencyInjection.cs`

Sin este cambio, un propósito que no existe devuelve 500 en Development: ASP.NET Core lanza una excepción al leer el cuerpo y `GlobalExceptionHandler` la convierte en un 500. En staging y producción ya es un 400 (supuesto 24, COI-9.2). No hay tests de integración, así que se comprueba por HTTP.

- [x] Arrancar la API en Development contra la base desechable de la tarea 14, en un puerto propio. En una terminal de Git Bash, desde la raíz del repo, después de `dotnet build "Aurora Coinly.slnx"`:

```bash
export ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5099 OTEL_SDK_DISABLED=true
export ConnectionStrings__AuroraCoinlyConnection="Host=localhost;Port=55432;Database=coinlycheck;Username=postgres;Password=postgres"
export Jwt__Issuer=check Jwt__Audience=check Jwt__Key=disposable-key-for-local-check-only-0123456789
export Jwt__LifeTimeInMinutes=60 Jwt__RefreshTokenExpirationDays=1
export Encryption__MasterKey=$(node -e 'console.log(Buffer.alloc(32,1).toString("base64"))')
export Outbox__IntervalInSeconds=5 Outbox__BatchSize=100
cd src/Aurora.Coinly.Api && dotnet bin/Debug/net10.0/Aurora.Coinly.Api.dll
```

No se pueden crear usuarios por la API, así que el token se firma con esa clave desechable. La persona es la de los wallets de la tarea 14; para probar con "otra persona", cambia `id`:

```bash
TOKEN=$(node -e '
const c=require("crypto"),b=o=>Buffer.from(JSON.stringify(o)).toString("base64url");
const id="11111111-1111-1111-1111-111111111111",n=Math.floor(Date.now()/1000);
const h=b({alg:"HS256",typ:"JWT"})+"."+b({sub:id,sid:id,iss:"check",aud:"check",nbf:n-5,iat:n,exp:n+3600});
console.log(h+"."+c.createHmac("sha256","disposable-key-for-local-check-only-0123456789").update(h).digest("base64url"))')
```

- [x] Verlo fallar → `500`:

```bash
curl -s -w '\n%{http_code}\n' -X POST http://localhost:5099/aurora/coinly/wallets \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"name":"Prueba","currencyCode":"USD","amount":0,"type":"Savings","purpose":"Nope","allowNegative":false,"icon":"wallet","color":"#1E88E5","notes":null,"openedOn":"2026-12-01"}'
```

Detén la API que arrancaste antes de compilar otra vez.

- [x] Implementar

`src/Aurora.Coinly.Api/DependencyInjection.cs` (cambios):

```diff
@@ -36,6 +36,9 @@
             };
         });
 
+        // A body that can't be read is a 400 in every environment. By default Development throws, which ends up as a 500
+        builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
+
         builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
         builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
 
```

- [x] Ver pasar toda la suite: `dotnet test "Aurora Coinly.slnx"` → 483 tests, 0 fallos

- [x] Repetir la petición del primer paso con la API reiniciada → 400 con un ProblemDetails, y no se crea ningún wallet

- [x] Commit: `Return 400 for an unreadable request body in every environment` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Api/DependencyInjection.cs
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Return 400 for an unreadable request body in every environment"
```

### Tarea 16: documentar tipos, transferencias y archivado

**Skill:** —

**Ficheros:**
- Modificar: `.claude/agents/code-reviewer.md`
- Modificar: `.claude/rules/architecture-tests.md`
- Modificar: `.claude/rules/concurrency.md`
- Modificar: `.claude/rules/documentation.md`
- Modificar: `.claude/rules/domain-events-outbox.md`
- Modificar: `.claude/rules/domain-model.md`
- Modificar: `.claude/rules/ef-core-queries.md`
- Modificar: `.claude/rules/health-and-observability.md`
- Modificar: `.claude/rules/startup-and-migrations.md`
- Modificar: `.claude/rules/unit-tests.md`
- Modificar: `.claude/skills/create-feature/SKILL.md`
- Modificar: `.claude/skills/create-feature/references/command-slice.md`
- Modificar: `.claude/skills/create-feature/references/endpoint.md`
- Modificar: `.claude/skills/create-feature/references/query-slice.md`
- Modificar: `.claude/skills/domain-entity/SKILL.md`
- Modificar: `.claude/skills/domain-entity/references/aggregate-root.md`
- Modificar: `.claude/skills/domain-entity/references/ef-configuration.md`
- Modificar: `.claude/skills/domain-entity/references/errors-and-events.md`
- Modificar: `.claude/skills/domain-entity/references/value-objects.md`
- Modificar: `.claude/skills/unit-testing/SKILL.md`
- Modificar: `CLAUDE.md`
- Modificar: `README.md`

README, `CLAUDE.md`, rules, skills y el agente `code-reviewer` dejan de citar lo eliminado y recogen la convención de `Events/` (supuestos 21 y 22).

- [x] Actualizar los documentos

`.claude/agents/code-reviewer.md` (cambios):

````diff
@@ -35,7 +35,7 @@
 
 - **Result pattern**: business operations return `Result` / `Result<T>` and never throw for business errors. Use `Result.Ok()` / `Result.Fail()` with `BaseError` factory methods (`Failure`, `Validation`, `NotFound`, `Conflict`, plus `Unauthorized` for authentication failures; another user's row is `NotFound`, not `Forbidden`). Exception: a domain event handler throws `AuroraCoinlyException` when the command it delegates to fails, so the outbox records the error.
 - **Entities**: `sealed`, inherit `BaseEntity`, private parameterless constructor `private X() : base(Guid.NewGuid())`, created through `public static Create(...)`. Mutating methods return `Result` / `Result<T>`. No public setters. Collections exposed as `IReadOnlyCollection<T>` over a private backing field, never as a mutable `List<T>` or `ICollection<T>`.
-- **Domain events**: `sealed class` inheriting `DomainEvent`, suffix `Event` (`WalletSavingsUpdatedEvent`), grouped per aggregate in `{Aggregate}DomainEvents.cs` (one file per event in `Users/Events/`), never `sealed record`. Raised by the aggregate (`AddDomainEvent`), never by a handler.
+- **Domain events**: `sealed class` inheriting `DomainEvent`, suffix `Event` (`TransactionPaidEvent`), one file per event in `{Aggregate}/Events/` (`Transactions` and `Budgets` still keep a single `{Entity}DomainEvents.cs`), never `sealed record`. Raised by the aggregate (`AddDomainEvent`), never by a handler.
 - **Time**: handlers use `IDateTimeService` (`UtcNow`, `Today`), never `DateTime.UtcNow`. Entities receive timestamps as parameters (`DomainEvent.OccurredOnUtc` is the existing exception).
 - **Password hashing**: always through `IPasswordHasher`, never inline.
 - **Naming enforced by architecture tests**: `{X}Command` / `{X}Query`, handled by `{X}Handler` and validated by `{X}Validator` (`CreateWalletCommand` → `CreateWalletHandler`, `CreateWalletValidator`); handlers and validators `internal sealed`; endpoints `public sealed`.
````

`.claude/rules/architecture-tests.md` (cambios):

````diff
@@ -32,6 +32,6 @@
 
 Value objects need a private constructor and a `public static Create` returning `Result<T>`, with two exceptions listed at the top of `DomainLayerTests`: `Money` (`PositionalValueObjects`) is a positional record built with `new`, so it skips both checks, and `Currency` (`CatalogValueObjects`) is a closed catalog resolved through `FromCode`, so it skips the `Create` check. A new exception goes in one of those arrays with its reason.
 
-Domain events keep the namespace of their aggregate (`XxxDomainEvents.cs`); only `Users` uses a `.Events` namespace, and no test enforces either. Moving an event to another namespace changes the `$type` stored in `outbox_messages`, so pending rows of that event can no longer be deserialized.
+Domain events go in the `Events/` folder and namespace of their aggregate, as in `Users`; `Transactions` and `Budgets` still keep the namespace of the aggregate, and no test enforces either. Moving an event to another namespace changes the `$type` stored in `outbox_messages`, so pending rows of that event can no longer be deserialized.
 
 `*Errors` classes expose `static readonly BaseError` fields whose code starts with `{Aggregate}.` (`WalletErrors.NotFound` → `Wallet.NotFound`). A parameterized error is a `public static` method returning `BaseError` (`TransactionErrors.InvalidPaymentDate(DateOnly)`); its code isn't checked, because the method would have to be invoked.
````

`.claude/rules/concurrency.md` (cambios):

````diff
@@ -33,6 +33,6 @@
 
 ## Known gap: the rest of the aggregates
 
-`Wallet`, `Transaction`, `Budget`, `MonthlySummary`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. It matters most in `Wallet`, whose balances are read, changed in memory and written back. Two simultaneous operations on the same wallet (two transfers, two payments) can lose one update, leaving a balance its `WalletHistory` doesn't explain. Keep it in mind when adding an operation that moves money, and don't describe the balance as safe under concurrency.
+`Wallet`, `Transaction`, `Budget`, `MonthlySummary`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. It matters most in `Wallet`, whose balance is read, changed in memory and written back. Two simultaneous operations on the same wallet (two transfers, two payments) can lose one update, leaving a balance its `WalletHistory` doesn't explain. Keep it in mind when adding an operation that moves money, and don't describe the balance as safe under concurrency.
 
 `ICoinlyDbContext` exposes no transactions: a handler's unit of work is its single `SaveChangesAsync`, which is atomic. Don't split one operation over two saves.
````

`.claude/rules/documentation.md` (cambios):

````diff
@@ -35,7 +35,7 @@
 
 ## Language
 
-New documents are written in **Spanish**. Identifiers, code, paths, routes, error codes and technical terms with no established translation stay in English (`AssignToSavingsHandler`, `Wallet.NotFound`, `outbox_messages`).
+New documents are written in **Spanish**. Identifiers, code, paths, routes, error codes and technical terms with no established translation stay in English (`ArchiveWalletHandler`, `Wallet.NotFound`, `outbox_messages`).
 
 ## Header
 
````

`.claude/rules/domain-events-outbox.md` (cambios):

````diff
@@ -8,6 +8,7 @@
   - "src/Aurora.Coinly.Application/**/*EventHandler.cs"
   - "src/Aurora.Coinly.Domain/**/*DomainEvents.cs"
   - "src/Aurora.Coinly.Domain/**/Events/*.cs"
+  - "src/Aurora.Coinly.Domain/**/Events/*.cs"
 ---
 
 # Domain events and the outbox
@@ -18,7 +19,7 @@
 2. `InsertOutboxMessagesInterceptor` writes them to `coinly.outbox_messages` in the same `SaveChanges` as the change, so an event exists only if its change was committed. `Type` is the event's class name; `Content` is the Json.NET payload.
 3. `ProcessOutboxJob` (Quartz, `[DisallowConcurrentExecution]`, every `Outbox:IntervalInSeconds`) reads up to `Outbox:BatchSize` pending messages `FOR UPDATE`, ordered by `occurred_on_utc`, in one transaction. It dispatches each one to every `IDomainEventHandler<T>` (`DomainEventsDispatcher`, a new DI scope per event) and commits.
 
-Side effects on other aggregates are handled this way: `TransactionPaidEvent` → `UpdateSummaryOnTransactionPaidEventHandler` and `UpdateBudgetOnTransactionPaidEventHandler`; `WalletSavingsUpdatedEvent` → `UpdateSummaryOnSavingsAssignedEventHandler`. They are **eventually consistent**: the monthly summary and the budget lag the transaction by up to one job interval (60 s in `appsettings.Development.json`).
+Side effects on other aggregates are handled this way: `TransactionPaidEvent` → `UpdateSummaryOnTransactionPaidEventHandler` and `UpdateBudgetOnTransactionPaidEventHandler`. Wallet transfers and balance adjustments raise no event, so they never reach the summary or the budgets. These effects are **eventually consistent**: the monthly summary and the budget lag the transaction by up to one job interval (60 s in `appsettings.Development.json`).
 
 The `Users` events (`UserCreatedDomainEvent`, `UserPasswordChangedDomainEvent`, `UserTokenIssuedDomainEvent`, `UserTokenRevokedDomainEvent`) have no handlers yet: every refresh and password change writes outbox rows that the job marks processed without dispatching anything. Login loads the user with `AsNoTracking()` and adds the token directly, so its `UserTokenIssuedDomainEvent` never reaches the outbox; track the user there before adding a handler for that event.
 
@@ -38,7 +39,7 @@
 ## Serialization
 
 - Content is Json.NET with `TypeNameHandling.All` (`Infrastructure/Serialization/SerializerSettings.cs`), and the job deserializes with the same settings and **no serialization binder**: any `$type` in a row is instantiated. The table is only written by the interceptor, but restricting deserialization to the Domain assembly's `IDomainEvent` types (a `SerializationBinder`) is a pending hardening.
-- Domain has no Json.NET reference, so value objects carry no serializer attributes. `ValueObjectContractResolver` (`Infrastructure/Outbox/`, set in `SerializerSettings`) builds any Domain `IValueObject` without a public constructor through its private one (`Currency` inside the `Money` of `WalletSavingsUpdatedEvent`), skipping the record's copy constructor. Without it, Json.NET fails to deserialize those events. No test covers the round trip: it was checked by hand when the resolver was added, so re-check it (serialize and deserialize each event with `SerializerSettings.Instance`) when changing a value object's constructor or the settings.
+- Domain has no Json.NET reference, so value objects carry no serializer attributes. `ValueObjectContractResolver` (`Infrastructure/Outbox/`, set in `SerializerSettings`) builds any Domain `IValueObject` without a public constructor through its private one (such as the `Currency` inside a `Money`), skipping the record's copy constructor. Without it, Json.NET fails to deserialize an event that carries one. No event raised today does. No test covers the round trip: it was checked by hand when the resolver was added, so re-check it (serialize and deserialize each event with `SerializerSettings.Instance`) when changing a value object's constructor or the settings.
 - Keep events flat: ids, dates, enums, numbers, and small value objects like `Money`. An entity in the payload (`BudgetUpdatedEvent(Budget budget)`) serializes its whole graph and is a stale snapshot when the handler reads it.
 - `Content` is `varchar(4000)`: a payload that grows past it fails the `SaveChanges` of the business change itself.
 - **Renaming or moving an event class breaks pending messages** of the old name (the `$type` no longer resolves and the attempt fails). Drain the outbox first, or keep the old type until it is empty.
````

`.claude/rules/domain-model.md` (cambios):

````diff
@@ -8,7 +8,7 @@
 
 ## Enums live in their owning aggregate folder
 
-Place enum types in `src/Aurora.Coinly.Domain/{Aggregate}/` next to the entity that owns them (`WalletType`, `WalletHistoryType`, `TransactionStatus`, `BudgetFrequency`, `PaymentMethodType`), never in `Shared/`. `Shared/` is only for cross-aggregate value objects (`Money`, `Currency`, `Color`, `DateRange`).
+Place enum types in `src/Aurora.Coinly.Domain/{Aggregate}/` next to the entity that owns them (`WalletType`, `SavingsPurpose`, `WalletHistoryType`, `TransactionStatus`, `BudgetFrequency`, `PaymentMethodType`), never in `Shared/`. `Shared/` is only for cross-aggregate value objects (`Money`, `Currency`, `Color`, `Icon`, `DateRange`).
 
 Enums are persisted as strings (`HasConversion<string>().HasMaxLength(40)`), so renaming a member is a data migration, and reordering is free. Adding a member needs no migration.
 
@@ -16,34 +16,39 @@
 
 - A value object is a `sealed record` that implements the marker `IValueObject`, with a private constructor (or a positional record, like `Money`) and a static factory. The architecture tests enforce all three, and fail for any public record in Domain (outside `Abstractions`, other than events) that lacks the marker.
 - A factory that validates returns `Result<T>` and never throws: `Color.Create`, `DateRange.Create`, `Email.Create` and `Password.Create` fail with errors from `ColorErrors`, `DateRangeErrors`, `EmailErrors` and `PasswordErrors`. Handlers check `IsSuccessful` and return the error, even when a validator already covers the input: the factory is the invariant, and not every command or query has a validator. Domain code that builds a value from input it controls (`BudgetPeriodService`, `MonthlySummary`) reads `.Value` directly. Validation lives in the factory, not the private constructor, because EF Core materializes owned types through that constructor. `Login` maps a malformed email, an unknown user, an inactive user and a wrong password all to `AuthenticationErrors.InvalidCredentials` (401), and runs `IPasswordHasher.VerifyDummy` when there's no hash to check, so neither the response nor its timing reveals which one failed.
-- `IValueObject` is an empty marker, read by the architecture tests and by the outbox's `ValueObjectContractResolver`. Domain references no NuGet package (no Json.NET), so value objects carry no serializer attributes: the resolver lets Json.NET rebuild a value object that travels inside an outbox event (`Money` and its `Currency` in `WalletSavingsUpdatedEvent`) through its private constructor. Keep that constructor's parameter names matching the properties (`code` → `Code`), since Json.NET binds them by name. `Color` reaches the outbox only through `BudgetUpdatedEvent` (`Budget.Category.Color`), which nothing raises today. See `domain-events-outbox.md`.
+- `IValueObject` is an empty marker, read by the architecture tests and by the outbox's `ValueObjectContractResolver`. Domain references no NuGet package (no Json.NET), so value objects carry no serializer attributes: the resolver lets Json.NET rebuild a value object that travels inside an outbox event (such as `Money` and its `Currency`) through its private constructor. No event raised today carries one. Keep that constructor's parameter names matching the properties (`code` → `Code`), since Json.NET binds them by name. `Color` reaches the outbox only through `BudgetUpdatedEvent` (`Budget.Category.Color`), which nothing raises today. See `domain-events-outbox.md`.
 - `Color` is free text up to `Color.MaxLength` (20): no hex check, no case change. The frontend decides what it means. It converts implicitly to `string`, which the in-memory mappings (a handler building its response, the older `ToModel()` extensions) use; `IQueryable` projections keep `x.Color.Value`, because EF Core translates the property access but not a user-defined conversion operator: in a `Where` it throws "could not be translated", and in a tracked `Select` it fails for projecting the owned entity without its owner. The same applies to `Email`.
 - `Email` (`Domain/Users/`) is stored trimmed and lowercased, up to `Email.MaxLength` (255), so the unique index on `users.email` is case-insensitive in practice. Look a user up with the value `Email.Create` returns (`x.Email.Value == email.Value`), never with the raw request string. `Value` is get-only (no `init`), so a `with` expression can't produce an unnormalized copy; EF Core and Json.NET set it through the private constructor. Like `Color`, it converts implicitly to `string` for in-memory mappings and claims.
 - EF Core maps every persisted value object with `OwnsOne`, except `Currency`, which is stored as its 3-letter code with `HasConversion(c => c.Code, code => Currency.FromCode(code))` inside each `Money` owned type.
 
 ## Money
 
-- Every amount is a `Money`, never a bare `decimal` on an entity. `MonthlySummary` (`TotalIncome`, `TotalExpense`, `Savings`) is the existing exception; don't copy it. The precision lives in `Money.Precision` and `Money.Scale` (9, 2): EF maps amounts with `.HasMoneyColumnType()` (`numeric(9, 2)`) and validators use `MustBePositiveAmount()` (> 0) or `MustBeNonNegativeAmount()` (>= 0) from `MoneyRuleExtensions`.
+- Every amount is a `Money`, never a bare `decimal` on an entity. `MonthlySummary` (`TotalIncome`, `TotalExpense`) is the existing exception; don't copy it. The precision lives in `Money.Precision` and `Money.Scale` (9, 2): EF maps amounts with `.HasMoneyColumnType()` (`numeric(9, 2)`) and validators use `MustBePositiveAmount()` (> 0) or `MustBeNonNegativeAmount()` (>= 0) from `MoneyRuleExtensions`.
 - `Money` operators throw `InvalidOperationException` when currencies differ. Aggregates check first and return a `Result` (`WalletErrors.CurrenciesNotMatch`), so the exception means a bug.
 - The dashboard aggregates in a fixed `USD` (`GetDashboardSummaryHandler.CurrencyCode`). Multi-currency is on the roadmap; until then, a feature that sums across wallets must either filter by currency or say in its spec why it doesn't need to.
 
-## Soft delete
+## Archiving
 
-Wallets are soft-deleted (`IsDeleted`, `DeletedOnUtc`, a `Delete(DateTime)` method that fails with `{Entity}Errors.IsDeleted` when repeated). Lists hide deleted rows unless the query asks for them (`ShowDeleted`). Other mutators refuse to act on a deleted entity with the same error. Transactions are not deleted but move to `TransactionStatus.Removed`.
+Nothing is deleted. Categories, payment methods and wallets are archived (`IsArchived`, `ArchivedOnUtc`, `Archive`/`Reactivate`): `Archive` and every other mutator fail with `{Entity}Errors.IsArchived` on an archived entity, and `Reactivate` fails with `{Entity}Errors.IsNotArchived` on an active one. Lists hide archived rows unless the query asks for them (`ShowArchived`). Transactions move to `TransactionStatus.Removed`.
 
-Categories are archived instead (`IsArchived`, `ArchivedOnUtc`, `Archive`/`Reactivate`), and so are their subcategories (`ArchiveSubcategory`/`ReactivateSubcategory`). A subcategory is unavailable when it or its category is archived (`Subcategory.IsAvailable`): archiving a category writes nothing to its subcategories, so reactivating it brings back exactly the ones not archived on their own. Transactions keep pointing to archived subcategories; only new transactions are refused.
+Subcategories are archived too (`ArchiveSubcategory`/`ReactivateSubcategory`). A subcategory is unavailable when it or its category is archived (`Subcategory.IsAvailable`): archiving a category writes nothing to its subcategories, so reactivating it brings back exactly the ones not archived on their own. Transactions keep pointing to archived subcategories; only new transactions are refused.
 
-Payment methods are archived too (`IsArchived`, `ArchivedOnUtc`, `Archive`/`Reactivate`). Archiving removes the default mark, and reactivating doesn't restore it. An archived method can't be edited, set as default or used in a new expense, but the pending expenses that point to it can still be paid. A wallet can't be deleted while a non-archived method uses it, so `DeleteWalletHandler` must load `Wallet.Methods`.
+Archiving a payment method removes the default mark, and reactivating doesn't restore it. An archived method can't be edited, set as default or used in a new expense, but the pending expenses that point to it can still be paid.
+
+A wallet can only be archived with a zero balance and while no active method uses it, so `ArchiveWalletHandler`, and any query that calls `Wallet.CanBeArchived()`, must load `Wallet.Methods`. Reactivating a wallet doesn't reactivate its methods.
 
 ## Payment method types
 
-- `PaymentMethodType` says when the money leaves, and it can't change after creation. An `Immediate` method requires a wallet and has no billing cycle; a `Credit` one requires a `BillingCycle` and has no wallet. `PaymentMethod` checks these combinations; the validators only check formats and ranges.
+- `PaymentMethodType` says when the money leaves, and it can't change after creation. An `Immediate` method requires a `Daily`, non-archived wallet and has no billing cycle; a `Credit` one requires a `BillingCycle` and has no wallet. `PaymentMethod` checks these combinations; the validators only check formats and ranges.
 - `CreateExpenseTransactionHandler` pays an `Immediate` expense from the method's wallet in the same save, and leaves a `Credit` one pending. The client doesn't say whether an expense is paid. Undoing the payment of an `Immediate` expense is refused (`TransactionErrors.ImmediatePaymentNotReversible`).
 - `BillingCycle.GetMaxPaymentDate` calculates the max payment date of a credit expense: both days move to the last day of a shorter month, and a purchase on the cutoff day belongs to the next period.
 
-## Wallet balances
+## Wallets
 
-A wallet holds two balances, `AvailableAmount` and `SavingsAmount`; `TotalAmount` is computed (and `Ignore`d by EF). Every balance change goes through a `Wallet` method that also appends a `WalletHistory` operation, so the history explains the balance. Never change a balance without its history entry.
+- `WalletType` says what the money is for, and it can't change after creation. A `Daily` wallet pays expenses and may allow a negative balance; it has no purpose. A `Savings` one requires a `SavingsPurpose`, never goes below zero and can't pay (`WalletErrors.SavingsCannotPay`), but it receives income and transfers.
+- A wallet holds a single `Balance`. Every change goes through a `Wallet` method that also appends a `WalletHistory` operation with a **signed** amount, so the sum of the history is always the balance. Never change the balance without its history entry.
+- Setting money aside is a transfer to a savings wallet: `TransferTo` changes both wallets and gives each one an operation that points to the other (`CounterpartWalletId`). There is no `Transfer` entity; a wrong transfer is corrected with the opposite one.
+- `AdjustBalance` sets the real balance and records the difference. Neither transfers nor adjustments create transactions or events, so they don't count as income or expense.
 
 ## Users, passwords and tokens
 
@@ -56,4 +61,4 @@
 
 ## Domain events
 
-`sealed class` inheriting `DomainEvent`, suffix `Event`, all of an aggregate's events in `{Entity}DomainEvents.cs`. `Users` is the exception: one file per event in `Users/Events/` (namespace `Aurora.Coinly.Domain.Users.Events`), named `User...DomainEvent`. Carry ids and simple values (`Guid`, `DateOnly`, `bool`, `Money`), never entities: `BudgetUpdatedEvent(Budget budget)` is the existing exception and shouldn't be copied. See `domain-events-outbox.md`.
+`sealed class` inheriting `DomainEvent`, suffix `Event`, one file per event in `{Aggregate}/Events/` (namespace `Aurora.Coinly.Domain.{Aggregate}.Events`), as `Users` does. `Transactions` and `Budgets` still keep theirs in a single `{Entity}DomainEvents.cs`: move them when you change the aggregate, knowing that a new namespace breaks the pending outbox messages of that event. Carry ids and simple values (`Guid`, `DateOnly`, `bool`, `Money`), never entities: `BudgetUpdatedEvent(Budget budget)` is the existing exception and shouldn't be copied. See `domain-events-outbox.md`.
````

`.claude/rules/ef-core-queries.md` (cambios):

````diff
@@ -15,7 +15,7 @@
 - Every handler that reads or mutates user data filters by `x.UserId == userContext.UserId` in the same predicate that selects the row: `SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, ...)`.
 - No match → `{Entity}Errors.NotFound` (404). A row that exists but belongs to someone else is indistinguishable from one that doesn't exist; never return a "forbidden" error that would confirm it.
 - An id that arrives in a command and points at *another* aggregate (`CategoryId`, `PaymentMethodId`, `WalletId` in a transaction) is loaded with the same filter before it's used, so a user can't attach another user's category.
-- Domain event handlers run in the outbox job with no `IUserContext`: the user id comes from the event payload (`WalletSavingsUpdatedEvent.UserId`), and the command they dispatch carries it explicitly (`UpdateSummarySavingsCommand.UserId`).
+- Domain event handlers run in the outbox job with no `IUserContext`: the user id comes from the event payload or from the entity it points to, and the command they dispatch never reads it from `IUserContext`.
 
 ## Parallel queries
 
@@ -26,7 +26,7 @@
 - **Never `Include` or project more than one collection per query.** Sibling collections become same-level `LEFT JOIN`s and the row count is their *product*, not their sum. Split them into separate queries, or use `AsSplitQuery()` when several collections genuinely must load together.
 - **Aggregate in SQL.** Totals and counts are computed inside the query (`GroupBy` + `Sum`, `Count(...)` inside a `Select`), never by loading entities and summing in memory. `Take`/`Skip` belong before `ToListAsync`, not after.
 - **Lists that grow without bound are projected, not materialized.** Loading full entities and mapping them to the response in memory is the existing style and is fine for a user's own wallets, categories or methods. Transactions and wallet history grow with every operation: project only the columns the model needs, and filter by a date range.
-- **Query handlers use `AsNoTracking()`.** Some existing get-by-id handlers (`GetWalletByIdHandler`) load tracked; that's wasted work but harmless. New ones don't.
+- **Query handlers use `AsNoTracking()`.** Some older get-by-id handlers load tracked; that's wasted work but harmless. New ones don't.
 - **Expression trees cannot contain `switch` expressions (CS8514)** or collection expressions (CS9175). Inside an `IQueryable` projection, use a ternary chain and `Array.Empty<T>()`.
 
 ## Raw SQL
````

`.claude/rules/health-and-observability.md` (cambios):

````diff
@@ -22,6 +22,7 @@
 - `LoggingBehavior` (Application) logs each command and query: `Information` on start and success; on failure, the error code and message at `Warning` for expected outcomes (validation, not found, conflict, unauthorized) and at `Error` only for `BaseErrorType.Failure`. It logs only the request's type name (`RequestName`), never its contents, so commands carrying passwords or tokens need no redacted `ToString()`. Keep it that way: logging the request object would put those secrets in Seq.
 - `PerformanceBehavior` (Application) logs a `Warning` "Long-running request {RequestName} ({ElapsedMilliseconds} milliseconds)" for any command or query over 500 ms, including one that ends in an exception. Search Seq by `RequestName`, the same property `LoggingBehavior` uses.
 - Unexpected exceptions go through `ValidationExceptionHandler` and `GlobalExceptionHandler` (`Api/Middlewares/`), registered with `AddExceptionHandler`; `AddProblemDetails` adds a `requestId` (the trace identifier) to every ProblemDetails. A 500 never carries the exception message.
+- A body or parameter that can't be read (malformed JSON, an enum value that doesn't exist) is a 400 in every environment: `AddErrorHandling` sets `RouteHandlerOptions.ThrowOnBadRequest = false`. With the default, Development throws and the answer is a 500.
 
 ## Swagger
 
````

`.claude/rules/startup-and-migrations.md` (cambios):

````diff
@@ -16,7 +16,7 @@
 - `Program.cs` calls `ApplyMigrationsAsync` (`Api/Extensions/MigrationServiceExtensions.cs`) only when the environment is Development or Staging. **Production does not migrate on startup**: a release with a migration needs it applied by hand (`dotnet ef database update`, or a generated script) before or with the deploy.
 - Because Staging migrates on startup, a broken migration takes the staging deploy down on its first request. Review migrations with the `code-reviewer` agent before merging into `staging`.
 - Migrations live in `Infrastructure/Database/Migrations/` (pass `--output-dir Database/Migrations`). The history table is `coinly.__EFMigrationsHistory`.
-- Migrations so far: `InitialMigration`, `IncreaseColorMaxLength`, `IncreaseEmailMaxLength`, `ReworkUsersAggregate`, `RedesignCategories` and `RedesignPaymentMethods`. `ReworkUsersAggregate` deletes every row of `user_tokens` (their raw tokens can't become hashes), so everyone logs in again after it runs. `RedesignCategories` is hand-edited with SQL: it creates a "General" subcategory per existing category and points every transaction to it, so staging keeps its data. `RedesignPaymentMethods` only changes the schema: existing payment methods become `Immediate`, through a hand-set default value, and its `Down` fails if there is any credit method, because `wallet_id` becomes required again. Don't edit an applied migration; add a new one.
+- Migrations so far: `InitialMigration`, `IncreaseColorMaxLength`, `IncreaseEmailMaxLength`, `ReworkUsersAggregate`, `RedesignCategories`, `RedesignPaymentMethods` and `RedesignWallets`. `ReworkUsersAggregate` deletes every row of `user_tokens` (their raw tokens can't become hashes), so everyone logs in again after it runs. `RedesignCategories` is hand-edited with SQL: it creates a "General" subcategory per existing category and points every transaction to it, so staging keeps its data. `RedesignPaymentMethods` only changes the schema: existing payment methods become `Immediate`, through a hand-set default value, and its `Down` fails if there is any credit method, because `wallet_id` becomes required again. `RedesignWallets` is hand-edited with SQL: it adds savings to the balance, makes every wallet `Daily`, archives the deleted ones, turns the history into signed amounts and deletes the pending outbox messages of the wallet events that no longer exist; its `Down` doesn't bring back the split between available and savings. Don't edit an applied migration; add a new one.
 - Generated migrations are committed as scaffolded. The `[**/Migrations/*.cs]` section at the end of `.editorconfig` turns off IDE0161 (block-scoped namespace) and CA1861 (constant arrays in `InsertData` and composite indexes) for them, so don't hand-edit a new migration to satisfy the analyzers.
 
 ## Configuration
````

`.claude/rules/unit-tests.md` (cambios):

````diff
@@ -41,7 +41,7 @@
 
 ## Naming
 
-- Domain: `{Method}_Should_{ExpectedBehavior}[_When{Condition}]`: `Create_Should_SetProperties`, `Delete_Should_Fail_WhenIsDeleted`.
+- Domain: `{Method}_Should_{ExpectedBehavior}[_When{Condition}]`: `Create_Should_SetProperties`, `Archive_Should_Fail_WhenIsAlreadyArchived`.
 - Application: one test class per handler or helper (`{Type}Tests`, `public sealed`), methods `Should_{ExpectedBehavior}_When_{Condition}`: `Should_ReturnUserNotFoundError_When_UserDoesNotExist`.
 
 Arrange-Act-Assert with the three comments in both projects.
````

`.claude/skills/create-feature/SKILL.md` (cambios):

````diff
@@ -71,6 +71,6 @@
 | Validator | `{UseCase}Validator` | `CreateWalletValidator` |
 | Response (get by id) | `{Entity}Response` in `GetById/` | `CategoryResponse` |
 | Response (list item) | `{Entity}SummaryResponse` in `GetList/` | `CategorySummaryResponse` |
-| Event handler | `{Effect}On{Event}EventHandler` | `UpdateSummaryOnSavingsAssignedEventHandler` |
+| Event handler | `{Effect}On{Event}EventHandler` | `UpdateSummaryOnTransactionPaidEventHandler` |
 | Endpoint | `{UseCase}.cs` in `Endpoints/{Feature}/` | `Endpoints/Wallets/CreateWallet.cs` |
 | Request | nested `internal sealed record {UseCase}Request` | inside the endpoint class |
````

`.claude/skills/create-feature/references/command-slice.md` (cambios):

````diff
@@ -256,11 +256,11 @@
     .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);
 
 // ❌ WRONG: business rule evaluated in the handler
-if (wallet.AvailableAmount < amount && !wallet.AllowNegative)
-    return Result.Fail(WalletErrors.UnableToAssignToSavings);
+if (source.Balance.Amount < command.Amount && !source.AllowNegative)
+    return Result.Fail(WalletErrors.InsufficientFunds);
 
 // ✅ CORRECT: the aggregate decides
-var result = wallet.AssignToSavings(amount, command.AssignedOn, dateTimeService.UtcNow);
+var result = source.TransferTo(destination, amount, command.TransferredOn, dateTimeService.UtcNow);
 if (!result.IsSuccessful)
 {
     return Result.Fail(result.Error);
````

`.claude/skills/create-feature/references/endpoint.md` (cambios):

````diff
@@ -10,12 +10,12 @@
 |---|---|---|---|
 | Create | `Create{Entity}` | POST | 201 Created |
 | Update | `Update{Entity}` | PUT | 202 Accepted |
-| Delete (soft) | `Delete{Entity}` | DELETE | 202 Accepted |
+| Archive / reactivate | `Archive{Entity}`, `Reactivate{Entity}` | PUT on its own segment | 202 Accepted |
 | State change | `{Verb}{Entity}` (`PayTransaction`, `SetDefaultPaymentMethod`) | PUT on its own segment | 202 Accepted |
 | Get by id | `Get{Entity}ById` | GET | 200 OK |
 | Get all | `Get{Entities}` | GET | 200 OK |
 
-Routes are lowercase plural (`wallets/{id}`, `wallets/{id}/assign/savings`, `methods/{id}/default`). The endpoint declares only the resource segment; the `aurora/coinly/` prefix is applied centrally by the route group in `Program.cs`.
+Routes are lowercase plural (`wallets/{id}`, `wallets/{id}/archive`, `methods/{id}/default`). The endpoint declares only the resource segment; the `aurora/coinly/` prefix is applied centrally by the route group in `Program.cs`.
 
 ## Create — POST
 
@@ -119,23 +119,23 @@
 
 The id comes from the route, never from the body — that removes any route/body mismatch.
 
-## Delete — DELETE
+## Archive — PUT
 
-Deletes are soft: the command calls `{entity}.Delete(dateTimeService.UtcNow)`, which sets `IsDeleted`/`DeletedOnUtc`.
+Nothing is deleted: the command calls `{entity}.Archive(dateTimeService.UtcNow)`, which sets `IsArchived`/`ArchivedOnUtc`. `Reactivate{Entity}` is the same endpoint on the `reactivate` segment.
 
 ```csharp
-public sealed class Delete{Entity} : IBaseEndpoint
+public sealed class Archive{Entity} : IBaseEndpoint
 {
     public void MapEndpoint(IEndpointRouteBuilder app)
     {
-        app.MapDelete(
-            "{feature}/{id}",
+        app.MapPut(
+            "{feature}/{id}/archive",
             async (
                 Guid id,
-                ICommandHandler<Delete{Entity}Command> handler,
+                ICommandHandler<Archive{Entity}Command> handler,
                 CancellationToken cancellationToken) =>
             {
-                var command = new Delete{Entity}Command(id);
+                var command = new Archive{Entity}Command(id);
 
                 Result result = await handler.Handle(command, cancellationToken);
 
@@ -144,7 +144,7 @@
                     ApiResponses.Problem);
             })
             .RequireAuthorization()
-            .WithName("Delete{Entity}")
+            .WithName("Archive{Entity}")
             .WithTags(EndpointTags.{Feature})
             .Produces(StatusCodes.Status202Accepted)
             .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
@@ -200,11 +200,11 @@
         app.MapGet(
             "{feature}",
             async (
-                [FromQuery(Name = "deleted")] bool showDeleted,
                 IQueryHandler<Get{Entity}ListQuery, IReadOnlyCollection<{Entity}SummaryResponse>> handler,
-                CancellationToken cancellationToken) =>
+                CancellationToken cancellationToken,
+                [FromQuery(Name = "archived")] bool showArchived = false) =>
             {
-                var query = new Get{Entity}ListQuery(showDeleted);
+                var query = new Get{Entity}ListQuery(showArchived);
 
                 Result<IReadOnlyCollection<{Entity}SummaryResponse>> result = await handler.Handle(query, cancellationToken);
 
````

`.claude/skills/create-feature/references/query-slice.md` (cambios):

````diff
@@ -14,7 +14,7 @@
     └── {Entity}SummaryResponse.cs       ← one item of the list, with its nested records
 ```
 
-`Users/GetUserById` (`UserProfileResponse`) and `Categories/GetById` and `GetList` (`CategoryResponse`, `CategorySummaryResponse`) follow this shape. Wallets, Methods, Transactions, Budgets, Summary and Dashboard still return a `{Entity}Model` shared one level up, with a `ToModel()` extension: move a feature to per-use-case responses when you change its queries, not in an unrelated change. A record nested in an older model keeps the `Model` suffix of its folder (`BudgetCategoryModel`, `TransactionCategoryModel`).
+`Users/GetUserById` (`UserProfileResponse`), and `GetById` and `GetList` of Categories, Methods and Wallets (`CategoryResponse`, `CategorySummaryResponse`) follow this shape. Transactions, Budgets, Summary and Dashboard still return a `{Entity}Model` shared one level up, with a `ToModel()` extension: move a feature to per-use-case responses when you change its queries, not in an unrelated change. A record nested in an older model keeps the `Model` suffix of its folder (`BudgetCategoryModel`, `TransactionCategoryModel`).
 
 **Queries are validated like commands.** `ValidationBehavior.QueryHandler<,>` decorates `IQueryHandler<,>` (`Application/DependencyInjection.cs`), so a `{UseCase}Validator` runs before the handler and a failure returns a `ValidationError` (400). Write one only when the query has input rules beyond route constraints and model binding (`GetWalletHistoryValidator`: `DateTo >= DateFrom`). A handler that builds a value object still checks the factory's `Result` (`DateRange.Create`).
 
@@ -38,7 +38,7 @@
     [property: JsonConverter(typeof(JsonStringEnumConverter))]
     {Entity}Type Type,
     string Color,
-    bool IsDeleted,
+    bool IsArchived,
     string? Notes,
     IReadOnlyCollection<{ChildEntity}Response> {ChildEntities});
 
@@ -92,7 +92,7 @@
             {entity}.Amount.Amount,
             {entity}.Type,
             {entity}.Color.Value,
-            {entity}.IsDeleted,
+            {entity}.IsArchived,
             {entity}.Notes,
             [.. {entity}.{ChildEntities}.Select(x => new {ChildEntity}Response(x.Id, x.Amount.Amount))]);
     }
@@ -107,7 +107,7 @@
 // src/Aurora.Coinly.Application/{Feature}/GetList/Get{Entity}ListQuery.cs
 namespace Aurora.Coinly.Application.{Feature}.GetList;
 
-public sealed record Get{Entity}ListQuery(bool ShowDeleted) : IQuery<IReadOnlyCollection<{Entity}SummaryResponse>>;
+public sealed record Get{Entity}ListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<{Entity}SummaryResponse>>;
 ```
 
 ```csharp
@@ -128,9 +128,9 @@
             .Where(x => x.UserId == userContext.UserId)
             .AsNoTracking();
 
-        if (!query.ShowDeleted)
+        if (!query.ShowArchived)
         {
-            {entities}Query = {entities}Query.Where(x => !x.IsDeleted);
+            {entities}Query = {entities}Query.Where(x => !x.IsArchived);
         }
 
         List<{Entity}> {entities} = await {entities}Query
@@ -148,7 +148,7 @@
         {entity}.Amount.Amount,
         {entity}.Type,
         {entity}.Color.Value,
-        {entity}.IsDeleted,
+        {entity}.IsArchived,
         {entity}.Notes);
 }
 ```
@@ -192,10 +192,10 @@
 public sealed record Get{Entity}ByIdQuery(Guid Id) : IQuery<{Entity}Response>;
 
 // ❌ WRONG: a new model shared by the feature's queries, or reusing another use case's response
-public sealed record Get{Entity}ListQuery(bool ShowDeleted) : IQuery<IReadOnlyCollection<{Entity}Response>>;
+public sealed record Get{Entity}ListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<{Entity}Response>>;
 
 // ✅ CORRECT: the list owns its summary
-public sealed record Get{Entity}ListQuery(bool ShowDeleted) : IQuery<IReadOnlyCollection<{Entity}SummaryResponse>>;
+public sealed record Get{Entity}ListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<{Entity}SummaryResponse>>;
 
 // ❌ WRONG: string interpolation into SQL
 string sql = $"SELECT * FROM coinly.wallets WHERE name = '{query.Name}'";
````

`.claude/skills/domain-entity/SKILL.md` (cambios):

````diff
@@ -14,7 +14,7 @@
 
 1. **Classify what you are writing.** Aggregate root, child entity, or value object. See the table below.
 2. **Write the domain type** → `src/Aurora.Coinly.Domain/{Aggregate}/`. Templates: [references/aggregate-root.md](references/aggregate-root.md) and [references/value-objects.md](references/value-objects.md).
-3. **Write the error catalog and domain events** → `{Entity}Errors.cs` and `{Entity}DomainEvents.cs`. Template: [references/errors-and-events.md](references/errors-and-events.md).
+3. **Write the error catalog and domain events** → `{Entity}Errors.cs` and one `Events/{Entity}{Change}Event.cs` per event. Template: [references/errors-and-events.md](references/errors-and-events.md).
 4. **Write the EF configuration** → `src/Aurora.Coinly.Infrastructure/Configurations/{Entity}Configuration.cs`. Template: [references/ef-configuration.md](references/ef-configuration.md). Let *Persistence consequences* below drive what it must contain.
 5. **Register the DbSet** — add `DbSet<{Entity}> {Plural}` to **both** `Application/Abstractions/Data/ICoinlyDbContext.cs` and `Infrastructure/Database/ApplicationDbContext.cs`.
 6. **Register the namespace** — a new aggregate folder gets a `global using Aurora.Coinly.Domain.{Aggregate};` in `Application/GlobalUsings.cs` (and in the test project's `GlobalUsings.cs` when tests use it).
@@ -39,8 +39,8 @@
 |---------|---------|-----------|---------|
 | Aggregate root | Entry point for the aggregate | `BaseEntity` | `Wallet`, `Budget`, `Transaction` |
 | Child entity | Part of an aggregate, changed only through the root | none | `WalletHistory`, `BudgetPeriod`, `BudgetTransaction` |
-| Value object | Immutable, no identity | `IValueObject` (`sealed record`) | `Money`, `Currency`, `Color`, `DateRange`, `Email`, `Password` |
-| Domain event | Signals a state change other aggregates react to | `DomainEvent` | `WalletSavingsUpdatedEvent` |
+| Value object | Immutable, no identity | `IValueObject` (`sealed record`) | `Money`, `Currency`, `Color`, `Icon`, `DateRange`, `Email`, `Password` |
+| Domain event | Signals a state change other aggregates react to | `DomainEvent` | `TransactionPaidEvent` |
 
 Child entities don't inherit `BaseEntity`: they raise no events, declare their own `Guid Id`, and have an `internal static Create(...)` so only the root can build them. They assign their own `Id` with `Guid.NewGuid()`, because EF never generates keys (see [aggregate-root.md](references/aggregate-root.md#child-entity)). The architecture tests don't select child entities, so nothing checks a child's shape: follow `Subcategory` or `UserToken`.
 
@@ -52,7 +52,8 @@
 src/Aurora.Coinly.Domain/{Aggregate}/
 ├── {Entity}.cs                    # Aggregate root
 ├── {Entity}Errors.cs              # Typed errors
-├── {Entity}DomainEvents.cs        # All events of the aggregate (one file)
+├── Events/                        # Domain events, one file each
+│   └── {Entity}CreatedEvent.cs
 ├── {ChildEntity}.cs               # Child entity (if applicable)
 └── {Entity}Status.cs              # Enumerations owned by this aggregate
 ```
@@ -69,7 +70,7 @@
 - **Collections are private fields** exposed as `IReadOnlyCollection<T>` with `.AsReadOnly()`.
 - **Every record belongs to a user.** Aggregate roots carry `Guid UserId`, set in `Create` from `userContext.UserId`; handlers filter by it.
 - **Timestamps are parameters** (`DateTime createdOnUtc`, `DateOnly assignedOn`), never `DateTime.UtcNow` inside the entity. That keeps domain tests deterministic.
-- **Soft delete** — deletable aggregates have `IsDeleted` / `DeletedOnUtc` and a `Delete(DateTime deletedOnUtc)` method that fails with `{Entity}Errors.IsDeleted` when already deleted; other mutators refuse to act on a deleted entity the same way.
+- **Archive, don't delete** — aggregates that can be retired have `IsArchived` / `ArchivedOnUtc`, an `Archive(DateTime archivedOnUtc)` method and a `Reactivate(DateTime updatedOnUtc)` one. `Archive` and the other mutators fail with `{Entity}Errors.IsArchived` on an archived entity; `Reactivate` fails with `{Entity}Errors.IsNotArchived` on an active one.
 - **Errors are `BaseError`**, built with `BaseError.Validation/NotFound/Conflict/Failure`. Codes are `"{Entity}.{Reason}"`, singular entity: `"Wallet.NotFound"`.
 - **Entities stay persistence-ignorant** — no EF attributes in Domain.
 
@@ -83,7 +84,7 @@
 | `Money` property | `OwnsOne(x => x.Amount, y => { y.Property(m => m.Amount).HasColumnName("amount").HasMoneyColumnType(); y.Property(m => m.Currency).HasConversion(c => c.Code, code => Currency.FromCode(code)).HasMaxLength(3); })` |
 | `Color` property | `OwnsOne(x => x.Color, y => y.Property(c => c.Value).HasColumnName("color").HasMaxLength(Color.MaxLength))` |
 | Enum property | `HasConversion<string>().HasMaxLength(40)` |
-| Computed property (`TotalAmount`) | `builder.Ignore(x => x.TotalAmount)` |
+| Computed property (`{Computed}`) | `builder.Ignore(x => x.{Computed})` |
 | `UserId` on a new aggregate root | `builder.HasIndex(x => x.UserId)`, since every query filters on it (existing tables have none yet) |
 
 ## Notes
````

`.claude/skills/domain-entity/references/aggregate-root.md` (cambios):

````diff
@@ -28,10 +28,10 @@
     public Money TargetAmount { get; private set; }
     public Color Color { get; private set; }
     public string? Notes { get; private set; }
-    public bool IsDeleted { get; private set; }
+    public bool IsArchived { get; private set; }
     public DateTime CreatedOnUtc { get; private set; }
     public DateTime? UpdatedOnUtc { get; private set; }
-    public DateTime? DeletedOnUtc { get; private set; }
+    public DateTime? ArchivedOnUtc { get; private set; }
     public IReadOnlyCollection<{ChildEntity}> {ChildEntities} => _{childEntities}.AsReadOnly();
 
     // ═══════════════════════════════════════════════════════════════
@@ -55,7 +55,7 @@
         TargetAmount = targetAmount;
         Color = color;
         Notes = notes;
-        IsDeleted = false;
+        IsArchived = false;
         CreatedOnUtc = createdOnUtc;
     }
 
@@ -106,9 +106,9 @@
         string? notes,
         DateTime updatedOnUtc)
     {
-        if (IsDeleted)
+        if (IsArchived)
         {
-            return Result.Fail<{Entity}>({Entity}Errors.IsDeleted);
+            return Result.Fail<{Entity}>({Entity}Errors.IsArchived);
         }
 
         BaseError? nameError = ValidateName(name);
@@ -125,15 +125,29 @@
         return this;
     }
 
-    public Result<{Entity}> Delete(DateTime deletedOnUtc)
+    public Result<{Entity}> Archive(DateTime archivedOnUtc)
     {
-        if (IsDeleted)
+        if (IsArchived)
         {
-            return Result.Fail<{Entity}>({Entity}Errors.IsDeleted);
+            return Result.Fail<{Entity}>({Entity}Errors.IsArchived);
         }
 
-        IsDeleted = true;
-        DeletedOnUtc = deletedOnUtc;
+        IsArchived = true;
+        ArchivedOnUtc = archivedOnUtc;
+
+        return this;
+    }
+
+    public Result<{Entity}> Reactivate(DateTime updatedOnUtc)
+    {
+        if (!IsArchived)
+        {
+            return Result.Fail<{Entity}>({Entity}Errors.IsNotArchived);
+        }
+
+        IsArchived = false;
+        ArchivedOnUtc = null;
+        UpdatedOnUtc = updatedOnUtc;
 
         return this;
     }
@@ -144,9 +158,9 @@
     public Result<{Entity}> Add{ChildEntity}(Money amount, DateOnly date, DateTime createdOnUtc)
     {
         // Invariants that need the aggregate's state are checked HERE, in the root
-        if (IsDeleted)
+        if (IsArchived)
         {
-            return Result.Fail<{Entity}>({Entity}Errors.IsDeleted);
+            return Result.Fail<{Entity}>({Entity}Errors.IsArchived);
         }
 
         if (amount.Currency != TargetAmount.Currency)
@@ -180,7 +194,7 @@
 
 ### Existing entities
 
-`User`, `UserToken`, `Category`, `Subcategory` and `PaymentMethod` follow this shape. `Wallet`, `Budget`, `Transaction`, `MonthlySummary` and their children still build through the parameterless constructor with an object initializer. Move one to this shape when you change its factory, not in an unrelated change.
+`User`, `UserToken`, `Category`, `Subcategory`, `PaymentMethod`, `Wallet` and `WalletHistory` follow this shape. `Budget`, `Transaction`, `MonthlySummary` and their children still build through the parameterless constructor with an object initializer. Move one to this shape when you change its factory, not in an unrelated change.
 
 ## Child entity
 
@@ -249,18 +263,18 @@
 }
 
 // ❌ WRONG: Public constructor with all parameters
-public Wallet(Guid userId, string name, Money amount, ...)
+public Wallet(Guid userId, string name, Money initialBalance, ...)
 
 // ✅ CORRECT: Private constructor + static factory
-public static Wallet Create(Guid userId, string name, Money amount, ...)
+public static Result<Wallet> Create(Guid userId, string name, Money initialBalance, ...)
 
 // ❌ WRONG: Throwing for an expected business failure
-if (IsDeleted) throw new InvalidOperationException("Wallet is deleted");
+if (IsArchived) throw new InvalidOperationException("Wallet is archived");
 
 // ✅ CORRECT: Return Result
-if (IsDeleted)
+if (IsArchived)
 {
-    return Result.Fail<Wallet>(WalletErrors.IsDeleted);
+    return Result.Fail<Wallet>(WalletErrors.IsArchived);
 }
 
 // ❌ WRONG: Building through the EF Core constructor with an object initializer
````

`.claude/skills/domain-entity/references/ef-configuration.md` (cambios):

````diff
@@ -104,10 +104,10 @@
 Configured as owned types, flattened into the parent table:
 
 ```csharp
-builder.OwnsOne(x => x.AvailableAmount, y =>
+builder.OwnsOne(x => x.Balance, y =>
 {
     y.Property(x => x.Amount)
-        .HasColumnName("available_amount")
+        .HasColumnName("balance")
         .HasMoneyColumnType();
 
     y.Property(x => x.Currency)
@@ -151,7 +151,7 @@
 
 ```csharp
 // Computed property that must not be persisted
-builder.Ignore(x => x.TotalAmount);
+builder.Ignore(x => x.{Computed});
 ```
 
 ## Complete example
````

`.claude/skills/domain-entity/references/errors-and-events.md` (cambios):

````diff
@@ -29,9 +29,13 @@
         "{Entity}.NotFound",
         "The {entity} with the specified identifier was not found");
 
-    public static readonly BaseError IsDeleted = BaseError.Validation(
-        "{Entity}.IsDeleted",
-        "The {entity} is already deleted");
+    public static readonly BaseError IsArchived = BaseError.Validation(
+        "{Entity}.IsArchived",
+        "The {entity} is archived");
+
+    public static readonly BaseError IsNotArchived = BaseError.Validation(
+        "{Entity}.IsNotArchived",
+        "The {entity} is not archived");
 
     public static readonly BaseError CurrenciesNotMatch = BaseError.Validation(
         "{Entity}.CurrenciesNotMatch",
@@ -45,19 +49,24 @@
 
 ## Domain events
 
-All events of an aggregate live in **one file**, `{Entity}DomainEvents.cs`, next to the entity (`WalletDomainEvents.cs`, `TransactionDomainEvents.cs`). `Users` is the exception, with one file per event in `Users/Events/` (`UserCreatedDomainEvent`, `UserTokenIssuedDomainEvent`...); follow the aggregate you're in. Each is a `sealed class` inheriting `DomainEvent`, which supplies `Id` and `OccurredOnUtc`. The name ends with `Event` — the architecture tests check both.
+Each event has **its own file** in the `Events/` folder of its aggregate, with the matching namespace (`Users/Events/UserCreatedDomainEvent.cs`). `Transactions` and `Budgets` still keep theirs in a single `{Entity}DomainEvents.cs`; move them when you change the aggregate, because a new namespace breaks the pending outbox messages of that event. Each is a `sealed class` inheriting `DomainEvent`, which supplies `Id` and `OccurredOnUtc`. The name ends with `Event` — the architecture tests check both.
 
 Events carry **ids and simple values, never entity instances**. The event is serialized into the outbox and read back later, possibly after the entity changed; an entity in the payload is a stale snapshot and drags its whole graph into the JSON. (`BudgetUpdatedEvent(Budget budget)` predates this rule; don't copy it.)
 
 ```csharp
-// src/Aurora.Coinly.Domain/{Aggregate}/{Entity}DomainEvents.cs
-namespace Aurora.Coinly.Domain.{Aggregate};
+// src/Aurora.Coinly.Domain/{Aggregate}/Events/{Entity}CreatedEvent.cs
+namespace Aurora.Coinly.Domain.{Aggregate}.Events;
 
 public sealed class {Entity}CreatedEvent(Guid {entity}Id, Guid userId) : DomainEvent
 {
     public Guid {Entity}Id { get; init; } = {entity}Id;
     public Guid UserId { get; init; } = userId;
 }
+```
+
+```csharp
+// src/Aurora.Coinly.Domain/{Aggregate}/Events/{Entity}AmountChangedEvent.cs
+namespace Aurora.Coinly.Domain.{Aggregate}.Events;
 
 public sealed class {Entity}AmountChangedEvent(Guid {entity}Id, Guid userId, Money amount, DateOnly changedOn) : DomainEvent
 {
@@ -68,7 +77,7 @@
 }
 ```
 
-Carry the `UserId` whenever the handler will need it: event handlers run inside the outbox job, where there is no `IUserContext`. Small value objects like `Money` are fine (`WalletSavingsUpdatedEvent` carries one).
+Carry the `UserId` whenever the handler will need it: event handlers run inside the outbox job, where there is no `IUserContext`. Small value objects like `Money` are fine.
 
 ## How events get published
 
````

`.claude/skills/domain-entity/references/value-objects.md` (cambios):

````diff
@@ -1,6 +1,6 @@
 # Value objects
 
-Value objects are `sealed record` (structural equality) and immutable. They live in `Domain/Shared/` when they're shared across aggregates (`Money`, `Currency`, `Color`, `DateRange`); one that belongs to a single aggregate (like `Email` and `Password`) lives in that aggregate's folder.
+Value objects are `sealed record` (structural equality) and immutable. They live in `Domain/Shared/` when they're shared across aggregates (`Money`, `Currency`, `Color`, `Icon`, `DateRange`); one that belongs to a single aggregate (like `Email` and `Password`) lives in that aggregate's folder.
 
 Every value object implements the empty marker `IValueObject` (`Domain/Abstractions/IValueObject.cs`). It declares no members; it only lets the architecture tests find value objects (`DomainLayerTests`):
 
@@ -15,8 +15,9 @@
 | Value object | Shape | Built with |
 |---|---|---|
 | `Money` | positional record `(decimal Amount, Currency Currency)` with arithmetic and comparison operators; mixing currencies throws | `new Money(amount, currency)`, `Money.Zero(currency)` |
-| `Currency` | closed set of known currencies (`Currency.All`, `Currency.Usd`, `Currency.Default`); travels in the `Money` of `WalletSavingsUpdatedEvent`, rebuilt by the outbox's `ValueObjectContractResolver` through its private constructor | `Currency.FromCode("USD")` |
+| `Currency` | closed set of known currencies (`Currency.All`, `Currency.Usd`, `Currency.Default`); if it travels in an event, it is rebuilt by the outbox's `ValueObjectContractResolver` through its private constructor | `Currency.FromCode("USD")` |
 | `Color` | free text in `Value` (`"#FF5733"`, `"blue"`, a design token), trimmed, case kept, at most `Color.MaxLength` (20) characters; no format check | `Color.Create("#FF5733")` → `Result<Color>` (`ColorErrors`) |
+| `Icon` | name of an icon of the frontend (lowercase kebab-case, up to `Icon.MaxLength`) | `Icon.Create("wallet")` → `Result<Icon>` (`IconErrors`) |
 | `DateRange` | `Start`/`End` dates, start on or before end | `DateRange.Create(start, end)` → `Result<DateRange>` (`DateRangeErrors`) |
 | `Email` | trimmed and lowercased address in `Value`, at most `Email.MaxLength` (255) characters; `MailAddress` must parse it back to the same string (no `"Name <a@b.com>"`) and the host needs a dot | `Email.Create(value)` → `Result<Email>` (`EmailErrors`) |
 | `Password` | the password **hash** in `Hash` (8–500 characters), never the plain password; the handler hashes with `IPasswordHasher` first, and plain-password rules live in the validators | `Password.Create(hash)` → `Result<Password>` (`PasswordErrors`) |
````

`.claude/skills/unit-testing/SKILL.md` (cambios):

````diff
@@ -1,7 +1,7 @@
 ---
 name: unit-testing
 description: Generates unit tests for the Domain layer with xUnit and AwesomeAssertions — entity invariants, state transitions, domain events, value objects and domain services. Use when the user asks to write, fix, or extend tests, wants coverage for a new entity or domain method, reports a failing test, or after adding domain logic that needs regression coverage.
-argument-hint: <what to test, e.g. "Wallet.AssignToSavings" or "the Budget period rules">
+argument-hint: <what to test, e.g. "Wallet.TransferTo" or "the Budget period rules">
 ---
 
 # Unit Testing Skill – Domain Layer
@@ -42,7 +42,7 @@
 | Item | Convention | Example |
 |------|------------|---------|
 | Test class | `{Entity}Tests`, inheriting `BaseTest` | `WalletTests : BaseTest` |
-| Test method | `{Method}_Should_{ExpectedBehavior}[_When{Condition}]` | `Create_Should_SetProperties`, `Update_Should_Fail_WhenIsDeleted` |
+| Test method | `{Method}_Should_{ExpectedBehavior}[_When{Condition}]` | `Create_Should_SetProperties`, `Update_Should_Fail_WhenIsArchived` |
 | Data class | `internal static class {Entity}Data` | `WalletData` |
 | Variables | camelCase | `wallet`, `result` |
 
@@ -50,7 +50,7 @@
 
 ## Test data
 
-Build real instances through their factory methods, from a static data class. This is `Wallets/WalletData.cs` with the fixed `OpenedOn`/`CreatedOnUtc` constants recommended below (the current file passes `DateTime.UtcNow`):
+Build real instances through their factory methods, from a static data class. This is a shortened `Wallets/WalletData.cs`:
 
 ```csharp
 namespace Aurora.Coinly.Domain.UnitTests.Wallets;
@@ -58,9 +58,8 @@
 internal static class WalletData
 {
     public const string Name = "Name of the wallet";
-    public static readonly Money AvailableAmount = new(100.0m, Currency.Usd);
-    public const WalletType Type = WalletType.Cash;
-    public const bool AllowNegative = false;
+    public static readonly Money InitialBalance = new(100.0m, Currency.Usd);
+    public static readonly Icon Icon = Icon.Create("landmark").Value;
     public static readonly Color Color = Color.Create("#000000").Value;
     public const string? Notes = "Notes of the wallet";
     public static readonly DateOnly OpenedOn = new(2026, 1, 1);
@@ -69,19 +68,21 @@
     public static Wallet GetWallet() => Wallet.Create(
         UserData.GetUser().Id,
         Name,
-        AvailableAmount,
-        Type,
-        AllowNegative,
+        InitialBalance,
+        WalletType.Daily,
+        null,
+        false,
+        Icon,
         Color,
         Notes,
         OpenedOn,
-        CreatedOnUtc);
+        CreatedOnUtc).Value;
 }
 ```
 
 - **Prefer fixed dates** for new fixtures — `new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)`, `new DateOnly(2026, 1, 1)` — exposed as constants on the data class. Existing fixtures still pass `DateTime.UtcNow`; that works because domain methods take the timestamp as a parameter, but a test that asserts a date or crosses a month boundary must use a fixed one.
 - Value objects come from their real factories: `Color.Create("#000000").Value` (the factory returns `Result<Color>`), `new Money(100m, Currency.Usd)`. Their own tests (`ColorTests`, `DateRangeTests`, `EmailTests`, `PasswordTests`) assert both the success and each `{ValueObject}Errors` failure.
-- Entities reach a non-initial state by calling the aggregate's own methods (`wallet.Delete(...)`), never by mutation.
+- Entities reach a non-initial state by calling the aggregate's own methods (`wallet.Archive(...)`), never by mutation.
 - Data classes may depend on each other across aggregates (`WalletData` uses `UserData`). Aggregate namespaces are in `GlobalUsings.cs`; the test-side data namespaces (`Aurora.Coinly.Domain.UnitTests.Users`) are imported per file.
 
 ## Rules
@@ -92,18 +93,18 @@
 
 ```csharp
 [Fact]
-public void Update_Should_Fail_WhenIsDeleted()
+public void Update_Should_Fail_WhenIsArchived()
 {
     // Arrange
-    var wallet = WalletData.GetWallet();
-    wallet.Delete(WalletData.CreatedOnUtc);
+    var wallet = WalletData.GetEmptyWallet();
+    wallet.Archive(WalletData.CreatedOnUtc);
 
     // Act
-    var result = wallet.Update(WalletData.Name, true, WalletData.Color, null, WalletData.CreatedOnUtc);
+    var result = wallet.Update(WalletData.Name, null, true, WalletData.Icon, WalletData.Color, null, WalletData.CreatedOnUtc);
 
     // Assert
     result.IsSuccessful.Should().BeFalse();
-    result.Error.Should().Be(WalletErrors.IsDeleted);
+    result.Error.Should().Be(WalletErrors.IsArchived);
 }
 ```
 
@@ -113,7 +114,7 @@
 
 ```csharp
 result.IsSuccessful.Should().BeFalse();
-result.Error.Should().Be(WalletErrors.UnableToAssignToSavings);
+result.Error.Should().Be(WalletErrors.InsufficientFunds);
 ```
 
 ### 3. Domain events
@@ -121,14 +122,12 @@
 `AssertDomainEventWasPublished<T>(entity)` (from `BaseTest`) asserts the event exists and is unique, then returns it — use the return value to check the payload:
 
 ```csharp
-var result = wallet.AssignToSavings(amount, assignedOn, updatedOnUtc);
+var result = transaction.Pay(wallet, paymentDate, updatedOnUtc);
 
 result.IsSuccessful.Should().BeTrue();
 
-var domainEvent = AssertDomainEventWasPublished<WalletSavingsUpdatedEvent>(wallet);
-domainEvent.WalletId.Should().Be(wallet.Id);
-domainEvent.Amount.Should().Be(amount);
-domainEvent.IsIncrement.Should().BeTrue();
+var domainEvent = AssertDomainEventWasPublished<TransactionPaidEvent>(transaction);
+domainEvent.TransactionId.Should().Be(transaction.Id);
 ```
 
 ### 4. No mocking
@@ -138,7 +137,7 @@
 ### 5. Value object equality
 
 ```csharp
-wallet.SavingsAmount.Should().Be(Money.Zero(WalletData.AvailableAmount.Currency));
+wallet.Balance.Should().Be(Money.Zero(WalletData.InitialBalance.Currency));
 ```
 
 ### 6. Money and currencies
````

`CLAUDE.md` (cambios):

````diff
@@ -58,8 +58,8 @@
 ### Domain model
 
 - Entities inherit `BaseEntity` (Guid `Id`, domain event list), are `sealed`, have a private parameterless ctor (for EF), and are constructed only through a `public static Create(...)` factory. Behavior lives on the entity and returns `Result`.
-- Value objects are `sealed record`s that implement the marker `IValueObject`: `Money`, `Currency`, `Color`, `DateRange` in `Domain/Shared`, `Icon` in `Domain/Categories`, `BillingCycle` in `Domain/Methods`, and `Email` and `Password` in `Domain/Users`.
-- Domain events derive from `DomainEvent`, are `sealed`, and end with `Event` (e.g. `WalletSavingsUpdatedEvent`, defined in `XxxDomainEvents.cs`; `Users` keeps one file per event in `Users/Events/`).
+- Value objects are `sealed record`s that implement the marker `IValueObject`: `Money`, `Currency`, `Color`, `Icon`, `DateRange` in `Domain/Shared`, `BillingCycle` in `Domain/Methods`, and `Email` and `Password` in `Domain/Users`.
+- Domain events derive from `DomainEvent`, are `sealed`, and end with `Event` (e.g. `TransactionPaidEvent`). They go in the `Events/` folder of their aggregate, one file per event, as in `Users/Events/`. `Transactions` and `Budgets` still use a single `XxxDomainEvents.cs`; move them when you change the aggregate.
 - `BudgetPeriodService` is a domain service registered in Application DI.
 
 ### Domain events via Outbox
````

`README.md` (cambios):

````diff
@@ -58,12 +58,13 @@
 
 ### Wallets
 
-- **Wallet CRUD**: Create, list, get by ID, update, and delete (soft delete).
-- **Wallet types**: Bank, Cash, EMoney.
-- **Operation history**: Query history per wallet (`GET /wallets/{id}/history`).
-- **Transfers between wallets**: Move funds between wallets for the same user.
-- **Assign to available / savings**: Allocate balance to “available” or “savings” within a wallet.
-- Separate balances: available vs savings; total calculated automatically.
+- **Wallet management**: Create, list, get by ID, update, archive, and reactivate. Each wallet has a single balance.
+- **Wallet types**: Daily (cash, bank accounts, digital wallets used to pay) or Savings (money set aside, with a purpose: emergency fund, occasional expenses, a specific goal, long term, or general).
+- Savings wallets receive income and transfers, but can't pay expenses, back an immediate payment method, or go below zero.
+- **Transfers between wallets** (`POST /aurora/coinly/wallets/transfer`): Move money between two wallets with the same currency. Setting money aside is a transfer to a savings wallet.
+- **Balance adjustment** (`PUT /aurora/coinly/wallets/{id}/balance`): Set the real balance; the difference stays in the history. It doesn't count as income or expense.
+- **Operation history** (`GET /aurora/coinly/wallets/{id}/history`): Signed amount of each operation, with the other wallet in a transfer.
+- Only wallets with a zero balance and no active payment methods can be archived. Their history is kept.
 
 ### Transactions
 
@@ -101,13 +102,13 @@
 
 - **Unified dashboard** (`GET /aurora/coinly/dashboard`): Summary for the main UI.
   - Total balance.
-  - Summary cards: current vs previous month income, expenses, and savings (with % change).
-  - Monthly trends: last 12 months (income, expenses, savings).
+  - Summary cards: current vs previous month income and expenses (with % change).
+  - Monthly trends: last 12 months (income, expenses).
   - Expenses by category (top categories for the month).
   - Expenses by category group (top groups for the month).
   - Recent transactions.
   - Upcoming pending payments.
-  - List of active wallets with balances (available, savings, total).
+  - List of active wallets with their balance and type.
 
 ### User Profile
 
@@ -123,7 +124,7 @@
 
 - **Business validations**: Rules in domain and application layers.
 - **Error handling**: `Result<T>`, problem details, and global exception handlers.
-- **Domain events**: For side effects (e.g. summary updates when assigning to savings).
+- **Domain events**: For side effects (e.g. summary and budget updates when a transaction is paid).
 - **RESTful API** documented with Swagger and easy to consume.
 - **Observability**: OpenTelemetry (traces, metrics, logs) with OTLP (Seq in Docker).
 - **Architecture tests**: The test suite fails when a layer dependency or a naming convention is broken.
````

- [x] Buscar menciones que falten → sin resultados:

```bash
grep -rnE "AssignTo|AvailableAmount|SavingsAmount|WalletSavings|WalletBalanceUpdated|UpdateSummarySavings|IsDeleted|TotalAmount|showDeleted" .claude README.md CLAUDE.md --include=*.md
```

- [x] Ver pasar los tests: `dotnet test "Aurora Coinly.slnx"` → 483 tests, 0 fallos

- [x] Commit: `Document wallet types, transfers and archiving` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add .claude/agents/code-reviewer.md
git add .claude/rules/architecture-tests.md
git add .claude/rules/concurrency.md
git add .claude/rules/documentation.md
git add .claude/rules/domain-events-outbox.md
git add .claude/rules/domain-model.md
git add .claude/rules/ef-core-queries.md
git add .claude/rules/health-and-observability.md
git add .claude/rules/startup-and-migrations.md
git add .claude/rules/unit-tests.md
git add .claude/skills/create-feature/SKILL.md
git add .claude/skills/create-feature/references/command-slice.md
git add .claude/skills/create-feature/references/endpoint.md
git add .claude/skills/create-feature/references/query-slice.md
git add .claude/skills/domain-entity/SKILL.md
git add .claude/skills/domain-entity/references/aggregate-root.md
git add .claude/skills/domain-entity/references/ef-configuration.md
git add .claude/skills/domain-entity/references/errors-and-events.md
git add .claude/skills/domain-entity/references/value-objects.md
git add .claude/skills/unit-testing/SKILL.md
git add CLAUDE.md
git add README.md
git add docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md
git commit -m "Document wallet types, transfers and archiving"
```

## Verificación final

- [x] `dotnet test "Aurora Coinly.slnx"` sale con 0.
- [x] `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` no informa cambios.
- [x] Agente `code-reviewer` con la lista de ficheros de este plan, el spec y lo que queda fuera de alcance (concurrencia en `Wallet`, "deshacer pago", balance total que suma USD y EUR, disponible y ahorrado en el dashboard, anular transferencias, mover los eventos de `Transactions` y `Budgets`).
- [ ] Verificación manual con la API y la base desechable de las tareas 14 y 15, y las peticiones de `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (con `@host = http://localhost:5099/aurora/coinly` y ese token; no commitees ese cambio). Con el `Outbox__IntervalInSeconds=5` de la tarea 15, los efectos en el resumen y los presupuestos tardan unos segundos:
  - **Datos migrados:** `GET wallets?archived=true` muestra "Banco", "Efectivo" y "Vieja" con su saldo, y el historial de cada uno se puede leer.
  - **COI-9.1:** crear "Banco" (`Daily`, 500) → 201, y aparece en `GET wallets` y en `GET dashboard` con un solo saldo. Con propósito → 400 `Wallet.PurposeNotAllowed`; sin tipo o sin icono → 400 de validación.
  - **COI-9.2:** crear "Emergencia" (`Savings`, `EmergencyFund`) → 201. Sin propósito → 400 `Wallet.PurposeRequired`; con uno que no existe → 400; con `allowNegative: true` → 400 `Wallet.NegativeBalanceNotAllowed`.
  - **COI-9.3:** editar "Emergencia" → 202 y `GET wallets/{id}` devuelve lo nuevo. Con el token de otra persona, `GET` y `PUT` → 404.
  - **COI-9.4:** crear, editar o reactivar un método `Immediate` con "Emergencia" → 400 `Wallet.SavingsCannotPay`. Pagar desde ella un gasto a crédito → 400 y el gasto sigue `Pending`. Un ingreso en ella → 201 y su saldo sube.
  - **COI-9.5:** `POST categories/catalog` con una persona sin categorías → 13 categorías de gasto, sin "Ahorro e inversión", y "Bienes raíces" en "Finanzas e impuestos".
  - **COI-10.1:** transferir 200 de "Banco" a "Emergencia" → 201 y cambian los dos saldos. Unos segundos después, los ingresos y gastos de `GET dashboard` y los presupuestos siguen igual.
  - **COI-10.2 y COI-10.3:** sin saldo suficiente → 400 `Wallet.InsufficientFunds`; al mismo wallet → 400 `Wallet.SameWalletTransfer`; otra moneda → 400 `Wallet.CurrenciesNotMatch`; monto 0 o fecha futura → 400 de validación. Desde un wallet que permite saldo negativo → 201.
  - **COI-10.4:** renombrar "Emergencia" y consultar el historial de "Banco" → la transferencia muestra -200 y el nombre nuevo; el de "Emergencia" muestra 200 y "Banco".
  - **COI-10.5, COI-11.5 y COI-12.5:** con el token de otra persona, transferir, ver el historial, ajustar, archivar y reactivar → 404 `Wallet.NotFound`.
  - **COI-11.1 y COI-11.2:** ajustar el saldo con una nota → 202, y el historial muestra la diferencia con signo, la fecha y la nota. El resumen y los presupuestos no cambian.
  - **COI-11.3 y COI-11.4:** saldo negativo sin permiso, o en uno de ahorro → 400 `Wallet.NegativeBalanceNotAllowed`; con permiso → 202. El mismo saldo → 400 `Wallet.BalanceUnchanged`. `adjustedOn` de anteayer o de mañana (en UTC) → 400 de validación.
  - **COI-12.2:** archivar con saldo → 400 `Wallet.BalanceNotZero`. Con saldo cero y un método de contado activo → 400 `Wallet.HasActivePaymentMethods`. Los tests con dobles no detectan que falte el `Include` de los métodos: no te saltes este paso.
  - **COI-12.1:** archivar el método y luego el wallet → 202. Sale de `GET wallets` y del dashboard, y aparece con `?archived=true`. Su historial y sus transacciones se siguen viendo.
  - **COI-12.3:** editar, ajustar, transferir, registrar un ingreso, pagar un gasto a crédito, asociarlo a un método o archivarlo otra vez → 400 `Wallet.IsArchived`.
  - **COI-12.4:** reactivarlo → 202, con saldo cero y sus datos; su método sigue archivado. Reactivarlo otra vez → 400 `Wallet.IsNotArchived`.
- [x] Comprobar que el historial suma el saldo y que el outbox no tiene errores → la primera consulta sin filas, y `error` vacío en la segunda:

  ```sql
  SELECT w.name FROM coinly.wallets w
  WHERE w.balance <> (SELECT sum(h.amount) FROM coinly.wallet_history h WHERE h.wallet_id = w.id);

  SELECT type, is_processed, error FROM coinly.outbox_messages ORDER BY occurred_on_utc DESC;
  ```

- [x] Detener la API que arrancaste y borrar la base desechable: `docker stop coinly-plan-check`.
- [x] Avisar al usuario de que el front tiene que adaptarse a la vez: cambian rutas y campos de wallets y del dashboard, sin versionado.
