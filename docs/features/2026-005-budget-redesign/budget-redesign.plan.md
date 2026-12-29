# Reingeniería de presupuestos — Plan de implementación

**Fecha:** 2026-12-28
**Estado:** Implementado
**Tickets:** COI-19, COI-20, COI-21, COI-22, COI-23, COI-24
**Rama:** `feature/budget-redesign` · **PR:** #17
**Spec:** `docs/features/2026-005-budget-redesign/budget-redesign.design.md`

**Objetivo:** que cada persona arme su plan del mes una vez, cambie solo lo que cambie y vea cifras que siempre coincidan con sus transacciones.

**Arquitectura:** cuatro agregados (`Budget`, `AnnualGoal`, `SavingsContribution` y `ExpectedIncome`) heredan de `RecurringAmount`, que guarda un monto una vez, con el mes desde el que vale, y lo repite hasta que cambia o termina. Lo gastado y lo aportado no se guardan: cada consulta los suma por fecha desde las transacciones y el historial de los wallets, sin eventos. Archivar o cambiar de tipo termina lo que corresponda en el mismo guardado.

## Restricciones globales

- Reglas de `CLAUDE.md` y de `.claude/rules/` (en especial `domain-model.md`, `ef-core-queries.md` y `unit-tests.md`): warnings como errores, handlers y validators `internal sealed`, filtro por `UserId`, `IDateTimeService` en lugar de `DateTime.UtcNow`, `Result` en lugar de excepciones.
- Cada tarea se implementa siguiendo la skill indicada en su línea **Skill:**. Invócala (Skill tool) antes de escribir el código de la tarea, aunque empieces sin contexto. Los tests de Application siguen `.claude/rules/unit-tests.md`, porque la skill `unit-testing` solo cubre Domain.
- Las skills y las rules aún describen los presupuestos antiguos (`BudgetPeriod`, `BudgetPeriodService`, `BudgetCategoryModel`) hasta la tarea 29. Si contradicen este plan, manda el plan.
- Se ejecuta con la skill `execute-plan`. Aprobar el plan (`**Estado:** Aprobado`) autoriza un commit por tarea; nunca push ni PR sin que el usuario lo pida.
- **Antes de la tarea 1** hay documentos sin commitear: `docs/features/2026-005-budget-redesign/`, `docs/README.md` y `README.md` (una línea sobre los filtros de transacciones). Pregunta al usuario si van en un commit de documentación propio. El `diff` del `README.md` de la tarea 29 parte de esa versión.
- Los commits añaden los ficheros uno por uno (`git add <fichero>`; `git rm <fichero>` para los borrados), nunca `git add -A` ni `git add .`. Los mensajes terminan con las líneas de atribución que indique la sesión.
- **No entran en ningún commit** `docs/reviews/short-term-remediation.md`, `docs/Egresos_clasificados.xlsx` (nunca se versiona, y el repo es público: ningún dato suyo va en código ni documentos), `src/Aurora.Coinly.Api/appsettings.Development.json` ni `.claude/settings.local.json`.
- **Cómo leer el código:** los ficheros nuevos o muy cambiados están completos. Los demás van en bloques `diff` con su contexto: se quitan las líneas con `-` y se añaden las líneas con `+`. Cada `diff` parte del fichero tal como lo dejó la tarea anterior.
- **El código ya se probó** el 2026-12-28 en una copia del repo, desde `staging` en `e76ec08`: los tests de cada tarea, la migración sobre una base desechable y los 30 criterios por HTTP (192 comprobaciones). Los números de tests son los de esa copia: si `staging` ha avanzado, pueden ser mayores.
- La solución completa compila y pasa sus tests al final de cada tarea.
- **No arranques la API entre la tarea 1 y la 28:** el modelo no coincide con la última migración, y `MigrateAsync` falla.
- Cada tarea dice cómo fallan sus tests antes de implementar. Si el fallo es otro, para.
- Si `dotnet build` falla con `MSB3021`/`MSB3027`, la API está corriendo: pide que la detengan. No pares los contenedores `Aurora.Coinly.*` del usuario; las pruebas de este plan usan una base y un puerto propios.

## Mapa de ficheros

"Reescribir" es un fichero que la tarea 1 borra y otra vuelve a crear con el modelo nuevo.

| Fichero | Acción | Responsabilidad | Tareas |
|---|---|---|---|
| `src/Aurora.Coinly.Domain/AnnualGoals/AnnualGoal.cs` | Crear | Agregado: meta anual y su aporte de cada mes | 14 |
| `src/Aurora.Coinly.Domain/AnnualGoals/AnnualGoalErrors.cs` | Crear | Errores del agregado | 14 |
| `src/Aurora.Coinly.Domain/Budgets/Budget.cs` | Reescribir | Agregado: monto mensual de una subcategoría fija o variable | 1, 5, 11 |
| `src/Aurora.Coinly.Domain/Budgets/BudgetErrors.cs` | Reescribir | Errores del agregado | 1, 5 |
| `src/Aurora.Coinly.Domain/Budgets/BudgetFrequency.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Domain/Budgets/BudgetPeriod.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Domain/Budgets/BudgetPeriodService.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Domain/Budgets/BudgetTransaction.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Domain/Categories/BudgetType.cs` | Crear | Fijo, variable u ocasional | 2 |
| `src/Aurora.Coinly.Domain/Categories/Category.cs` | Modificar | Exige o rechaza el tipo; `UpdateSubcategory` | 2, 3 |
| `src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs` | Modificar | `BudgetTypeRequired` y `BudgetTypeNotAllowed` | 2 |
| `src/Aurora.Coinly.Domain/Categories/Subcategory.cs` | Modificar | Tipo y `ValidateAvailability` | 2, 3, 5 |
| `src/Aurora.Coinly.Domain/ExpectedIncomes/ExpectedIncome.cs` | Crear | Agregado: ingreso esperado en una moneda | 24 |
| `src/Aurora.Coinly.Domain/ExpectedIncomes/ExpectedIncomeErrors.cs` | Crear | Errores del agregado | 24 |
| `src/Aurora.Coinly.Domain/SavingsContributions/SavingsContribution.cs` | Crear | Agregado: aporte mensual a un wallet de ahorro | 19 |
| `src/Aurora.Coinly.Domain/SavingsContributions/SavingsContributionErrors.cs` | Crear | Errores del agregado | 19 |
| `src/Aurora.Coinly.Domain/Shared/AmountVersion.cs` | Crear | Un monto y el mes desde el que vale | 5, 6 |
| `src/Aurora.Coinly.Domain/Shared/DateRange.cs` | Modificar | `OfMonth` y `OfYear` | 10 |
| `src/Aurora.Coinly.Domain/Shared/RecurringAmount.cs` | Crear | Clase base: un monto que se repite cada mes | 5, 6 |
| `src/Aurora.Coinly.Domain/Shared/RecurringAmountErrors.cs` | Crear | Errores comunes de montos y meses | 5, 6 |
| `src/Aurora.Coinly.Domain/Transactions/Events/TransactionRecategorizedEvent.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Domain/Transactions/Transaction.cs` | Modificar | Sin evento al editar; usa `ValidateAvailability` | 1, 5 |
| `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs` | Modificar | `DbSet` de los cuatro agregados | 1, 7, 15, 20, 25 |
| `src/Aurora.Coinly.Application/Abstractions/Data/RecurringAmountExtensions.cs` | Crear | `EndAsync` e `InForceIn` | 9, 11 |
| `src/Aurora.Coinly.Application/Abstractions/Validations/PeriodRuleExtensions.cs` | Crear | Meses y años admitidos: 5 antes y 5 después | 7 |
| `src/Aurora.Coinly.Application/AnnualGoals/AnnualGoalExtensions.cs` | Crear | Rango de gasto y aportes de un año | 17 |
| `src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountCommand.cs` | Crear | Cambiar el monto desde un mes: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountHandler.cs` | Crear | Cambiar el monto desde un mes: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountValidator.cs` | Crear | Cambiar el monto desde un mes: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalCommand.cs` | Crear | Crear: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalHandler.cs` | Crear | Crear: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalValidator.cs` | Crear | Crear: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalCommand.cs` | Crear | Eliminar: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalHandler.cs` | Crear | Eliminar: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalValidator.cs` | Crear | Eliminar: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalCommand.cs` | Crear | Terminar: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalHandler.cs` | Crear | Terminar: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalValidator.cs` | Crear | Terminar: meta anual | 15 |
| `src/Aurora.Coinly.Application/AnnualGoals/GetById/AnnualGoalResponse.cs` | Crear | Consultar el detalle: meta anual | 17 |
| `src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdHandler.cs` | Crear | Consultar el detalle: meta anual | 17 |
| `src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdQuery.cs` | Crear | Consultar el detalle: meta anual | 17 |
| `src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdValidator.cs` | Crear | Consultar el detalle: meta anual | 17 |
| `src/Aurora.Coinly.Application/AnnualGoals/GetList/AnnualGoalSummaryResponse.cs` | Crear | Consultar la lista: meta anual | 17 |
| `src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListHandler.cs` | Crear | Consultar la lista: meta anual | 17 |
| `src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListQuery.cs` | Crear | Consultar la lista: meta anual | 17 |
| `src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListValidator.cs` | Crear | Consultar la lista: meta anual | 17 |
| `src/Aurora.Coinly.Application/Budgets/BudgetModel.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Application/Budgets/BudgetPeriodModel.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Application/Budgets/BudgetTransactionModel.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountCommand.cs` | Crear | Cambiar el monto desde un mes: presupuesto | 8 |
| `src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountHandler.cs` | Crear | Cambiar el monto desde un mes: presupuesto | 8 |
| `src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountValidator.cs` | Crear | Cambiar el monto desde un mes: presupuesto | 8 |
| `src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetCommand.cs` | Reescribir | Crear: presupuesto | 1, 7 |
| `src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetHandler.cs` | Reescribir | Crear: presupuesto | 1, 7 |
| `src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetValidator.cs` | Reescribir | Crear: presupuesto | 1, 7 |
| `src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetCommand.cs` | Crear | Eliminar: presupuesto | 8 |
| `src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetHandler.cs` | Crear | Eliminar: presupuesto | 8 |
| `src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetValidator.cs` | Crear | Eliminar: presupuesto | 8 |
| `src/Aurora.Coinly.Application/Budgets/GetById/BudgetResponse.cs` | Crear | Consultar el detalle: presupuesto | 12 |
| `src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdHandler.cs` | Reescribir | Consultar el detalle: presupuesto | 1, 12 |
| `src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdQuery.cs` | Reescribir | Consultar el detalle: presupuesto | 1, 12 |
| `src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdValidator.cs` | Crear | Consultar el detalle: presupuesto | 12 |
| `src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs` | Reescribir | Consultar la lista: presupuesto | 1, 11, 16 |
| `src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListQuery.cs` | Reescribir | Consultar la lista: presupuesto | 1, 11 |
| `src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListValidator.cs` | Crear | Consultar la lista: presupuesto | 11 |
| `src/Aurora.Coinly.Application/Budgets/GetList/MonthlyBudgetsResponse.cs` | Crear | Consultar la lista: presupuesto | 11 |
| `src/Aurora.Coinly.Application/Budgets/MonthlySpending.cs` | Crear | Reparto del gasto: cada suma en un solo lugar | 10, 16 |
| `src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetCommand.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetHandler.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthCommand.cs` | Crear | Poner, mover o quitar el último mes: presupuesto | 8 |
| `src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthHandler.cs` | Crear | Poner, mover o quitar el último mes: presupuesto | 8 |
| `src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthValidator.cs` | Crear | Poner, mover o quitar el último mes: presupuesto | 8 |
| `src/Aurora.Coinly.Application/Budgets/SpendingExtensions.cs` | Crear | Lo gastado en un rango, por fecha de compra | 10 |
| `src/Aurora.Coinly.Application/Budgets/SubcategorySpending.cs` | Crear | Una suma de gasto por mes, subcategoría y moneda | 10 |
| `src/Aurora.Coinly.Application/Budgets/UpdateLimit/UpdateBudgetLimitCommand.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Application/Budgets/UpdateLimit/UpdateBudgetLimitHandler.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Application/Budgets/UpdateLimit/UpdateBudgetLimitValidator.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Application/Categories/Archive/ArchiveCategoryHandler.cs` | Modificar | Termina presupuestos y metas | 9, 16 |
| `src/Aurora.Coinly.Application/Categories/ArchiveSubcategory/ArchiveSubcategoryHandler.cs` | Modificar | Termina presupuesto y meta | 9, 16 |
| `src/Aurora.Coinly.Application/Categories/Create/CreateCategoryCommand.cs` | Modificar | Incluye el tipo de presupuesto | 2 |
| `src/Aurora.Coinly.Application/Categories/Create/CreateCategoryHandler.cs` | Modificar | Incluye el tipo de presupuesto | 2 |
| `src/Aurora.Coinly.Application/Categories/Create/CreateCategoryValidator.cs` | Modificar | Incluye el tipo de presupuesto | 2 |
| `src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryCommand.cs` | Modificar | Incluye el tipo de presupuesto | 2 |
| `src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryHandler.cs` | Modificar | Incluye el tipo de presupuesto | 2 |
| `src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryValidator.cs` | Modificar | Incluye el tipo de presupuesto | 2 |
| `src/Aurora.Coinly.Application/Categories/GetById/CategoryResponse.cs` | Modificar | Incluye el tipo de presupuesto | 4 |
| `src/Aurora.Coinly.Application/Categories/GetById/GetCategoryByIdHandler.cs` | Modificar | Incluye el tipo de presupuesto | 4 |
| `src/Aurora.Coinly.Application/Categories/GetList/CategorySummaryResponse.cs` | Modificar | Incluye el tipo de presupuesto | 4 |
| `src/Aurora.Coinly.Application/Categories/GetList/GetCategoryListHandler.cs` | Modificar | Incluye el tipo de presupuesto | 4 |
| `src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogHandler.cs` | Modificar | Incluye el tipo de presupuesto | 2 |
| `src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs` | Modificar | Tipo sugerido de cada subcategoría | 2 |
| `src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryCommand.cs` | Modificar | Incluye el tipo de presupuesto | 3 |
| `src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryHandler.cs` | Modificar | Edita el tipo; termina presupuesto o meta | 3, 9, 16 |
| `src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryValidator.cs` | Modificar | Incluye el tipo de presupuesto | 3 |
| `src/Aurora.Coinly.Application/DependencyInjection.cs` | Modificar | Sin `BudgetPeriodService` | 1 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountCommand.cs` | Crear | Cambiar el monto desde un mes: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountHandler.cs` | Crear | Cambiar el monto desde un mes: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountValidator.cs` | Crear | Cambiar el monto desde un mes: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeCommand.cs` | Crear | Crear: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeHandler.cs` | Crear | Crear: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeValidator.cs` | Crear | Crear: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeCommand.cs` | Crear | Eliminar: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeHandler.cs` | Crear | Eliminar: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeValidator.cs` | Crear | Eliminar: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/GetList/ExpectedIncomeSummaryResponse.cs` | Crear | Consultar la lista: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListHandler.cs` | Crear | Consultar la lista: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListQuery.cs` | Crear | Consultar la lista: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListValidator.cs` | Crear | Consultar la lista: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthCommand.cs` | Crear | Poner, mover o quitar el último mes: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthHandler.cs` | Crear | Poner, mover o quitar el último mes: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthValidator.cs` | Crear | Poner, mover o quitar el último mes: ingreso esperado | 25 |
| `src/Aurora.Coinly.Application/GlobalUsings.cs` | Modificar | Namespaces de los agregados | 1, 7, 15, 20, 25 |
| `src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanHandler.cs` | Crear | Plan del mes por moneda | 26 |
| `src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanQuery.cs` | Crear | Plan del mes por moneda | 26 |
| `src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanValidator.cs` | Crear | Plan del mes por moneda | 26 |
| `src/Aurora.Coinly.Application/MonthlyPlan/Get/MonthlyPlanResponse.cs` | Crear | Plan del mes por moneda | 26 |
| `src/Aurora.Coinly.Application/MonthlyPlan/Get/PlanEntry.cs` | Crear | Plan del mes por moneda | 26 |
| `src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountCommand.cs` | Crear | Cambiar el monto desde un mes: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountHandler.cs` | Crear | Cambiar el monto desde un mes: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountValidator.cs` | Crear | Cambiar el monto desde un mes: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionCommand.cs` | Crear | Crear: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionHandler.cs` | Crear | Crear: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionValidator.cs` | Crear | Crear: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionCommand.cs` | Crear | Eliminar: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionHandler.cs` | Crear | Eliminar: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionValidator.cs` | Crear | Eliminar: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListHandler.cs` | Crear | Consultar la lista: aporte de ahorro | 22 |
| `src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListQuery.cs` | Crear | Consultar la lista: aporte de ahorro | 22 |
| `src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListValidator.cs` | Crear | Consultar la lista: aporte de ahorro | 22 |
| `src/Aurora.Coinly.Application/SavingsContributions/GetList/MonthlyContributionsResponse.cs` | Crear | Consultar la lista: aporte de ahorro | 22 |
| `src/Aurora.Coinly.Application/SavingsContributions/SavingsMovement.cs` | Crear | Lo aportado y retirado de un wallet | 22 |
| `src/Aurora.Coinly.Application/SavingsContributions/SavingsMovementExtensions.cs` | Crear | Suma esos movimientos desde el historial | 22 |
| `src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthCommand.cs` | Crear | Poner, mover o quitar el último mes: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthHandler.cs` | Crear | Poner, mover o quitar el último mes: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthValidator.cs` | Crear | Poner, mover o quitar el último mes: aporte de ahorro | 20 |
| `src/Aurora.Coinly.Application/Transactions/Process/UpdateBudgetOnTransactionPaidEventHandler.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateBudgetOnTransactionUnpaidEventHandler.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Application/Transactions/Update/UpdateBudgetOnTransactionRecategorizedEventHandler.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletHandler.cs` | Modificar | Termina el aporte | 21 |
| `src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletHandler.cs` | Modificar | Termina el aporte si pasa a gastos ocasionales | 21 |
| `src/Aurora.Coinly.Infrastructure/Configurations/AnnualGoalConfiguration.cs` | Crear | Mapeo de EF | 15 |
| `src/Aurora.Coinly.Infrastructure/Configurations/BudgetConfiguration.cs` | Reescribir | Mapeo de EF | 1, 7, 11 |
| `src/Aurora.Coinly.Infrastructure/Configurations/BudgetPeriodConfiguration.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Infrastructure/Configurations/BudgetTransactionConfiguration.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Infrastructure/Configurations/ExpectedIncomeConfiguration.cs` | Crear | Mapeo de EF | 25 |
| `src/Aurora.Coinly.Infrastructure/Configurations/RecurringAmountConfigurationExtensions.cs` | Crear | Mapeo común de los cuatro agregados | 7 |
| `src/Aurora.Coinly.Infrastructure/Configurations/SavingsContributionConfiguration.cs` | Crear | Mapeo de EF | 20 |
| `src/Aurora.Coinly.Infrastructure/Configurations/SubcategoryConfiguration.cs` | Modificar | Columna `budget_type` | 2 |
| `src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs` | Modificar | `DbSet` de los cuatro agregados | 1, 7, 15, 20, 25 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignBudgets.cs` | Crear | Migración generada por EF | 28 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignBudgets.Designer.cs` | Crear | Migración generada por EF | 28 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs` | Modificar | Snapshot generado por EF | 28 |
| `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` | Modificar | Peticiones de ejemplo | 4, 13, 18, 23, 27 |
| `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/ChangeAnnualGoalAmount.cs` | Crear | `PUT annualgoals/{id}/amount` | 18 |
| `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/CreateAnnualGoal.cs` | Crear | `POST annualgoals` | 18 |
| `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/DiscardAnnualGoal.cs` | Crear | `DELETE annualgoals/{id}` | 18 |
| `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/EndAnnualGoal.cs` | Crear | `PUT annualgoals/{id}/end` | 18 |
| `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/GetAnnualGoalById.cs` | Crear | `GET annualgoals/{id}` | 18 |
| `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/GetAnnualGoals.cs` | Crear | `GET annualgoals` | 18 |
| `src/Aurora.Coinly.Api/Endpoints/Budgets/ChangeBudgetAmount.cs` | Crear | `PUT budgets/{id}/amount` | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Budgets/CreateBudget.cs` | Reescribir | `POST budgets` | 1, 13 |
| `src/Aurora.Coinly.Api/Endpoints/Budgets/DiscardBudget.cs` | Crear | `DELETE budgets/{id}` | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgetById.cs` | Reescribir | `GET budgets/{id}` | 1, 13 |
| `src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgets.cs` | Reescribir | `GET budgets` | 1, 13 |
| `src/Aurora.Coinly.Api/Endpoints/Budgets/SetBudgetLastMonth.cs` | Crear | `PUT budgets/{id}/lastmonth` | 13 |
| `src/Aurora.Coinly.Api/Endpoints/Budgets/UpdateBudget.cs` | Borrar | Presupuestos anteriores | 1 |
| `src/Aurora.Coinly.Api/Endpoints/Categories/CreateCategory.cs` | Modificar | `POST categories` | 2 |
| `src/Aurora.Coinly.Api/Endpoints/Categories/CreateSubcategory.cs` | Modificar | `POST categories/{id}/subcategories` | 2 |
| `src/Aurora.Coinly.Api/Endpoints/Categories/UpdateSubcategory.cs` | Modificar | `PUT categories/{id}/subcategories/{subcategoryId}` | 3 |
| `src/Aurora.Coinly.Api/Endpoints/EndpointTags.cs` | Modificar | Etiquetas nuevas | 18, 23, 27 |
| `src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/ChangeExpectedIncomeAmount.cs` | Crear | `PUT expectedincomes/{id}/amount` | 27 |
| `src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/CreateExpectedIncome.cs` | Crear | `POST expectedincomes` | 27 |
| `src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/DiscardExpectedIncome.cs` | Crear | `DELETE expectedincomes/{id}` | 27 |
| `src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/GetExpectedIncomes.cs` | Crear | `GET expectedincomes` | 27 |
| `src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/SetExpectedIncomeLastMonth.cs` | Crear | `PUT expectedincomes/{id}/lastmonth` | 27 |
| `src/Aurora.Coinly.Api/Endpoints/MonthlyPlan/GetMonthlyPlan.cs` | Crear | `GET plan` | 27 |
| `src/Aurora.Coinly.Api/Endpoints/SavingsContributions/ChangeSavingsContributionAmount.cs` | Crear | `PUT contributions/{id}/amount` | 23 |
| `src/Aurora.Coinly.Api/Endpoints/SavingsContributions/CreateSavingsContribution.cs` | Crear | `POST contributions` | 23 |
| `src/Aurora.Coinly.Api/Endpoints/SavingsContributions/DiscardSavingsContribution.cs` | Crear | `DELETE contributions/{id}` | 23 |
| `src/Aurora.Coinly.Api/Endpoints/SavingsContributions/GetSavingsContributions.cs` | Crear | `GET contributions` | 23 |
| `src/Aurora.Coinly.Api/Endpoints/SavingsContributions/SetSavingsContributionLastMonth.cs` | Crear | `PUT contributions/{id}/lastmonth` | 23 |
| `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/AnnualGoalCommandData.cs` | Crear | Datos de prueba | 15 |
| `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountHandlerTests.cs` | Crear | Tests | 15 |
| `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountValidatorTests.cs` | Crear | Tests | 15 |
| `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Create/CreateAnnualGoalHandlerTests.cs` | Crear | Tests | 15 |
| `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Create/CreateAnnualGoalValidatorTests.cs` | Crear | Tests | 15 |
| `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Discard/DiscardAnnualGoalHandlerTests.cs` | Crear | Tests | 15 |
| `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/End/EndAnnualGoalHandlerTests.cs` | Crear | Tests | 15 |
| `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetById/GetAnnualGoalByIdHandlerTests.cs` | Crear | Tests | 17 |
| `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetById/GetAnnualGoalByIdValidatorTests.cs` | Crear | Tests | 17 |
| `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetList/GetAnnualGoalListHandlerTests.cs` | Crear | Tests | 17 |
| `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetList/GetAnnualGoalListValidatorTests.cs` | Crear | Tests | 17 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/BudgetCommandData.cs` | Crear | Datos de prueba | 7 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/ChangeAmount/ChangeBudgetAmountHandlerTests.cs` | Crear | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/ChangeAmount/ChangeBudgetAmountValidatorTests.cs` | Crear | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/Create/CreateBudgetHandlerTests.cs` | Crear | Tests | 7 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/Create/CreateBudgetValidatorTests.cs` | Crear | Tests | 7 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/Discard/DiscardBudgetHandlerTests.cs` | Crear | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdHandlerTests.cs` | Reescribir | Tests | 1, 12 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdValidatorTests.cs` | Crear | Tests | 12 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/GetList/GetBudgetListHandlerTests.cs` | Crear | Tests | 11, 16 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/GetList/GetBudgetListValidatorTests.cs` | Crear | Tests | 11 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/MonthlySpendingTests.cs` | Crear | Tests | 10, 16 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/ReassignTransaction/ReassignTransactionBudgetHandlerTests.cs` | Borrar | Presupuestos anteriores | 1 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/SetLastMonth/SetBudgetLastMonthHandlerTests.cs` | Crear | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/SetLastMonth/SetBudgetLastMonthValidatorTests.cs` | Crear | Tests | 8 |
| `test/Aurora.Coinly.Application.UnitTests/Budgets/SpendingExtensionsTests.cs` | Crear | Tests | 10 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/Archive/ArchiveCategoryHandlerTests.cs` | Modificar | Tests | 9, 16 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/ArchiveSubcategory/ArchiveSubcategoryHandlerTests.cs` | Crear | Tests | 9, 16 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/CategoryCommandData.cs` | Modificar | Datos de prueba | 2 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/Create/CreateCategoryHandlerTests.cs` | Modificar | Tests | 2 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/Create/CreateCategoryValidatorTests.cs` | Modificar | Tests | 2 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/CreateSubcategory/CreateSubcategoryHandlerTests.cs` | Crear | Tests | 2 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/CreateSubcategory/CreateSubcategoryValidatorTests.cs` | Modificar | Tests | 2 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/GetById/GetCategoryByIdHandlerTests.cs` | Modificar | Tests | 4 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/GetList/GetCategoryListHandlerTests.cs` | Modificar | Tests | 4 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs` | Modificar | Tests | 2 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs` | Modificar | Tests | 2 |
| `test/Aurora.Coinly.Application.UnitTests/Categories/UpdateSubcategory/UpdateSubcategoryHandlerTests.cs` | Crear | Tests | 3, 9, 16 |
| `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountHandlerTests.cs` | Crear | Tests | 25 |
| `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountValidatorTests.cs` | Crear | Tests | 25 |
| `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Create/CreateExpectedIncomeHandlerTests.cs` | Crear | Tests | 25 |
| `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Create/CreateExpectedIncomeValidatorTests.cs` | Crear | Tests | 25 |
| `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Discard/DiscardExpectedIncomeHandlerTests.cs` | Crear | Tests | 25 |
| `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ExpectedIncomeCommandData.cs` | Crear | Datos de prueba | 25 |
| `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/GetList/GetExpectedIncomeListHandlerTests.cs` | Crear | Tests | 25 |
| `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/GetList/GetExpectedIncomeListValidatorTests.cs` | Crear | Tests | 25 |
| `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthHandlerTests.cs` | Crear | Tests | 25 |
| `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthValidatorTests.cs` | Crear | Tests | 25 |
| `test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs` | Modificar | Namespaces | 7, 15, 20, 25 |
| `test/Aurora.Coinly.Application.UnitTests/MonthlyPlan/Get/GetMonthlyPlanHandlerTests.cs` | Crear | Tests | 26 |
| `test/Aurora.Coinly.Application.UnitTests/MonthlyPlan/Get/GetMonthlyPlanValidatorTests.cs` | Crear | Tests | 26 |
| `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountHandlerTests.cs` | Crear | Tests | 20 |
| `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountValidatorTests.cs` | Crear | Tests | 20 |
| `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Create/CreateSavingsContributionHandlerTests.cs` | Crear | Tests | 20 |
| `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Create/CreateSavingsContributionValidatorTests.cs` | Crear | Tests | 20 |
| `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Discard/DiscardSavingsContributionHandlerTests.cs` | Crear | Tests | 20 |
| `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/GetList/GetSavingsContributionListHandlerTests.cs` | Crear | Tests | 22 |
| `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/GetList/GetSavingsContributionListValidatorTests.cs` | Crear | Tests | 22 |
| `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SavingsContributionCommandData.cs` | Crear | Datos de prueba | 20 |
| `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SavingsMovementExtensionsTests.cs` | Crear | Tests | 22 |
| `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthHandlerTests.cs` | Crear | Tests | 20 |
| `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthValidatorTests.cs` | Crear | Tests | 20 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/Archive/ArchiveWalletHandlerTests.cs` | Modificar | Tests | 21 |
| `test/Aurora.Coinly.Application.UnitTests/Wallets/Update/UpdateWalletHandlerTests.cs` | Modificar | Tests | 21 |
| `test/Aurora.Coinly.Domain.UnitTests/AnnualGoals/AnnualGoalData.cs` | Crear | Datos de prueba | 14 |
| `test/Aurora.Coinly.Domain.UnitTests/AnnualGoals/AnnualGoalTests.cs` | Crear | Tests | 14 |
| `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetData.cs` | Reescribir | Datos de prueba | 1, 5 |
| `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetPeriodServiceTests.cs` | Borrar | Presupuestos anteriores | 1 |
| `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs` | Reescribir | Tests | 1, 5, 6, 11 |
| `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryData.cs` | Modificar | Datos de prueba | 2 |
| `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs` | Modificar | Tests | 2, 3 |
| `test/Aurora.Coinly.Domain.UnitTests/ExpectedIncomes/ExpectedIncomeTests.cs` | Crear | Tests | 24 |
| `test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs` | Modificar | Namespaces | 1, 5, 14, 19, 24 |
| `test/Aurora.Coinly.Domain.UnitTests/SavingsContributions/SavingsContributionTests.cs` | Crear | Tests | 19 |
| `test/Aurora.Coinly.Domain.UnitTests/Shared/DateRangeTests.cs` | Modificar | Tests | 10 |
| `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` | Modificar | Tests | 1 |
| `.claude/rules/architecture-tests.md` | Modificar | Documentación | 29 |
| `.claude/rules/concurrency.md` | Modificar | Documentación | 29 |
| `.claude/rules/domain-events-outbox.md` | Modificar | Documentación | 29 |
| `.claude/rules/domain-model.md` | Modificar | Documentación | 29 |
| `.claude/rules/ef-core-queries.md` | Modificar | Documentación | 29 |
| `.claude/rules/startup-and-migrations.md` | Modificar | Documentación | 29 |
| `.claude/rules/unit-tests.md` | Modificar | Documentación | 29 |
| `.claude/skills/create-feature/references/command-slice.md` | Modificar | Documentación | 29 |
| `.claude/skills/create-feature/references/query-slice.md` | Modificar | Documentación | 29 |
| `.claude/skills/create-feature/SKILL.md` | Modificar | Documentación | 29 |
| `.claude/skills/domain-entity/references/aggregate-root.md` | Modificar | Documentación | 29 |
| `.claude/skills/domain-entity/references/ef-configuration.md` | Modificar | Documentación | 29 |
| `.claude/skills/domain-entity/references/value-objects.md` | Modificar | Documentación | 29 |
| `.claude/skills/domain-entity/SKILL.md` | Modificar | Documentación | 29 |
| `.claude/skills/unit-testing/SKILL.md` | Modificar | Documentación | 29 |
| `CLAUDE.md` | Modificar | Documentación | 29 |
| `README.md` | Modificar | Documentación | 29 |

## Tareas

### Tarea 1: retirar los presupuestos por categoría y año

**Skill:** —

**Ficheros:**
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Budgets/CreateBudget.cs`
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgetById.cs`
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgets.cs`
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Budgets/UpdateBudget.cs`
- Modificar: `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/BudgetModel.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/BudgetPeriodModel.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/BudgetTransactionModel.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetValidator.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdQuery.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListQuery.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/UpdateLimit/UpdateBudgetLimitCommand.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/UpdateLimit/UpdateBudgetLimitHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Budgets/UpdateLimit/UpdateBudgetLimitValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/DependencyInjection.cs`
- Modificar: `src/Aurora.Coinly.Application/GlobalUsings.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/Process/UpdateBudgetOnTransactionPaidEventHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateBudgetOnTransactionUnpaidEventHandler.cs`
- Borrar: `src/Aurora.Coinly.Application/Transactions/Update/UpdateBudgetOnTransactionRecategorizedEventHandler.cs`
- Borrar: `src/Aurora.Coinly.Domain/Budgets/Budget.cs`
- Borrar: `src/Aurora.Coinly.Domain/Budgets/BudgetErrors.cs`
- Borrar: `src/Aurora.Coinly.Domain/Budgets/BudgetFrequency.cs`
- Borrar: `src/Aurora.Coinly.Domain/Budgets/BudgetPeriod.cs`
- Borrar: `src/Aurora.Coinly.Domain/Budgets/BudgetPeriodService.cs`
- Borrar: `src/Aurora.Coinly.Domain/Budgets/BudgetTransaction.cs`
- Borrar: `src/Aurora.Coinly.Domain/Transactions/Events/TransactionRecategorizedEvent.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Borrar: `src/Aurora.Coinly.Infrastructure/Configurations/BudgetConfiguration.cs`
- Borrar: `src/Aurora.Coinly.Infrastructure/Configurations/BudgetPeriodConfiguration.cs`
- Borrar: `src/Aurora.Coinly.Infrastructure/Configurations/BudgetTransactionConfiguration.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs`
- Test (borrar): `test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdHandlerTests.cs`
- Test (borrar): `test/Aurora.Coinly.Application.UnitTests/Budgets/ReassignTransaction/ReassignTransactionBudgetHandlerTests.cs`
- Test (borrar): `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetData.cs`
- Test (borrar): `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetPeriodServiceTests.cs`
- Test (borrar): `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`

Deja el sitio libre: los presupuestos nuevos no comparten ni un tipo con los actuales, y así ningún `diff` posterior mezcla los dos. Desaparecen `BudgetPeriod`, `BudgetTransaction`, `BudgetFrequency`, `BudgetPeriodService`, sus casos de uso y endpoints, y los tres efectos por eventos. `Transaction.Update` deja de lanzar `TransactionRecategorizedEvent`; el resumen mensual conserva sus eventos.

- [x] Escribir los tests

```bash
git rm test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdHandlerTests.cs
git rm test/Aurora.Coinly.Application.UnitTests/Budgets/ReassignTransaction/ReassignTransactionBudgetHandlerTests.cs
git rm test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetData.cs
git rm test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetPeriodServiceTests.cs
git rm test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs
```

`test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs` (cambios):

```diff
@@ -1,5 +1,4 @@
 ﻿global using Aurora.Coinly.Domain.Abstractions;
-global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
 global using Aurora.Coinly.Domain.Methods;
 global using Aurora.Coinly.Domain.Shared;
```

`test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` (cambios):

```diff
@@ -836,17 +836,20 @@
     }
 
     [Fact]
-    public void Update_Should_RaiseTransactionRecategorizedEvent_WhenPaidOneChangesCategory()
+    public void Update_Should_RaiseNoEvent_WhenPaidOneChangesCategory()
     {
         // Arrange
         var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, WalletData.GetWallet());
+        var subcategory = GetSubcategory(TransactionType.Expense);
+        transaction.ClearDomainEvents();
 
         // Act
-        var result = Update(transaction, subcategory: GetSubcategory(TransactionType.Expense));
+        var result = Update(transaction, subcategory: subcategory);
 
         // Assert
         result.IsSuccessful.Should().BeTrue();
-        AssertDomainEventWasPublished<TransactionRecategorizedEvent>(transaction).TransactionId.Should().Be(transaction.Id);
+        transaction.SubcategoryId.Should().Be(subcategory.Id);
+        transaction.DomainEvents.Should().BeEmpty();
     }
 
     [Fact]
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → 1 fallo: `Update_Should_RaiseNoEvent_WhenPaidOneChangesCategory`

- [x] Implementar

```bash
git rm src/Aurora.Coinly.Api/Endpoints/Budgets/CreateBudget.cs
git rm src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgetById.cs
git rm src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgets.cs
git rm src/Aurora.Coinly.Api/Endpoints/Budgets/UpdateBudget.cs
git rm src/Aurora.Coinly.Application/Budgets/BudgetModel.cs
git rm src/Aurora.Coinly.Application/Budgets/BudgetPeriodModel.cs
git rm src/Aurora.Coinly.Application/Budgets/BudgetTransactionModel.cs
git rm src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetCommand.cs
git rm src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetHandler.cs
git rm src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetValidator.cs
git rm src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdHandler.cs
git rm src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdQuery.cs
git rm src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs
git rm src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListQuery.cs
git rm src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetCommand.cs
git rm src/Aurora.Coinly.Application/Budgets/ReassignTransaction/ReassignTransactionBudgetHandler.cs
git rm src/Aurora.Coinly.Application/Budgets/UpdateLimit/UpdateBudgetLimitCommand.cs
git rm src/Aurora.Coinly.Application/Budgets/UpdateLimit/UpdateBudgetLimitHandler.cs
git rm src/Aurora.Coinly.Application/Budgets/UpdateLimit/UpdateBudgetLimitValidator.cs
git rm src/Aurora.Coinly.Application/Transactions/Process/UpdateBudgetOnTransactionPaidEventHandler.cs
git rm src/Aurora.Coinly.Application/Transactions/UndoPayment/UpdateBudgetOnTransactionUnpaidEventHandler.cs
git rm src/Aurora.Coinly.Application/Transactions/Update/UpdateBudgetOnTransactionRecategorizedEventHandler.cs
git rm src/Aurora.Coinly.Domain/Budgets/Budget.cs
git rm src/Aurora.Coinly.Domain/Budgets/BudgetErrors.cs
git rm src/Aurora.Coinly.Domain/Budgets/BudgetFrequency.cs
git rm src/Aurora.Coinly.Domain/Budgets/BudgetPeriod.cs
git rm src/Aurora.Coinly.Domain/Budgets/BudgetPeriodService.cs
git rm src/Aurora.Coinly.Domain/Budgets/BudgetTransaction.cs
git rm src/Aurora.Coinly.Domain/Transactions/Events/TransactionRecategorizedEvent.cs
git rm src/Aurora.Coinly.Infrastructure/Configurations/BudgetConfiguration.cs
git rm src/Aurora.Coinly.Infrastructure/Configurations/BudgetPeriodConfiguration.cs
git rm src/Aurora.Coinly.Infrastructure/Configurations/BudgetTransactionConfiguration.cs
```

`src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs` (cambios):

```diff
@@ -2,9 +2,6 @@
 
 public interface ICoinlyDbContext : IAsyncDisposable
 {
-    DbSet<Budget> Budgets { get; }
-    DbSet<BudgetPeriod> BudgetPeriods { get; }
-    DbSet<BudgetTransaction> BudgetTransactions { get; }
     DbSet<Category> Categories { get; }
     DbSet<Subcategory> Subcategories { get; }
     DbSet<MonthlySummary> MonthlySummaries { get; }
```

`src/Aurora.Coinly.Application/DependencyInjection.cs` (cambios):

```diff
@@ -9,7 +9,6 @@
         .AddMessagingHandlers()
         .AddBehaviors()
         .AddDomainHandlers()
-        .AddDomainServices()
         .AddValidatorsFromAssembly();
 
     private static IServiceCollection AddMessagingHandlers(this IServiceCollection services)
@@ -63,13 +62,6 @@
         return services;
     }
 
-    private static IServiceCollection AddDomainServices(this IServiceCollection services)
-    {
-        services.AddTransient<BudgetPeriodService>();
-
-        return services;
-    }
-
     private static IServiceCollection AddValidatorsFromAssembly(this IServiceCollection services)
     {
         services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
```

`src/Aurora.Coinly.Application/GlobalUsings.cs` (cambios):

```diff
@@ -5,7 +5,6 @@
 global using Aurora.Coinly.Application.Abstractions.Time;
 global using Aurora.Coinly.Application.Abstractions.Validations;
 global using Aurora.Coinly.Domain.Abstractions;
-global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
 global using Aurora.Coinly.Domain.Methods;
 global using Aurora.Coinly.Domain.Shared;
```

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (cambios):

```diff
@@ -222,8 +222,6 @@
             return Result.Fail<Transaction>(error);
         }
 
-        bool changesCategory = subcategory.CategoryId != Subcategory.CategoryId;
-
         Description = description.Trim();
         Notes = notes;
         UpdatedOnUtc = updatedOnUtc;
@@ -233,10 +231,6 @@
         {
             UpdatePaymentData(transactionDate, amount, paymentMethod, wallet);
         }
-        else if (changesCategory)
-        {
-            AddDomainEvent(new TransactionRecategorizedEvent(Id));
-        }
 
         return this;
     }
```

`src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs` (cambios):

```diff
@@ -1,5 +1,4 @@
 ﻿using Aurora.Coinly.Application.Abstractions.Data;
-using Aurora.Coinly.Domain.Budgets;
 using Aurora.Coinly.Domain.Categories;
 using Aurora.Coinly.Domain.Methods;
 using Aurora.Coinly.Domain.Summary;
@@ -15,9 +14,6 @@
 {
     internal const string DEFAULT_SCHEMA = "coinly";
 
-    public DbSet<Budget> Budgets { get; set; } = null!;
-    public DbSet<BudgetPeriod> BudgetPeriods { get; set; } = null!;
-    public DbSet<BudgetTransaction> BudgetTransactions { get; set; } = null!;
     public DbSet<Category> Categories { get; set; } = null!;
     public DbSet<Subcategory> Subcategories { get; set; } = null!;
     public DbSet<MonthlySummary> MonthlySummaries { get; set; } = null!;
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 588 tests, 0 fallos

- [x] Commit: `Retire the budgets by category and year` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs
git add src/Aurora.Coinly.Application/DependencyInjection.cs
git add src/Aurora.Coinly.Application/GlobalUsings.cs
git add src/Aurora.Coinly.Domain/Transactions/Transaction.cs
git add src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs
git add test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs
git add test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Retire the budgets by category and year"
```

### Tarea 2: exigir el tipo al crear una subcategoría de gasto

**Skill:** `domain-entity` y `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Categories/CreateCategory.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Categories/CreateSubcategory.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/Create/CreateCategoryCommand.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/Create/CreateCategoryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/Create/CreateCategoryValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryCommand.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs`
- Crear: `src/Aurora.Coinly.Domain/Categories/BudgetType.cs`
- Modificar: `src/Aurora.Coinly.Domain/Categories/Category.cs`
- Modificar: `src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs`
- Modificar: `src/Aurora.Coinly.Domain/Categories/Subcategory.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/SubcategoryConfiguration.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/CategoryCommandData.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/Create/CreateCategoryHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/Create/CreateCategoryValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Categories/CreateSubcategory/CreateSubcategoryHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/CreateSubcategory/CreateSubcategoryValidatorTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryData.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs`

COI-19.1, COI-19.3 y COI-19.4. El tipo entra por las tres vías que crean subcategorías: la categoría, la subcategoría suelta y el catálogo sugerido. El dominio lo exige en las de gasto y lo rechaza en las de ingreso.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Categories/CategoryCommandData.cs` (cambios):

```diff
@@ -9,17 +9,37 @@
     public const string IconValue = "car";
     public const string ColorValue = "#000000";
 
+    // Expense subcategories are variable, unless the test needs other budget type
     public static Category GetCategory(
         Guid userId,
         string name,
         TransactionType type = TransactionType.Expense,
-        params string[] subcategoryNames) => Category.Create(
+        params string[] subcategoryNames) => CreateCategory(
+            userId,
+            name,
+            type,
+            type is TransactionType.Expense ? BudgetType.Variable : null,
+            subcategoryNames);
+
+    public static Category GetExpenseCategory(
+        Guid userId,
+        string name,
+        BudgetType budgetType,
+        params string[] subcategoryNames) =>
+        CreateCategory(userId, name, TransactionType.Expense, budgetType, subcategoryNames);
+
+    private static Category CreateCategory(
+        Guid userId,
+        string name,
+        TransactionType type,
+        BudgetType? budgetType,
+        string[] subcategoryNames) => Category.Create(
             userId,
             name,
             type,
             Icon.Create(IconValue).Value,
             Color.Create(ColorValue).Value,
             null,
-            subcategoryNames,
+            [.. subcategoryNames.Select(x => (x, budgetType))],
             UtcNow).Value;
 }
```

`test/Aurora.Coinly.Application.UnitTests/Categories/Create/CreateCategoryHandlerTests.cs` (cambios):

```diff
@@ -21,7 +21,7 @@
     {
         // Arrange
         _dbContext.Seed(c => c.Categories);
-        var command = new CreateCategoryCommand("Transporte", TransactionType.Expense, "car", "#000000", null, ["Combustible", "Peajes"]);
+        var command = new CreateCategoryCommand("Transporte", TransactionType.Expense, "car", "#000000", null, [new("Combustible", BudgetType.Variable), new("Matrícula", BudgetType.Occasional)]);
 
         // Act
         Result<Guid> result = await _handler.Handle(command, CancellationToken.None);
@@ -31,10 +31,27 @@
         _dbContext.Categories.Received(1).Add(Arg.Is<Category>(x =>
             x.Id == result.Value &&
             x.Name == "Transporte" &&
-            x.Subcategories.Count == 2));
+            x.Subcategories.Single(s => s.Name == "Combustible").BudgetType == BudgetType.Variable &&
+            x.Subcategories.Single(s => s.Name == "Matrícula").BudgetType == BudgetType.Occasional));
         await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
     }
 
+    [Fact]
+    public async Task Should_SaveNothing_When_ASubcategoryHasNoBudgetType()
+    {
+        // Arrange
+        _dbContext.Seed(c => c.Categories);
+        var command = new CreateCategoryCommand("Vehículo", TransactionType.Expense, "car", "#000000", null, [new("Combustible", BudgetType.Variable), new("Matrícula", null)]);
+
+        // Act
+        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(CategoryErrors.BudgetTypeRequired);
+        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
+    }
+
     [Fact]
     public async Task Should_ReturnNameAlreadyExistsError_When_CategoryOfSameTypeHasName()
     {
```

`test/Aurora.Coinly.Application.UnitTests/Categories/Create/CreateCategoryValidatorTests.cs` (cambios):

```diff
@@ -91,6 +91,22 @@
         result.Errors.Should().ContainSingle(x => x.PropertyName == nameof(CreateCategoryCommand.Subcategories));
     }
 
+    [Fact]
+    public void Should_BeInvalid_When_BudgetTypeIsUnknown()
+    {
+        // Arrange
+        CreateCategoryCommand command = GetCommand("Transporte", []) with
+        {
+            Subcategories = [new("Peajes", (BudgetType)9)]
+        };
+
+        // Act
+        ValidationResult result = _validator.Validate(command);
+
+        // Assert
+        result.Errors.Should().ContainSingle(x => x.PropertyName.EndsWith(nameof(NewSubcategory.BudgetType), StringComparison.Ordinal));
+    }
+
     private static CreateCategoryCommand GetCommand(string name, IReadOnlyCollection<string> subcategories) =>
-        new(name, TransactionType.Expense, "car", "#000000", null, subcategories);
+        new(name, TransactionType.Expense, "car", "#000000", null, [.. subcategories.Select(x => new NewSubcategory(x, BudgetType.Variable))]);
 }
```

`test/Aurora.Coinly.Application.UnitTests/Categories/CreateSubcategory/CreateSubcategoryHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Categories.CreateSubcategory;

namespace Aurora.Coinly.Application.UnitTests.Categories.CreateSubcategory;

public sealed class CreateSubcategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateSubcategoryHandler _handler;

    public CreateSubcategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _handler = new CreateSubcategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_AddSubcategoryWithItsBudgetType_When_CategoryIsOwn()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Vehículo");
        _dbContext.Seed(c => c.Categories, category);
        var command = new CreateSubcategoryCommand(category.Id, "Matrícula", BudgetType.Occasional);

        // Act
        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        category.Subcategories.Should().ContainSingle(x => x.Id == result.Value && x.BudgetType == BudgetType.Occasional);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Vehículo");
        _dbContext.Seed(c => c.Categories, category);
        var command = new CreateSubcategoryCommand(category.Id, "Matrícula", BudgetType.Occasional);

        // Act
        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
        category.Subcategories.Should().BeEmpty();
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Categories/CreateSubcategory/CreateSubcategoryValidatorTests.cs` (cambios):

```diff
@@ -11,7 +11,7 @@
     public void Should_BeValid_When_NameHasSpacesAroundValidLength()
     {
         // Arrange
-        var command = new CreateSubcategoryCommand(Guid.NewGuid(), "  Gym  ");
+        var command = new CreateSubcategoryCommand(Guid.NewGuid(), "  Gym  ", BudgetType.Fixed);
 
         // Act
         ValidationResult result = _validator.Validate(command);
@@ -24,7 +24,7 @@
     public void Should_BeInvalid_When_TrimmedNameIsTooShort()
     {
         // Arrange
-        var command = new CreateSubcategoryCommand(Guid.NewGuid(), "  TV  ");
+        var command = new CreateSubcategoryCommand(Guid.NewGuid(), "  TV  ", BudgetType.Fixed);
 
         // Act
         ValidationResult result = _validator.Validate(command);
@@ -33,4 +33,17 @@
         result.IsValid.Should().BeFalse();
         result.Errors.Should().ContainSingle(x => x.PropertyName == nameof(CreateSubcategoryCommand.Name));
     }
+
+    [Fact]
+    public void Should_BeInvalid_When_BudgetTypeIsUnknown()
+    {
+        // Arrange
+        var command = new CreateSubcategoryCommand(Guid.NewGuid(), "Gimnasio", (BudgetType)9);
+
+        // Act
+        ValidationResult result = _validator.Validate(command);
+
+        // Assert
+        result.Errors.Should().ContainSingle(x => x.PropertyName == nameof(CreateSubcategoryCommand.BudgetType));
+    }
 }
```

`test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs` (cambios):

```diff
@@ -39,7 +39,9 @@
 
         foreach ((Category category, StarterCategoryCatalog.CatalogCategory entry) in added.Zip(StarterCategoryCatalog.Categories))
         {
-            category.Subcategories.Select(x => x.Name).Should().Equal(entry.Subcategories);
+            category.Subcategories.Select(x => (x.Name, x.BudgetType))
+                .Should()
+                .Equal(entry.Subcategories.Select(x => (x.Name, x.BudgetType)));
             category.Subcategories.Should().OnlyContain(x => !x.IsArchived);
         }
 
```

`test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs` (cambios):

```diff
@@ -23,7 +23,7 @@
                 icon.Value,
                 color.Value,
                 null,
-                entry.Subcategories,
+                [.. entry.Subcategories.Select(x => (x.Name, x.BudgetType))],
                 CategoryCommandData.UtcNow);
 
             // Assert
@@ -68,8 +68,22 @@
 
         // Assert
         expenses.Should().NotContain(x => x.Name == "Ahorro e inversión");
-        expenses.SelectMany(x => x.Subcategories).Should().NotContain(["Ahorro", "Fondo de emergencia", "Inversiones"]);
-        expenses.Single(x => x.Subcategories.Contains("Bienes raíces")).Name.Should().Be("Finanzas e impuestos");
+        expenses.SelectMany(x => x.Subcategories).Select(x => x.Name).Should().NotContain(["Ahorro", "Fondo de emergencia", "Inversiones"]);
+        expenses.Single(x => x.Subcategories.Any(s => s.Name == "Bienes raíces")).Name.Should().Be("Finanzas e impuestos");
+    }
+
+    [Fact]
+    public void Should_GiveABudgetTypeOnlyToExpenses_When_ListingSubcategories()
+    {
+        // Act
+        ILookup<TransactionType, BudgetType?> budgetTypes = StarterCategoryCatalog.Categories
+            .SelectMany(x => x.Subcategories, (category, subcategory) => (category.Type, subcategory.BudgetType))
+            .ToLookup(x => x.Type, x => x.BudgetType);
+
+        // Assert
+        budgetTypes[TransactionType.Expense].Should().NotContainNulls();
+        budgetTypes[TransactionType.Expense].Distinct().Should().HaveCount(3);
+        budgetTypes[TransactionType.Income].Should().OnlyContain(x => x == null);
     }
 
     [Fact]
```

`test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryData.cs` (cambios):

```diff
@@ -16,13 +16,24 @@
     public static Category GetCategory(TransactionType type = TransactionType.Expense) =>
         GetCategoryWithSubcategories(type, SubcategoryName, SecondSubcategoryName);
 
-    public static Category GetCategoryWithSubcategories(TransactionType type, params string[] subcategoryNames) => Category.Create(
-        UserData.GetUser().Id,
-        Name,
-        type,
-        Icon,
-        Color,
-        Notes,
-        subcategoryNames,
-        CreatedOnUtc).Value;
+    // Expense subcategories are variable, unless the test needs other budget type
+    public static Category GetCategoryWithSubcategories(TransactionType type, params string[] subcategoryNames) =>
+        CreateCategory(
+            type,
+            [.. subcategoryNames.Select(x => (x, type is TransactionType.Expense ? BudgetType.Variable : (BudgetType?)null))]).Value;
+
+    public static Subcategory GetSubcategory(BudgetType budgetType) =>
+        CreateCategory(TransactionType.Expense, (SubcategoryName, budgetType)).Value.Subcategories.Single();
+
+    public static Result<Category> CreateCategory(
+        TransactionType type,
+        params (string Name, BudgetType? BudgetType)[] subcategories) => Category.Create(
+            UserData.GetUser().Id,
+            Name,
+            type,
+            Icon,
+            Color,
+            Notes,
+            subcategories,
+            CreatedOnUtc);
 }
```

`test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs` (cambios):

```diff
@@ -20,7 +20,7 @@
             CategoryData.Icon,
             CategoryData.Color,
             CategoryData.Notes,
-            [CategoryData.SubcategoryName, CategoryData.SecondSubcategoryName],
+            [(CategoryData.SubcategoryName, BudgetType.Variable), (CategoryData.SecondSubcategoryName, BudgetType.Occasional)],
             CategoryData.CreatedOnUtc);
 
         // Assert
@@ -36,6 +36,7 @@
         category.CreatedOnUtc.Should().Be(CategoryData.CreatedOnUtc);
         category.UpdatedOnUtc.Should().BeNull();
         category.Subcategories.Select(x => x.Name).Should().Equal(CategoryData.SubcategoryName, CategoryData.SecondSubcategoryName);
+        category.Subcategories.Select(x => x.BudgetType).Should().Equal(BudgetType.Variable, BudgetType.Occasional);
         category.Subcategories.Should().AllSatisfy(x =>
         {
             x.CategoryId.Should().Be(category.Id);
@@ -57,7 +58,7 @@
             CategoryData.Icon,
             CategoryData.Color,
             CategoryData.Notes,
-            ["Peajes", "peajes"],
+            [("Peajes", BudgetType.Variable), ("peajes", BudgetType.Fixed)],
             CategoryData.CreatedOnUtc);
 
         // Assert
@@ -65,6 +66,89 @@
         result.Error.Should().Be(CategoryErrors.SubcategoryNameAlreadyExists);
     }
 
+    [Fact]
+    public void Create_Should_Fail_WhenExpenseSubcategoryHasNoBudgetType()
+    {
+        // Arrange
+
+        // Act
+        var result = CategoryData.CreateCategory(
+            TransactionType.Expense,
+            (CategoryData.SubcategoryName, BudgetType.Variable),
+            (CategoryData.SecondSubcategoryName, null));
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(CategoryErrors.BudgetTypeRequired);
+    }
+
+    [Fact]
+    public void Create_Should_Fail_WhenIncomeSubcategoryHasBudgetType()
+    {
+        // Arrange
+
+        // Act
+        var result = CategoryData.CreateCategory(TransactionType.Income, ("Sueldo", BudgetType.Fixed));
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(CategoryErrors.BudgetTypeNotAllowed);
+    }
+
+    [Theory]
+    [InlineData(BudgetType.Fixed)]
+    [InlineData(BudgetType.Variable)]
+    [InlineData(BudgetType.Occasional)]
+    public void AddSubcategory_Should_SetBudgetType(BudgetType budgetType)
+    {
+        // Arrange
+        var category = CategoryData.GetCategory();
+
+        // Act
+        var result = category.AddSubcategory("Matrícula", budgetType, CategoryData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        result.Value.BudgetType.Should().Be(budgetType);
+    }
+
+    [Theory]
+    [InlineData(TransactionType.Expense, null)]
+    [InlineData(TransactionType.Income, BudgetType.Fixed)]
+    public void AddSubcategory_Should_Fail_WhenBudgetTypeDoesNotMatchTheCategory(TransactionType type, BudgetType? budgetType)
+    {
+        // Arrange
+        var category = CategoryData.GetCategory(type);
+
+        // Act
+        var result = category.AddSubcategory("Otra", budgetType, CategoryData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(type is TransactionType.Expense
+            ? CategoryErrors.BudgetTypeRequired
+            : CategoryErrors.BudgetTypeNotAllowed);
+        category.Subcategories.Should().HaveCount(2);
+    }
+
+    [Fact]
+    public void BudgetType_Should_StayTheSame_WhenSubcategoryIsMovedArchivedOrReactivated()
+    {
+        // Arrange
+        var subcategory = CategoryData.GetSubcategory(BudgetType.Occasional);
+        var target = CategoryData.GetCategoryWithSubcategories(TransactionType.Expense, "Mantenimiento");
+
+        // Act
+        subcategory.Category.MoveSubcategory(subcategory.Id, target, CategoryData.UpdatedOnUtc);
+        target.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);
+        target.ReactivateSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);
+
+        // Assert
+        subcategory.CategoryId.Should().Be(target.Id);
+        subcategory.IsAvailable.Should().BeTrue();
+        subcategory.BudgetType.Should().Be(BudgetType.Occasional);
+    }
+
     [Fact]
     public void Update_Should_SetProperties()
     {
@@ -93,12 +177,13 @@
         var category = CategoryData.GetCategory(TransactionType.Income);
 
         // Act
-        var result = category.AddSubcategory("Bonos", CategoryData.UpdatedOnUtc);
+        var result = category.AddSubcategory("Bonos", null, CategoryData.UpdatedOnUtc);
 
         // Assert
         result.IsSuccessful.Should().BeTrue();
         result.Value.Name.Should().Be("Bonos");
         result.Value.Type.Should().Be(TransactionType.Income);
+        result.Value.BudgetType.Should().BeNull();
         result.Value.CategoryId.Should().Be(category.Id);
         category.Subcategories.Should().Contain(result.Value);
         category.UpdatedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
@@ -111,7 +196,7 @@
         var category = CategoryData.GetCategory();
 
         // Act
-        var result = category.AddSubcategory(CategoryData.SubcategoryName.ToUpperInvariant(), CategoryData.UpdatedOnUtc);
+        var result = category.AddSubcategory(CategoryData.SubcategoryName.ToUpperInvariant(), BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
         // Assert
         result.IsSuccessful.Should().BeFalse();
@@ -448,7 +533,7 @@
         category.Archive(CategoryData.UpdatedOnUtc);
 
         // Act
-        var result = category.AddSubcategory("Parqueo", CategoryData.UpdatedOnUtc);
+        var result = category.AddSubcategory("Parqueo", BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
         // Assert
         result.IsSuccessful.Should().BeFalse();
@@ -518,7 +603,7 @@
         CategoryData.Icon,
         CategoryData.Color,
         CategoryData.Notes,
-        [" Combustible "],
+        [(" Combustible ", BudgetType.Variable)],
         CategoryData.CreatedOnUtc);
 
     // Assert
@@ -587,7 +672,7 @@
         CategoryData.Icon,
         CategoryData.Color,
         CategoryData.Notes,
-        [subcategoryName],
+        [(subcategoryName, BudgetType.Variable)],
         CategoryData.CreatedOnUtc);
 
     // Assert
@@ -608,7 +693,7 @@
         CategoryData.Icon,
         CategoryData.Color,
         CategoryData.Notes,
-        ["Peajes", " peajes "],
+        [("Peajes", BudgetType.Variable), (" peajes ", BudgetType.Fixed)],
         CategoryData.CreatedOnUtc);
 
     // Assert
@@ -669,7 +754,7 @@
     var category = CategoryData.GetCategory();
 
     // Act
-    var result = category.AddSubcategory("  Estacionamiento  ", CategoryData.UpdatedOnUtc);
+    var result = category.AddSubcategory("  Estacionamiento  ", BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
     // Assert
     result.IsSuccessful.Should().BeTrue();
@@ -685,7 +770,7 @@
     var category = CategoryData.GetCategory();
 
     // Act
-    var result = category.AddSubcategory(name, CategoryData.UpdatedOnUtc);
+    var result = category.AddSubcategory(name, BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
     // Assert
     result.IsSuccessful.Should().BeFalse();
@@ -700,7 +785,7 @@
     var category = CategoryData.GetCategory();
 
     // Act
-    var result = category.AddSubcategory(new string('a', Subcategory.MaxNameLength + 1), CategoryData.UpdatedOnUtc);
+    var result = category.AddSubcategory(new string('a', Subcategory.MaxNameLength + 1), BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
     // Assert
     result.IsSuccessful.Should().BeFalse();
@@ -715,7 +800,7 @@
     var category = CategoryData.GetCategory();
 
     // Act
-    var result = category.AddSubcategory($"  {CategoryData.SubcategoryName}  ", CategoryData.UpdatedOnUtc);
+    var result = category.AddSubcategory($"  {CategoryData.SubcategoryName}  ", BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
     // Assert
     result.IsSuccessful.Should().BeFalse();
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → no compila: `CS0103`, `CS0246`

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Api/Endpoints/Categories/CreateCategory.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 using Aurora.Coinly.Application.Categories.Create;
+using Aurora.Coinly.Domain.Categories;
 using Aurora.Coinly.Domain.Transactions;
 
 namespace Aurora.Coinly.Api.Endpoints.Categories;
@@ -20,7 +21,7 @@
                     request.Icon,
                     request.Color,
                     request.Notes,
-                    request.Subcategories ?? []);
+                    [.. (request.Subcategories ?? []).Select(x => new NewSubcategory(x?.Name ?? string.Empty, x?.BudgetType))]);
 
                 Result<Guid> result = await handler.Handle(command, cancellationToken);
 
@@ -44,5 +45,10 @@
         string Icon,
         string Color,
         string? Notes,
-        IReadOnlyCollection<string>? Subcategories);
+        IReadOnlyCollection<NewSubcategoryRequest?>? Subcategories);
+
+    internal sealed record NewSubcategoryRequest(
+        string Name,
+        [property: JsonConverter(typeof(JsonStringEnumConverter))]
+        BudgetType? BudgetType);
 }
```

`src/Aurora.Coinly.Api/Endpoints/Categories/CreateSubcategory.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 using Aurora.Coinly.Application.Categories.CreateSubcategory;
+using Aurora.Coinly.Domain.Categories;
 
 namespace Aurora.Coinly.Api.Endpoints.Categories;
 
@@ -14,7 +15,7 @@
                 ICommandHandler<CreateSubcategoryCommand, Guid> handler,
                 CancellationToken cancellationToken) =>
             {
-                var command = new CreateSubcategoryCommand(id, request.Name);
+                var command = new CreateSubcategoryCommand(id, request.Name, request.BudgetType);
 
                 Result<Guid> result = await handler.Handle(command, cancellationToken);
 
@@ -32,5 +33,8 @@
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 
-    internal sealed record CreateSubcategoryRequest(string Name);
+    internal sealed record CreateSubcategoryRequest(
+        string Name,
+        [property: JsonConverter(typeof(JsonStringEnumConverter))]
+        BudgetType? BudgetType);
 }
```

`src/Aurora.Coinly.Application/Categories/Create/CreateCategoryCommand.cs` (cambios):

```diff
@@ -6,4 +6,8 @@
     string Icon,
     string Color,
     string? Notes,
-    IReadOnlyCollection<string> Subcategories) : ICommand<Guid>;
+    IReadOnlyCollection<NewSubcategory> Subcategories) : ICommand<Guid>;
+
+public sealed record NewSubcategory(
+    string Name,
+    BudgetType? BudgetType);
```

`src/Aurora.Coinly.Application/Categories/Create/CreateCategoryHandler.cs` (cambios):

```diff
@@ -43,7 +43,7 @@
             icon.Value,
             color.Value,
             command.Notes,
-            command.Subcategories,
+            [.. command.Subcategories.Select(x => (x.Name, x.BudgetType))],
             dateTimeService.UtcNow);
 
         if (!result.IsSuccessful)
```

`src/Aurora.Coinly.Application/Categories/Create/CreateCategoryValidator.cs` (cambios):

```diff
@@ -18,10 +18,15 @@
 
         RuleFor(x => x.Subcategories).NotNull();
 
-        RuleForEach(x => x.Subcategories).MustBeValidName(Subcategory.MaxNameLength);
+        RuleForEach(x => x.Subcategories).ChildRules(subcategory =>
+        {
+            subcategory.RuleFor(x => x.Name).MustBeValidName(Subcategory.MaxNameLength);
+
+            subcategory.RuleFor(x => x.BudgetType).IsInEnum();
+        });
 
         RuleFor(x => x.Subcategories)
-            .Must(x => x.Select(name => name?.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == x.Count)
+            .Must(x => x.Select(subcategory => subcategory.Name?.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == x.Count)
             .When(x => x.Subcategories is not null)
             .WithMessage("'{PropertyName}' cannot contain repeated names.");
     }
```

`src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryCommand.cs` (cambios):

```diff
@@ -2,4 +2,5 @@
 
 public sealed record CreateSubcategoryCommand(
     Guid CategoryId,
-    string Name) : ICommand<Guid>;
+    string Name,
+    BudgetType? BudgetType) : ICommand<Guid>;
```

`src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryHandler.cs` (cambios):

```diff
@@ -21,7 +21,7 @@
         }
 
         // Add subcategory
-        Result<Subcategory> result = category.AddSubcategory(command.Name, dateTimeService.UtcNow);
+        Result<Subcategory> result = category.AddSubcategory(command.Name, command.BudgetType, dateTimeService.UtcNow);
 
         if (!result.IsSuccessful)
         {
```

`src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryValidator.cs` (cambios):

```diff
@@ -9,5 +9,7 @@
         RuleFor(x => x.CategoryId).NotEmpty();
 
         RuleFor(x => x.Name).MustBeValidName(Subcategory.MaxNameLength);
+
+        RuleFor(x => x.BudgetType).IsInEnum();
     }
 }
```

`src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogHandler.cs` (cambios):

```diff
@@ -45,7 +45,7 @@
                 icon.Value,
                 color.Value,
                 null,
-                entry.Subcategories,
+                [.. entry.Subcategories.Select(x => (x.Name, x.BudgetType))],
                 utcNow);
 
             if (!category.IsSuccessful)
```

`src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs` (cambios):

```diff
@@ -11,97 +11,192 @@
             TransactionType.Expense,
             "house",
             "#6366F1",
-            ["Arriendo", "Hipoteca", "Alícuota", "Mantenimiento y reparaciones", "Jardín y limpieza", "Seguro de vivienda", "Impuestos y tasas"]),
+            [
+                new("Arriendo", BudgetType.Fixed),
+                new("Hipoteca", BudgetType.Fixed),
+                new("Alícuota", BudgetType.Fixed),
+                new("Mantenimiento y reparaciones", BudgetType.Occasional),
+                new("Jardín y limpieza", BudgetType.Variable),
+                new("Seguro de vivienda", BudgetType.Fixed),
+                new("Impuestos y tasas", BudgetType.Occasional),
+            ]),
         new(
             "Servicios básicos",
             TransactionType.Expense,
             "plug",
             "#F59E0B",
-            ["Luz", "Agua", "Gas", "Internet", "Telefonía"]),
+            [
+                new("Luz", BudgetType.Fixed),
+                new("Agua", BudgetType.Fixed),
+                new("Gas", BudgetType.Variable),
+                new("Internet", BudgetType.Fixed),
+                new("Telefonía", BudgetType.Fixed),
+            ]),
         new(
             "Víveres",
             TransactionType.Expense,
             "shopping-cart",
             "#22C55E",
-            ["Supermercado", "Tiendas", "Panadería y pastelería", "Otros alimentos"]),
+            [
+                new("Supermercado", BudgetType.Variable),
+                new("Tiendas", BudgetType.Variable),
+                new("Panadería y pastelería", BudgetType.Variable),
+                new("Otros alimentos", BudgetType.Variable),
+            ]),
         new(
             "Restaurantes y delivery",
             TransactionType.Expense,
             "utensils",
             "#F97316",
-            ["Restaurantes y cafés", "Comida rápida", "Delivery"]),
+            [
+                new("Restaurantes y cafés", BudgetType.Variable),
+                new("Comida rápida", BudgetType.Variable),
+                new("Delivery", BudgetType.Variable),
+            ]),
         new(
             "Transporte y vehículos",
             TransactionType.Expense,
             "car",
             "#3B82F6",
-            ["Combustible", "Mantenimiento y reparaciones", "Parqueo y peajes", "Tasas", "Seguro de vehículo", "Taxis y apps", "Transporte público", "Multas"]),
+            [
+                new("Combustible", BudgetType.Variable),
+                new("Mantenimiento y reparaciones", BudgetType.Occasional),
+                new("Parqueo y peajes", BudgetType.Variable),
+                new("Tasas", BudgetType.Occasional),
+                new("Seguro de vehículo", BudgetType.Fixed),
+                new("Taxis y apps", BudgetType.Variable),
+                new("Transporte público", BudgetType.Variable),
+                new("Multas", BudgetType.Occasional),
+            ]),
         new(
             "Salud",
             TransactionType.Expense,
             "heart-pulse",
             "#EF4444",
-            ["Seguro médico", "Consultas y exámenes", "Medicinas", "Suplementos", "Gimnasio"]),
+            [
+                new("Seguro médico", BudgetType.Fixed),
+                new("Consultas y exámenes", BudgetType.Variable),
+                new("Medicinas", BudgetType.Variable),
+                new("Suplementos", BudgetType.Variable),
+                new("Gimnasio", BudgetType.Fixed),
+            ]),
         new(
             "Educación",
             TransactionType.Expense,
             "graduation-cap",
             "#0EA5E9",
-            ["Colegiaturas y matrículas", "Cursos y libros", "Útiles escolares"]),
+            [
+                new("Colegiaturas y matrículas", BudgetType.Occasional),
+                new("Cursos y libros", BudgetType.Occasional),
+                new("Útiles escolares", BudgetType.Occasional),
+            ]),
         new(
             "Compras y hogar",
             TransactionType.Expense,
             "shopping-bag",
             "#EC4899",
-            ["Ropa y calzado", "Accesorios", "Joyería", "Cuidado personal", "Artículos para el hogar", "Herramientas", "Mascotas", "Papelería"]),
+            [
+                new("Ropa y calzado", BudgetType.Occasional),
+                new("Accesorios", BudgetType.Occasional),
+                new("Joyería", BudgetType.Occasional),
+                new("Cuidado personal", BudgetType.Variable),
+                new("Artículos para el hogar", BudgetType.Occasional),
+                new("Herramientas", BudgetType.Occasional),
+                new("Mascotas", BudgetType.Variable),
+                new("Papelería", BudgetType.Occasional),
+            ]),
         new(
             "Ocio y viajes",
             TransactionType.Expense,
             "plane",
             "#14B8A6",
-            ["Viajes", "Cine y teatro", "Deportes", "Paseos"]),
+            [
+                new("Viajes", BudgetType.Occasional),
+                new("Cine y teatro", BudgetType.Variable),
+                new("Deportes", BudgetType.Variable),
+                new("Paseos", BudgetType.Occasional),
+            ]),
         new(
             "Suscripciones y tecnología",
             TransactionType.Expense,
             "smartphone",
             "#8B5CF6",
-            ["Streaming", "Software", "Electrónicos"]),
+            [
+                new("Streaming", BudgetType.Fixed),
+                new("Software", BudgetType.Fixed),
+                new("Electrónicos", BudgetType.Occasional),
+            ]),
         new(
             "Finanzas e impuestos",
             TransactionType.Expense,
             "landmark",
             "#64748B",
-            ["Comisiones bancarias", "Intereses", "Préstamos", "Impuestos", "Seguridad social", "Seguro de vida", "Seguros de tarjetas", "Bienes raíces", "Trámites"]),
+            [
+                new("Comisiones bancarias", BudgetType.Variable),
+                new("Intereses", BudgetType.Variable),
+                new("Préstamos", BudgetType.Fixed),
+                new("Impuestos", BudgetType.Occasional),
+                new("Seguridad social", BudgetType.Fixed),
+                new("Seguro de vida", BudgetType.Fixed),
+                new("Seguros de tarjetas", BudgetType.Fixed),
+                new("Bienes raíces", BudgetType.Occasional),
+                new("Trámites", BudgetType.Occasional),
+            ]),
         new(
             "Trabajo y negocio",
             TransactionType.Expense,
             "briefcase",
             "#A16207",
-            ["Herramientas y software", "Equipos de trabajo", "Servicios profesionales", "Comisiones"]),
+            [
+                new("Herramientas y software", BudgetType.Fixed),
+                new("Equipos de trabajo", BudgetType.Occasional),
+                new("Servicios profesionales", BudgetType.Fixed),
+                new("Comisiones", BudgetType.Variable),
+            ]),
         new(
             "Otros",
             TransactionType.Expense,
             "ellipsis",
             "#78716C",
-            ["Regalos", "Celebraciones", "Donaciones", "Colaboraciones", "Loterías y apuestas", "Gastos menores"]),
+            [
+                new("Regalos", BudgetType.Occasional),
+                new("Celebraciones", BudgetType.Occasional),
+                new("Donaciones", BudgetType.Variable),
+                new("Colaboraciones", BudgetType.Variable),
+                new("Loterías y apuestas", BudgetType.Variable),
+                new("Gastos menores", BudgetType.Variable),
+            ]),
         new(
             "Trabajo",
             TransactionType.Income,
             "wallet",
             "#16A34A",
-            ["Sueldo", "Bonos y comisiones", "Trabajo independiente"]),
+            [
+                new("Sueldo"),
+                new("Bonos y comisiones"),
+                new("Trabajo independiente"),
+            ]),
         new(
             "Inversiones",
             TransactionType.Income,
             "trending-up",
             "#0D9488",
-            ["Intereses", "Dividendos y rendimientos", "Arriendos cobrados"]),
+            [
+                new("Intereses"),
+                new("Dividendos y rendimientos"),
+                new("Arriendos cobrados"),
+            ]),
         new(
             "Otros ingresos",
             TransactionType.Income,
             "circle-plus",
             "#84CC16",
-            ["Regalos recibidos", "Reembolsos", "Ventas", "Varios"]),
+            [
+                new("Regalos recibidos"),
+                new("Reembolsos"),
+                new("Ventas"),
+                new("Varios"),
+            ]),
     ];
 
     internal sealed record CatalogCategory(
@@ -109,5 +204,10 @@
         TransactionType Type,
         string Icon,
         string Color,
-        IReadOnlyCollection<string> Subcategories);
+        IReadOnlyCollection<CatalogSubcategory> Subcategories);
+
+    // Income subcategories have no budget type
+    internal sealed record CatalogSubcategory(
+        string Name,
+        BudgetType? BudgetType = null);
 }
```

`src/Aurora.Coinly.Domain/Categories/BudgetType.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Categories;

// How the expense arrives: the same amount every month, a different one, or only now and then
public enum BudgetType
{
    Fixed,
    Variable,
    Occasional
}
```

`src/Aurora.Coinly.Domain/Categories/Category.cs` (cambios):

```diff
@@ -51,7 +51,7 @@
         Icon icon,
         Color color,
         string? notes,
-        IReadOnlyCollection<string> subcategoryNames,
+        IReadOnlyCollection<(string Name, BudgetType? BudgetType)> subcategories,
         DateTime createdOnUtc)
     {
         BaseError? nameError = ValidateName(name);
@@ -70,9 +70,9 @@
             notes,
             createdOnUtc);
 
-        foreach (string subcategoryName in subcategoryNames)
+        foreach ((string subcategoryName, BudgetType? budgetType) in subcategories)
         {
-            Result<Subcategory> result = category.AppendSubcategory(subcategoryName, createdOnUtc);
+            Result<Subcategory> result = category.AppendSubcategory(subcategoryName, budgetType, createdOnUtc);
             if (!result.IsSuccessful)
             {
                 return Result.Fail<Category>(result.Error);
@@ -109,14 +109,14 @@
         return this;
     }
 
-    public Result<Subcategory> AddSubcategory(string name, DateTime createdOnUtc)
+    public Result<Subcategory> AddSubcategory(string name, BudgetType? budgetType, DateTime createdOnUtc)
     {
         if (IsArchived)
         {
             return Result.Fail<Subcategory>(CategoryErrors.IsArchived);
         }
 
-        Result<Subcategory> result = AppendSubcategory(name, createdOnUtc);
+        Result<Subcategory> result = AppendSubcategory(name, budgetType, createdOnUtc);
         if (result.IsSuccessful)
         {
             UpdatedOnUtc = createdOnUtc;
@@ -290,9 +290,9 @@
         return name.Trim().Length > MaxNameLength ? CategoryErrors.NameTooLong : null;
     }
 
-    private Result<Subcategory> AppendSubcategory(string name, DateTime createdOnUtc)
+    private Result<Subcategory> AppendSubcategory(string name, BudgetType? budgetType, DateTime createdOnUtc)
     {
-        Result<Subcategory> result = Subcategory.Create(this, name, createdOnUtc);
+        Result<Subcategory> result = Subcategory.Create(this, name, budgetType, createdOnUtc);
         if (!result.IsSuccessful)
         {
             return result;
```

`src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs` (cambios):

```diff
@@ -58,6 +58,14 @@
         "Category.SubcategoryRequired",
         "Transactions are registered in a subcategory, not in a category");
 
+    public static readonly BaseError BudgetTypeRequired = BaseError.Validation(
+        "Category.BudgetTypeRequired",
+        "An expense subcategory requires a budget type");
+
+    public static readonly BaseError BudgetTypeNotAllowed = BaseError.Validation(
+        "Category.BudgetTypeNotAllowed",
+        "Only an expense subcategory can have a budget type");
+
     public static readonly BaseError TypeMismatch = BaseError.Validation(
         "Category.TypeMismatch",
         "A subcategory can only be moved to a category of the same type");
```

`src/Aurora.Coinly.Domain/Categories/Subcategory.cs` (cambios):

```diff
@@ -9,6 +9,7 @@
     public Guid Id { get; private set; }
     public Guid CategoryId { get; private set; }
     public string Name { get; private set; }
+    public BudgetType? BudgetType { get; private set; }
     public bool IsArchived { get; private set; }
     public DateTime CreatedOnUtc { get; private set; }
     public DateTime? UpdatedOnUtc { get; private set; }
@@ -23,27 +24,34 @@
         Guid id,
         Guid categoryId,
         string name,
+        BudgetType? budgetType,
         DateTime createdOnUtc)
     {
         Id = id;
         CategoryId = categoryId;
         Name = name;
+        BudgetType = budgetType;
         IsArchived = false;
         CreatedOnUtc = createdOnUtc;
     }
 
-    internal static Result<Subcategory> Create(Category category, string name, DateTime createdOnUtc)
+    internal static Result<Subcategory> Create(
+        Category category,
+        string name,
+        BudgetType? budgetType,
+        DateTime createdOnUtc)
     {
-        BaseError? nameError = ValidateName(name);
-        if (nameError is not null)
+        BaseError? error = ValidateName(name) ?? ValidateBudgetType(category.Type, budgetType);
+        if (error is not null)
         {
-            return Result.Fail<Subcategory>(nameError);
+            return Result.Fail<Subcategory>(error);
         }
 
         return new Subcategory(
             Guid.NewGuid(),
             category.Id,
             name.Trim(),
+            budgetType,
             createdOnUtc)
         {
             Category = category
@@ -60,6 +68,17 @@
         return name.Trim().Length > MaxNameLength ? CategoryErrors.SubcategoryNameTooLong : null;
     }
 
+    // Mandatory, so no expense is left out of the plan without the person noticing
+    internal static BaseError? ValidateBudgetType(TransactionType type, BudgetType? budgetType)
+    {
+        if (type is TransactionType.Income)
+        {
+            return budgetType is null ? null : CategoryErrors.BudgetTypeNotAllowed;
+        }
+
+        return budgetType is null ? CategoryErrors.BudgetTypeRequired : null;
+    }
+
     internal void Rename(string name, DateTime updatedOnUtc)
     {
         Name = name;
```

`src/Aurora.Coinly.Infrastructure/Configurations/SubcategoryConfiguration.cs` (cambios):

```diff
@@ -12,6 +12,9 @@
 
         builder.Property(x => x.Name).HasMaxLength(Subcategory.MaxNameLength);
 
+        // Optional: income subcategories don't have it
+        builder.Property(x => x.BudgetType).HasConversion<string>().HasMaxLength(40);
+
         builder.Ignore(x => x.Type);
         builder.Ignore(x => x.IsAvailable);
 
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 602 tests, 0 fallos

- [x] Commit: `Require a budget type when an expense subcategory is created` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Api/Endpoints/Categories/CreateCategory.cs
git add src/Aurora.Coinly.Api/Endpoints/Categories/CreateSubcategory.cs
git add src/Aurora.Coinly.Application/Categories/Create/CreateCategoryCommand.cs
git add src/Aurora.Coinly.Application/Categories/Create/CreateCategoryHandler.cs
git add src/Aurora.Coinly.Application/Categories/Create/CreateCategoryValidator.cs
git add src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryCommand.cs
git add src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryHandler.cs
git add src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryValidator.cs
git add src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogHandler.cs
git add src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs
git add src/Aurora.Coinly.Domain/Categories/BudgetType.cs
git add src/Aurora.Coinly.Domain/Categories/Category.cs
git add src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs
git add src/Aurora.Coinly.Domain/Categories/Subcategory.cs
git add src/Aurora.Coinly.Infrastructure/Configurations/SubcategoryConfiguration.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/CategoryCommandData.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/Create/CreateCategoryHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/Create/CreateCategoryValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/CreateSubcategory/CreateSubcategoryHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/CreateSubcategory/CreateSubcategoryValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryData.cs
git add test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Require a budget type when an expense subcategory is created"
```

### Tarea 3: editar el tipo junto con el nombre

**Skill:** `domain-entity` y `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Categories/UpdateSubcategory.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryCommand.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryValidator.cs`
- Modificar: `src/Aurora.Coinly.Domain/Categories/Category.cs`
- Modificar: `src/Aurora.Coinly.Domain/Categories/Subcategory.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Categories/UpdateSubcategory/UpdateSubcategoryHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs`

COI-19.2, COI-19.3 y COI-19.5. `Category.UpdateSubcategory` sustituye a `RenameSubcategory`, con las mismas comprobaciones.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Categories/UpdateSubcategory/UpdateSubcategoryHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Categories.UpdateSubcategory;

namespace Aurora.Coinly.Application.UnitTests.Categories.UpdateSubcategory;

public sealed class UpdateSubcategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly UpdateSubcategoryHandler _handler;

    public UpdateSubcategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _handler = new UpdateSubcategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeNameAndBudgetType_When_CategoryIsOwn()
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(CategoryCommandData.UserId, BudgetType.Variable);

        // Act
        Result result = await Update(subcategory, "Revisiones", BudgetType.Occasional);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        subcategory.Name.Should().Be("Revisiones");
        subcategory.BudgetType.Should().Be(BudgetType.Occasional);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(CategoryCommandData.OtherUserId, BudgetType.Variable);

        // Act
        Result result = await Update(subcategory, subcategory.Name, BudgetType.Occasional);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
        subcategory.BudgetType.Should().Be(BudgetType.Variable);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Subcategory SeedSubcategory(Guid userId, BudgetType budgetType)
    {
        Category category = CategoryCommandData.GetExpenseCategory(userId, "Vehículo", budgetType, "Mantenimiento");
        _dbContext.Seed(c => c.Categories, category);

        return category.Subcategories.Single();
    }

    private Task<Result> Update(Subcategory subcategory, string name, BudgetType? budgetType) => _handler.Handle(
        new UpdateSubcategoryCommand(subcategory.CategoryId, subcategory.Id, name, budgetType),
        CancellationToken.None);
}
```

`test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs` (cambios):

```diff
@@ -205,14 +205,72 @@
     }
 
     [Fact]
-    public void RenameSubcategory_Should_SetName()
+    public void UpdateSubcategory_Should_ChangeOnlyTheBudgetType_WhenNameIsTheSame()
+    {
+        // Arrange
+        var subcategory = CategoryData.GetSubcategory(BudgetType.Variable);
+        var category = subcategory.Category;
+        var transaction = TransactionData.GetTransaction(subcategory, PaymentMethodData.GetPaymentMethod());
+
+        // Act
+        var result = category.UpdateSubcategory(subcategory.Id, subcategory.Name, BudgetType.Occasional, CategoryData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        subcategory.BudgetType.Should().Be(BudgetType.Occasional);
+        subcategory.Name.Should().Be(CategoryData.SubcategoryName);
+        subcategory.CategoryId.Should().Be(category.Id);
+        transaction.SubcategoryId.Should().Be(subcategory.Id);
+    }
+
+    [Theory]
+    [InlineData(TransactionType.Expense, null)]
+    [InlineData(TransactionType.Income, BudgetType.Fixed)]
+    public void UpdateSubcategory_Should_Fail_WhenBudgetTypeDoesNotMatchTheCategory(TransactionType type, BudgetType? budgetType)
+    {
+        // Arrange
+        var category = CategoryData.GetCategory(type);
+        var subcategory = category.Subcategories.First();
+        var previousBudgetType = subcategory.BudgetType;
+
+        // Act
+        var result = category.UpdateSubcategory(subcategory.Id, "Gasolina", budgetType, CategoryData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(type is TransactionType.Expense
+            ? CategoryErrors.BudgetTypeRequired
+            : CategoryErrors.BudgetTypeNotAllowed);
+        subcategory.Name.Should().Be(CategoryData.SubcategoryName);
+        subcategory.BudgetType.Should().Be(previousBudgetType);
+    }
+
+    [Fact]
+    public void UpdateSubcategory_Should_Fail_WhenCategoryIsArchived()
+    {
+        // Arrange
+        var category = CategoryData.GetCategory();
+        var subcategory = category.Subcategories.First();
+        category.Archive(CategoryData.UpdatedOnUtc);
+
+        // Act
+        var result = category.UpdateSubcategory(subcategory.Id, subcategory.Name, BudgetType.Occasional, CategoryData.UpdatedOnUtc);
+
+        // Assert
+        result.IsSuccessful.Should().BeFalse();
+        result.Error.Should().Be(CategoryErrors.IsArchived);
+        subcategory.BudgetType.Should().Be(BudgetType.Variable);
+    }
+
+    [Fact]
+    public void UpdateSubcategory_Should_SetName()
     {
         // Arrange
         var category = CategoryData.GetCategory();
         var subcategory = category.Subcategories.First();
 
         // Act
-        var result = category.RenameSubcategory(subcategory.Id, "Gasolina", CategoryData.UpdatedOnUtc);
+        var result = category.UpdateSubcategory(subcategory.Id, "Gasolina", BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
         // Assert
         result.IsSuccessful.Should().BeTrue();
@@ -222,13 +280,13 @@
     }
 
     [Fact]
-    public void RenameSubcategory_Should_Fail_WhenSubcategoryNotFound()
+    public void UpdateSubcategory_Should_Fail_WhenSubcategoryNotFound()
     {
         // Arrange
         var category = CategoryData.GetCategory();
 
         // Act
-        var result = category.RenameSubcategory(Guid.NewGuid(), "Gasolina", CategoryData.UpdatedOnUtc);
+        var result = category.UpdateSubcategory(Guid.NewGuid(), "Gasolina", BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
         // Assert
         result.IsSuccessful.Should().BeFalse();
@@ -236,14 +294,14 @@
     }
 
     [Fact]
-    public void RenameSubcategory_Should_Fail_WhenNameExists()
+    public void UpdateSubcategory_Should_Fail_WhenNameExists()
     {
         // Arrange
         var category = CategoryData.GetCategory();
         var subcategory = category.Subcategories.First();
 
         // Act
-        var result = category.RenameSubcategory(subcategory.Id, CategoryData.SecondSubcategoryName, CategoryData.UpdatedOnUtc);
+        var result = category.UpdateSubcategory(subcategory.Id, CategoryData.SecondSubcategoryName, BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
         // Assert
         result.IsSuccessful.Should().BeFalse();
@@ -541,7 +599,7 @@
     }
 
     [Fact]
-    public void RenameSubcategory_Should_Fail_WhenSubcategoryIsArchived()
+    public void UpdateSubcategory_Should_Fail_WhenSubcategoryIsArchived()
     {
         // Arrange
         var category = CategoryData.GetCategory();
@@ -549,7 +607,7 @@
         category.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);
 
         // Act
-        var result = category.RenameSubcategory(subcategory.Id, "Gasolina", CategoryData.UpdatedOnUtc);
+        var result = category.UpdateSubcategory(subcategory.Id, "Gasolina", BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
         // Assert
         result.IsSuccessful.Should().BeFalse();
@@ -809,14 +867,14 @@
 }
 
 [Fact]
-public void RenameSubcategory_Should_TrimName()
+public void UpdateSubcategory_Should_TrimName()
 {
     // Arrange
     var category = CategoryData.GetCategory();
     var subcategory = category.Subcategories.First();
 
     // Act
-    var result = category.RenameSubcategory(subcategory.Id, "  Gasolina  ", CategoryData.UpdatedOnUtc);
+    var result = category.UpdateSubcategory(subcategory.Id, "  Gasolina  ", BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
     // Assert
     result.IsSuccessful.Should().BeTrue();
@@ -826,14 +884,14 @@
 [Theory]
 [InlineData("")]
 [InlineData("   ")]
-public void RenameSubcategory_Should_Fail_WhenNameIsEmpty(string name)
+public void UpdateSubcategory_Should_Fail_WhenNameIsEmpty(string name)
 {
     // Arrange
     var category = CategoryData.GetCategory();
     var subcategory = category.Subcategories.First();
 
     // Act
-    var result = category.RenameSubcategory(subcategory.Id, name, CategoryData.UpdatedOnUtc);
+    var result = category.UpdateSubcategory(subcategory.Id, name, BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
     // Assert
     result.IsSuccessful.Should().BeFalse();
@@ -842,14 +900,14 @@
 }
 
 [Fact]
-public void RenameSubcategory_Should_Fail_WhenNameIsTooLong()
+public void UpdateSubcategory_Should_Fail_WhenNameIsTooLong()
 {
     // Arrange
     var category = CategoryData.GetCategory();
     var subcategory = category.Subcategories.First();
 
     // Act
-    var result = category.RenameSubcategory(subcategory.Id, new string('a', Subcategory.MaxNameLength + 1), CategoryData.UpdatedOnUtc);
+    var result = category.UpdateSubcategory(subcategory.Id, new string('a', Subcategory.MaxNameLength + 1), BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
     // Assert
     result.IsSuccessful.Should().BeFalse();
@@ -858,14 +916,14 @@
 }
 
 [Fact]
-public void RenameSubcategory_Should_Fail_WhenNameExistsWithSpaces()
+public void UpdateSubcategory_Should_Fail_WhenNameExistsWithSpaces()
 {
     // Arrange
     var category = CategoryData.GetCategory();
     var subcategory = category.Subcategories.First();
 
     // Act
-    var result = category.RenameSubcategory(subcategory.Id, $" {CategoryData.SecondSubcategoryName} ", CategoryData.UpdatedOnUtc);
+    var result = category.UpdateSubcategory(subcategory.Id, $" {CategoryData.SecondSubcategoryName} ", BudgetType.Variable, CategoryData.UpdatedOnUtc);
 
     // Assert
     result.IsSuccessful.Should().BeFalse();
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → no compila: `CS1061`

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS1729`

- [x] Implementar

`src/Aurora.Coinly.Api/Endpoints/Categories/UpdateSubcategory.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 using Aurora.Coinly.Application.Categories.UpdateSubcategory;
+using Aurora.Coinly.Domain.Categories;
 
 namespace Aurora.Coinly.Api.Endpoints.Categories;
 
@@ -15,7 +16,7 @@
                 ICommandHandler<UpdateSubcategoryCommand> handler,
                 CancellationToken cancellationToken) =>
             {
-                var command = new UpdateSubcategoryCommand(id, subcategoryId, request.Name);
+                var command = new UpdateSubcategoryCommand(id, subcategoryId, request.Name, request.BudgetType);
 
                 Result result = await handler.Handle(command, cancellationToken);
 
@@ -33,5 +34,8 @@
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
     }
 
-    internal sealed record UpdateSubcategoryRequest(string Name);
+    internal sealed record UpdateSubcategoryRequest(
+        string Name,
+        [property: JsonConverter(typeof(JsonStringEnumConverter))]
+        BudgetType? BudgetType);
 }
```

`src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryCommand.cs` (cambios):

```diff
@@ -3,4 +3,5 @@
 public sealed record UpdateSubcategoryCommand(
     Guid CategoryId,
     Guid SubcategoryId,
-    string Name) : ICommand;
+    string Name,
+    BudgetType? BudgetType) : ICommand;
```

`src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryHandler.cs` (cambios):

```diff
@@ -20,8 +20,12 @@
             return Result.Fail(CategoryErrors.NotFound);
         }
 
-        // Rename subcategory
-        var result = category.RenameSubcategory(command.SubcategoryId, command.Name, dateTimeService.UtcNow);
+        // Update subcategory
+        var result = category.UpdateSubcategory(
+            command.SubcategoryId,
+            command.Name,
+            command.BudgetType,
+            dateTimeService.UtcNow);
 
         if (!result.IsSuccessful)
         {
```

`src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryValidator.cs` (cambios):

```diff
@@ -11,5 +11,7 @@
         RuleFor(x => x.SubcategoryId).NotEmpty();
 
         RuleFor(x => x.Name).MustBeValidName(Subcategory.MaxNameLength);
+
+        RuleFor(x => x.BudgetType).IsInEnum();
     }
 }
```

`src/Aurora.Coinly.Domain/Categories/Category.cs` (cambios):

```diff
@@ -125,7 +125,11 @@
         return result;
     }
 
-    public Result<Category> RenameSubcategory(Guid subcategoryId, string name, DateTime updatedOnUtc)
+    public Result<Category> UpdateSubcategory(
+        Guid subcategoryId,
+        string name,
+        BudgetType? budgetType,
+        DateTime updatedOnUtc)
     {
         if (IsArchived)
         {
@@ -143,10 +147,10 @@
             return Result.Fail<Category>(CategoryErrors.SubcategoryIsArchived);
         }
 
-        BaseError? nameError = Subcategory.ValidateName(name);
-        if (nameError is not null)
+        BaseError? error = Subcategory.ValidateName(name) ?? Subcategory.ValidateBudgetType(Type, budgetType);
+        if (error is not null)
         {
-            return Result.Fail<Category>(nameError);
+            return Result.Fail<Category>(error);
         }
 
         string trimmedName = name.Trim();
@@ -155,7 +159,7 @@
             return Result.Fail<Category>(CategoryErrors.SubcategoryNameAlreadyExists);
         }
 
-        subcategory.Rename(trimmedName, updatedOnUtc);
+        subcategory.Update(trimmedName, budgetType, updatedOnUtc);
         UpdatedOnUtc = updatedOnUtc;
 
         return this;
```

`src/Aurora.Coinly.Domain/Categories/Subcategory.cs` (cambios):

```diff
@@ -79,9 +79,10 @@
         return budgetType is null ? CategoryErrors.BudgetTypeRequired : null;
     }
 
-    internal void Rename(string name, DateTime updatedOnUtc)
+    internal void Update(string name, BudgetType? budgetType, DateTime updatedOnUtc)
     {
         Name = name;
+        BudgetType = budgetType;
         UpdatedOnUtc = updatedOnUtc;
     }
 
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 608 tests, 0 fallos

- [x] Commit: `Edit the budget type of a subcategory with its name` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Api/Endpoints/Categories/UpdateSubcategory.cs
git add src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryCommand.cs
git add src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryHandler.cs
git add src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryValidator.cs
git add src/Aurora.Coinly.Domain/Categories/Category.cs
git add src/Aurora.Coinly.Domain/Categories/Subcategory.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/UpdateSubcategory/UpdateSubcategoryHandlerTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Edit the budget type of a subcategory with its name"
```

### Tarea 4: mostrar el tipo de cada subcategoría

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`
- Modificar: `src/Aurora.Coinly.Application/Categories/GetById/CategoryResponse.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/GetById/GetCategoryByIdHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/GetList/CategorySummaryResponse.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/GetList/GetCategoryListHandler.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/GetById/GetCategoryByIdHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/GetList/GetCategoryListHandlerTests.cs`

COI-19.1, COI-19.2 y COI-19.4. Las dos consultas de categorías lo devuelven como texto, y los ejemplos de `Aurora.Coinly.Api.http` lo envían.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Categories/GetById/GetCategoryByIdHandlerTests.cs` (cambios):

```diff
@@ -34,6 +34,7 @@
         result.Value.Color.Should().Be(CategoryCommandData.ColorValue);
         result.Value.IsArchived.Should().BeFalse();
         result.Value.Subcategories.Select(x => (x.Name, x.IsArchived)).Should().Equal(("Combustible", false), ("Peajes", true));
+        result.Value.Subcategories.Should().OnlyContain(x => x.BudgetType == BudgetType.Variable);
     }
 
     [Fact]
```

`test/Aurora.Coinly.Application.UnitTests/Categories/GetList/GetCategoryListHandlerTests.cs` (cambios):

```diff
@@ -69,6 +69,24 @@
         result.Value.Should().ContainSingle().Which.Name.Should().Be("Salario");
     }
 
+    [Fact]
+    public async Task Should_ReturnBudgetTypeOnlyInExpenses_When_ThereAreBothTypes()
+    {
+        // Arrange
+        Category studies = CategoryCommandData.GetExpenseCategory(CategoryCommandData.UserId, "Educación", BudgetType.Occasional, "Matrícula");
+        Category salary = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Salario", TransactionType.Income, "Sueldo");
+        _dbContext.Seed(c => c.Categories, studies, salary);
+
+        // Act
+        Result<IReadOnlyCollection<CategorySummaryResponse>> result = await _handler.Handle(new GetCategoryListQuery(null, false), CancellationToken.None);
+
+        // Assert
+        result.Value.SelectMany(x => x.Subcategories)
+            .Select(x => (x.Name, x.BudgetType))
+            .Should()
+            .BeEquivalentTo([("Matrícula", BudgetType.Occasional), ("Sueldo", (BudgetType?)null)]);
+    }
+
     [Fact]
     public async Task Should_ExcludeCategoriesOfOtherUsers()
     {
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS1061`

- [x] Implementar

`src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (cambios):

```diff
@@ -29,7 +29,10 @@
   "icon": "car",
   "color": "#1E88E5",
   "notes": null,
-  "subcategories": ["Combustible", "Peajes"]
+  "subcategories": [
+    { "name": "Combustible", "budgetType": "Variable" },
+    { "name": "Matrícula", "budgetType": "Occasional" }
+  ]
 }
 
 ### Load the starter category catalog (only for a user with no categories)
@@ -68,22 +71,24 @@
 PUT {{host}}/categories/{{categoryId}}/reactivate
 Authorization: Bearer {{token}}
 
-### Create a subcategory
+### Create a subcategory (budgetType: Fixed, Variable or Occasional; null in an income category)
 POST {{host}}/categories/{{categoryId}}/subcategories
 Authorization: Bearer {{token}}
 Content-Type: application/json
 
 {
-  "name": "Parqueo"
+  "name": "Parqueo",
+  "budgetType": "Fixed"
 }
 
-### Rename a subcategory
+### Edit the name and the budget type of a subcategory
 PUT {{host}}/categories/{{categoryId}}/subcategories/{{subcategoryId}}
 Authorization: Bearer {{token}}
 Content-Type: application/json
 
 {
-  "name": "Peajes y parqueos"
+  "name": "Peajes y parqueos",
+  "budgetType": "Variable"
 }
 
 ### Move a subcategory to another category
```

`src/Aurora.Coinly.Application/Categories/GetById/CategoryResponse.cs` (cambios):

```diff
@@ -15,4 +15,6 @@
 public sealed record SubcategoryResponse(
     Guid SubcategoryId,
     string Name,
+    [property: JsonConverter(typeof(JsonStringEnumConverter))]
+    BudgetType? BudgetType,
     bool IsArchived);
```

`src/Aurora.Coinly.Application/Categories/GetById/GetCategoryByIdHandler.cs` (cambios):

```diff
@@ -32,6 +32,10 @@
             category.IsArchived,
             [.. category.Subcategories
                 .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
-                .Select(x => new SubcategoryResponse(x.Id, x.Name, x.IsArchived || category.IsArchived))]);
+                .Select(x => new SubcategoryResponse(
+                    x.Id,
+                    x.Name,
+                    x.BudgetType,
+                    x.IsArchived || category.IsArchived))]);
     }
 }
```

`src/Aurora.Coinly.Application/Categories/GetList/CategorySummaryResponse.cs` (cambios):

```diff
@@ -15,4 +15,6 @@
 public sealed record SubcategorySummaryResponse(
     Guid SubcategoryId,
     string Name,
+    [property: JsonConverter(typeof(JsonStringEnumConverter))]
+    BudgetType? BudgetType,
     bool IsArchived);
```

`src/Aurora.Coinly.Application/Categories/GetList/GetCategoryListHandler.cs` (cambios):

```diff
@@ -45,5 +45,9 @@
         [.. category.Subcategories
             .Where(x => showArchived || !x.IsArchived)
             .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
-            .Select(x => new SubcategorySummaryResponse(x.Id, x.Name, x.IsArchived || category.IsArchived))]);
+            .Select(x => new SubcategorySummaryResponse(
+                x.Id,
+                x.Name,
+                x.BudgetType,
+                x.IsArchived || category.IsArchived))]);
 }
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 609 tests, 0 fallos

- [x] Commit: `Show the budget type of every subcategory` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Api/Aurora.Coinly.Api.http
git add src/Aurora.Coinly.Application/Categories/GetById/CategoryResponse.cs
git add src/Aurora.Coinly.Application/Categories/GetById/GetCategoryByIdHandler.cs
git add src/Aurora.Coinly.Application/Categories/GetList/CategorySummaryResponse.cs
git add src/Aurora.Coinly.Application/Categories/GetList/GetCategoryListHandler.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/GetById/GetCategoryByIdHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/GetList/GetCategoryListHandlerTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Show the budget type of every subcategory"
```

### Tarea 5: `RecurringAmount` y `Budget`

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Domain/Budgets/Budget.cs`
- Crear: `src/Aurora.Coinly.Domain/Budgets/BudgetErrors.cs`
- Modificar: `src/Aurora.Coinly.Domain/Categories/Subcategory.cs`
- Crear: `src/Aurora.Coinly.Domain/Shared/AmountVersion.cs`
- Crear: `src/Aurora.Coinly.Domain/Shared/RecurringAmount.cs`
- Crear: `src/Aurora.Coinly.Domain/Shared/RecurringAmountErrors.cs`
- Modificar: `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Test (crear): `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetData.cs`
- Test (crear): `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs`

COI-20.1 y COI-20.4. La lógica de un monto que se repite cada mes va en una clase base, porque la comparten los cuatro agregados de este plan. `Budget` solo dice a qué se ata. `Subcategory.ValidateAvailability()` saca de `Transaction` la comprobación de archivado, para no escribirla dos veces.

`_amounts` es `private protected` y no `private`: EF no encuentra un campo privado en una clase base que no está mapeada.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetData.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.UnitTests.Categories;

namespace Aurora.Coinly.Domain.UnitTests.Budgets;

internal static class BudgetData
{
    public const decimal Amount = 400m;
    public static readonly DateOnly StartMonth = new(2026, 3, 1);
    public static readonly DateOnly Today = new(2026, 3, 15);
    public static readonly DateTime CreatedOnUtc = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 5, 10, 12, 0, 0, DateTimeKind.Utc);

    public static DateOnly Month(int month, int year = 2026) => new(year, month, 1);

    // 400 USD every month from March 2026
    public static Budget GetBudget(DateOnly? startMonth = null, DateOnly? lastMonth = null) =>
        CreateBudget(startMonth: startMonth, lastMonth: lastMonth).Value;

    public static Result<Budget> CreateBudget(
        Subcategory? subcategory = null,
        decimal amount = Amount,
        DateOnly? startMonth = null,
        DateOnly? lastMonth = null,
        DateOnly? today = null)
    {
        Subcategory target = subcategory ?? CategoryData.GetSubcategory(BudgetType.Variable);

        return Budget.Create(
            target.Category.UserId,
            target,
            new Money(amount, Currency.Usd),
            startMonth ?? StartMonth,
            lastMonth,
            today ?? Today,
            CreatedOnUtc);
    }
}
```

`test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.UnitTests.Categories;
using static Aurora.Coinly.Domain.UnitTests.Budgets.BudgetData;

namespace Aurora.Coinly.Domain.UnitTests.Budgets;

public class BudgetTests : BaseTest
{
    [Fact]
    public void Create_Should_SetProperties()
    {
        // Arrange
        var subcategory = CategoryData.GetSubcategory(BudgetType.Fixed);

        // Act: any day of the month means the month
        var result = CreateBudget(subcategory, 45m, new DateOnly(2026, 3, 20), new DateOnly(2026, 8, 31));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        var budget = result.Value;
        budget.UserId.Should().Be(subcategory.Category.UserId);
        budget.SubcategoryId.Should().Be(subcategory.Id);
        budget.Subcategory.Should().BeSameAs(subcategory);
        budget.Currency.Should().Be(Currency.Usd);
        budget.StartMonth.Should().Be(Month(3));
        budget.LastMonth.Should().Be(Month(8));
        budget.CreatedOnUtc.Should().Be(CreatedOnUtc);
        budget.UpdatedOnUtc.Should().BeNull();
        budget.Amounts.Select(x => (x.FromMonth, x.Amount)).Should().Equal((Month(3), new Money(45m, Currency.Usd)));
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryIsNotFixedOrVariable()
    {
        // Arrange
        var occasional = CategoryData.GetSubcategory(BudgetType.Occasional);
        var income = CategoryData.GetCategory(TransactionType.Income).Subcategories.First();

        // Act & Assert
        AssertFails(CreateBudget(occasional), BudgetErrors.TypeNotAllowed);
        AssertFails(CreateBudget(income), BudgetErrors.TypeNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryOrCategoryIsArchived()
    {
        // Arrange
        var archived = CategoryData.GetSubcategory(BudgetType.Fixed);
        archived.Category.ArchiveSubcategory(archived.Id, CreatedOnUtc);
        var inArchivedCategory = CategoryData.GetSubcategory(BudgetType.Fixed);
        inArchivedCategory.Category.Archive(CreatedOnUtc);

        // Act & Assert
        AssertFails(CreateBudget(archived), CategoryErrors.SubcategoryIsArchived);
        AssertFails(CreateBudget(inArchivedCategory), CategoryErrors.IsArchived);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_Should_Fail_WhenAmountIsNotPositive(decimal amount) =>
        AssertFails(CreateBudget(amount: amount), RecurringAmountErrors.InvalidAmount);

    [Fact]
    public void Create_Should_Fail_WhenStartMonthHasPassed() =>
        AssertFails(CreateBudget(startMonth: Month(2)), RecurringAmountErrors.MonthInPast);

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void Create_Should_AcceptThePreviousMonth_OnlyOnTheFirstDayInUtc(int day, bool isAccepted)
    {
        // Act: on April 1 in UTC it is still March 31 in Ecuador
        var result = CreateBudget(startMonth: Month(3), today: new DateOnly(2026, 4, day));

        // Assert
        result.IsSuccessful.Should().Be(isAccepted);
    }

    [Fact]
    public void Create_Should_Fail_WhenLastMonthIsBeforeStartMonth()
    {
        AssertFails(CreateBudget(startMonth: Month(5), lastMonth: Month(4)), RecurringAmountErrors.LastMonthBeforeStart);
        CreateBudget(startMonth: Month(5), lastMonth: Month(5)).IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void GetAmount_Should_RepeatEveryMonthFromTheFirst()
    {
        // Arrange
        var budget = GetBudget();

        // Act & Assert
        budget.GetAmount(Month(2)).Should().BeNull();
        budget.GetAmount(new DateOnly(2026, 3, 31)).Should().Be(new Money(Amount, Currency.Usd));
        budget.GetAmount(Month(12)).Should().Be(new Money(Amount, Currency.Usd));
        budget.GetAmount(Month(7, 2027)).Should().Be(new Money(Amount, Currency.Usd));
    }

    [Fact]
    public void GetAmount_Should_ReturnNothing_AfterTheLastMonth()
    {
        // Arrange
        var budget = GetBudget(lastMonth: Month(5));

        // Act & Assert
        budget.GetAmount(Month(5)).Should().NotBeNull();
        budget.GetAmount(Month(6)).Should().BeNull();
    }

    [Theory]
    [InlineData(1, 2, false)]
    [InlineData(1, 3, true)]
    [InlineData(4, 4, true)]
    [InlineData(5, null, true)]
    [InlineData(6, null, false)]
    [InlineData(1, null, true)]
    public void Overlaps_Should_CompareMonths(int startMonth, int? lastMonth, bool expected)
    {
        // Arrange: from March to May
        var budget = GetBudget(lastMonth: Month(5));

        // Act
        var overlaps = budget.Overlaps(Month(startMonth), lastMonth is null ? null : Month(lastMonth.Value));

        // Assert
        overlaps.Should().Be(expected);
    }

    private static void AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }
}
```

`test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 ﻿global using Aurora.Coinly.Domain.Abstractions;
+global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
 global using Aurora.Coinly.Domain.Methods;
 global using Aurora.Coinly.Domain.Shared;
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Domain/Budgets/Budget.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.Categories;

namespace Aurora.Coinly.Domain.Budgets;

// What a person expects to spend every month in a fixed or variable subcategory
public sealed class Budget : RecurringAmount
{
    public Guid SubcategoryId { get; private set; }
    public Subcategory Subcategory { get; private set; } = null!;

    private Budget() { } // EF Core

    private Budget(
        Guid id,
        Guid userId,
        Subcategory subcategory,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateTime createdOnUtc) : base(id, userId, amount, startMonth, lastMonth, createdOnUtc)
    {
        SubcategoryId = subcategory.Id;
        Subcategory = subcategory;
    }

    public static Result<Budget> Create(
        Guid userId,
        Subcategory subcategory,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateOnly today,
        DateTime createdOnUtc)
    {
        var budget = new Budget(
            Guid.NewGuid(),
            userId,
            subcategory,
            amount,
            startMonth,
            lastMonth,
            createdOnUtc);

        BaseError? error = budget.ValidateCreation(today);

        return error is null ? budget : Result.Fail<Budget>(error);
    }

    protected override BaseError? ValidateTarget() =>
        Subcategory.ValidateAvailability() ??
        (Subcategory.BudgetType is BudgetType.Fixed or BudgetType.Variable ? null : BudgetErrors.TypeNotAllowed);
}
```

`src/Aurora.Coinly.Domain/Budgets/BudgetErrors.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Budgets;

public static class BudgetErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "Budget.NotFound",
        "The budget with the specified identifier was not found");

    public static readonly BaseError AlreadyExists = BaseError.Conflict(
        "Budget.AlreadyExists",
        "The subcategory already has a budget in those months");

    public static readonly BaseError TypeNotAllowed = BaseError.Validation(
        "Budget.TypeNotAllowed",
        "Only a fixed or variable expense subcategory can have a monthly budget");
}
```

`src/Aurora.Coinly.Domain/Categories/Subcategory.cs` (cambios):

```diff
@@ -79,6 +79,16 @@
         return budgetType is null ? CategoryErrors.BudgetTypeRequired : null;
     }
 
+    internal BaseError? ValidateAvailability()
+    {
+        if (Category.IsArchived)
+        {
+            return CategoryErrors.IsArchived;
+        }
+
+        return IsArchived ? CategoryErrors.SubcategoryIsArchived : null;
+    }
+
     internal void Update(string name, BudgetType? budgetType, DateTime updatedOnUtc)
     {
         Name = name;
```

`src/Aurora.Coinly.Domain/Shared/AmountVersion.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Shared;

// The amount that applies from a month until the next version
public sealed class AmountVersion
{
    public Guid Id { get; private set; }
    public DateOnly FromMonth { get; private set; }
    public Money Amount { get; private set; }

    private AmountVersion() { } // EF Core

    private AmountVersion(Guid id, DateOnly fromMonth, Money amount)
    {
        Id = id;
        FromMonth = fromMonth;
        Amount = amount;
    }

    internal static AmountVersion Create(DateOnly fromMonth, Money amount) => new(Guid.NewGuid(), fromMonth, amount);
}
```

`src/Aurora.Coinly.Domain/Shared/RecurringAmount.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Shared;

// An amount that repeats every month until it changes or ends. Months are stored as their first day,
// and every method accepts any day of the month
public abstract class RecurringAmount : BaseEntity
{
    // Not private: EF doesn't find a private field of a base class that isn't mapped
    private protected readonly List<AmountVersion> _amounts = [];

    public Guid UserId { get; private set; }
    public DateOnly StartMonth { get; private set; }
    public DateOnly? LastMonth { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public Currency Currency => _amounts[0].Amount.Currency;
    public IReadOnlyCollection<AmountVersion> Amounts => _amounts.AsReadOnly();

    protected RecurringAmount() : base(Guid.Empty) { } // EF Core

    protected RecurringAmount(
        Guid id,
        Guid userId,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateTime createdOnUtc) : base(id)
    {
        UserId = userId;
        StartMonth = ToMonth(startMonth);
        LastMonth = lastMonth is null ? null : ToMonth(lastMonth.Value);
        CreatedOnUtc = createdOnUtc;

        _amounts.Add(AmountVersion.Create(StartMonth, amount));
    }

    // Nothing when the month is before the starting one or after the last one
    public Money? GetAmount(DateOnly month)
    {
        DateOnly target = ToMonth(month);
        if (!Overlaps(target, target))
        {
            return null;
        }

        return _amounts
            .Where(x => x.FromMonth <= target)
            .MaxBy(x => x.FromMonth)!
            .Amount;
    }

    public bool Overlaps(DateOnly startMonth, DateOnly? lastMonth) =>
        StartMonth <= ToMonth(lastMonth ?? DateOnly.MaxValue) &&
        ToMonth(startMonth) <= (LastMonth ?? DateOnly.MaxValue);

    // What the amount is for (a subcategory, a wallet) may stop admitting it: archived, or with other type
    protected abstract BaseError? ValidateTarget();

    protected BaseError? ValidateCreation(DateOnly today)
    {
        BaseError? error = ValidateTarget();
        if (error is not null)
        {
            return error;
        }

        if (_amounts[0].Amount.Amount <= 0)
        {
            return RecurringAmountErrors.InvalidAmount;
        }

        if (StartMonth < GetCurrentMonth(today))
        {
            return RecurringAmountErrors.MonthInPast;
        }

        return LastMonth < StartMonth ? RecurringAmountErrors.LastMonthBeforeStart : null;
    }

    protected static DateOnly ToMonth(DateOnly date) => new(date.Year, date.Month, 1);

    // Today is in UTC: on the last night of the month it is already the next one, so yesterday counts too
    private static DateOnly GetCurrentMonth(DateOnly today) => ToMonth(today.AddDays(-1));
}
```

`src/Aurora.Coinly.Domain/Shared/RecurringAmountErrors.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.Shared;

public static class RecurringAmountErrors
{
    public static readonly BaseError InvalidAmount = BaseError.Validation(
        "RecurringAmount.InvalidAmount",
        "The amount must be greater than zero");

    public static readonly BaseError MonthInPast = BaseError.Validation(
        "RecurringAmount.MonthInPast",
        "The month has already passed");

    public static readonly BaseError LastMonthBeforeStart = BaseError.Validation(
        "RecurringAmount.LastMonthBeforeStart",
        "The last month must be the starting month or a later one");
}
```

`src/Aurora.Coinly.Domain/Transactions/Transaction.cs` (cambios):

```diff
@@ -470,12 +470,7 @@
             return CategoryErrors.InvalidType;
         }
 
-        if (subcategory.Category.IsArchived)
-        {
-            return CategoryErrors.IsArchived;
-        }
-
-        return subcategory.IsArchived ? CategoryErrors.SubcategoryIsArchived : null;
+        return subcategory.ValidateAvailability();
     }
 
     // An expense goes with a payment method and an income with a wallet, never the other way around
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 626 tests, 0 fallos

- [x] Commit: `Add monthly budgets that repeat until they end` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Budgets/Budget.cs
git add src/Aurora.Coinly.Domain/Budgets/BudgetErrors.cs
git add src/Aurora.Coinly.Domain/Categories/Subcategory.cs
git add src/Aurora.Coinly.Domain/Shared/AmountVersion.cs
git add src/Aurora.Coinly.Domain/Shared/RecurringAmount.cs
git add src/Aurora.Coinly.Domain/Shared/RecurringAmountErrors.cs
git add src/Aurora.Coinly.Domain/Transactions/Transaction.cs
git add test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetData.cs
git add test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Add monthly budgets that repeat until they end"
```

### Tarea 6: cambiar, terminar y eliminar un monto que se repite

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Shared/AmountVersion.cs`
- Modificar: `src/Aurora.Coinly.Domain/Shared/RecurringAmount.cs`
- Modificar: `src/Aurora.Coinly.Domain/Shared/RecurringAmountErrors.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs`

COI-20.2, COI-20.3 y COI-20.4. Los tests se escriben sobre `Budget`, que es el primer agregado que lo usa, y cubren la lógica común de los cuatro.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs` (completo):

```csharp
using Aurora.Coinly.Domain.UnitTests.Categories;
using static Aurora.Coinly.Domain.UnitTests.Budgets.BudgetData;

namespace Aurora.Coinly.Domain.UnitTests.Budgets;

public class BudgetTests : BaseTest
{
    [Fact]
    public void Create_Should_SetProperties()
    {
        // Arrange
        var subcategory = CategoryData.GetSubcategory(BudgetType.Fixed);

        // Act: any day of the month means the month
        var result = CreateBudget(subcategory, 45m, new DateOnly(2026, 3, 20), new DateOnly(2026, 8, 31));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        var budget = result.Value;
        budget.UserId.Should().Be(subcategory.Category.UserId);
        budget.SubcategoryId.Should().Be(subcategory.Id);
        budget.Subcategory.Should().BeSameAs(subcategory);
        budget.Currency.Should().Be(Currency.Usd);
        budget.StartMonth.Should().Be(Month(3));
        budget.LastMonth.Should().Be(Month(8));
        budget.CreatedOnUtc.Should().Be(CreatedOnUtc);
        budget.UpdatedOnUtc.Should().BeNull();
        budget.Amounts.Select(x => (x.FromMonth, x.Amount)).Should().Equal((Month(3), new Money(45m, Currency.Usd)));
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryIsNotFixedOrVariable()
    {
        // Arrange
        var occasional = CategoryData.GetSubcategory(BudgetType.Occasional);
        var income = CategoryData.GetCategory(TransactionType.Income).Subcategories.First();

        // Act & Assert
        AssertFails(CreateBudget(occasional), BudgetErrors.TypeNotAllowed);
        AssertFails(CreateBudget(income), BudgetErrors.TypeNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryOrCategoryIsArchived()
    {
        // Arrange
        var archived = CategoryData.GetSubcategory(BudgetType.Fixed);
        archived.Category.ArchiveSubcategory(archived.Id, CreatedOnUtc);
        var inArchivedCategory = CategoryData.GetSubcategory(BudgetType.Fixed);
        inArchivedCategory.Category.Archive(CreatedOnUtc);

        // Act & Assert
        AssertFails(CreateBudget(archived), CategoryErrors.SubcategoryIsArchived);
        AssertFails(CreateBudget(inArchivedCategory), CategoryErrors.IsArchived);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_Should_Fail_WhenAmountIsNotPositive(decimal amount) =>
        AssertFails(CreateBudget(amount: amount), RecurringAmountErrors.InvalidAmount);

    [Fact]
    public void Create_Should_Fail_WhenStartMonthHasPassed() =>
        AssertFails(CreateBudget(startMonth: Month(2)), RecurringAmountErrors.MonthInPast);

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void Create_Should_AcceptThePreviousMonth_OnlyOnTheFirstDayInUtc(int day, bool isAccepted)
    {
        // Act: on April 1 in UTC it is still March 31 in Ecuador
        var result = CreateBudget(startMonth: Month(3), today: new DateOnly(2026, 4, day));

        // Assert
        result.IsSuccessful.Should().Be(isAccepted);
    }

    [Fact]
    public void Create_Should_Fail_WhenLastMonthIsBeforeStartMonth()
    {
        AssertFails(CreateBudget(startMonth: Month(5), lastMonth: Month(4)), RecurringAmountErrors.LastMonthBeforeStart);
        CreateBudget(startMonth: Month(5), lastMonth: Month(5)).IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void GetAmount_Should_RepeatEveryMonthFromTheFirst()
    {
        // Arrange
        var budget = GetBudget();

        // Act & Assert
        budget.GetAmount(Month(2)).Should().BeNull();
        budget.GetAmount(new DateOnly(2026, 3, 31)).Should().Be(new Money(Amount, Currency.Usd));
        budget.GetAmount(Month(12)).Should().Be(new Money(Amount, Currency.Usd));
        budget.GetAmount(Month(7, 2027)).Should().Be(new Money(Amount, Currency.Usd));
    }

    [Fact]
    public void GetAmount_Should_ReturnNothing_AfterTheLastMonth()
    {
        // Arrange
        var budget = GetBudget(lastMonth: Month(5));

        // Act & Assert
        budget.GetAmount(Month(5)).Should().NotBeNull();
        budget.GetAmount(Month(6)).Should().BeNull();
    }

    [Theory]
    [InlineData(1, 2, false)]
    [InlineData(1, 3, true)]
    [InlineData(4, 4, true)]
    [InlineData(5, null, true)]
    [InlineData(6, null, false)]
    [InlineData(1, null, true)]
    public void Overlaps_Should_CompareMonths(int startMonth, int? lastMonth, bool expected)
    {
        // Arrange: from March to May
        var budget = GetBudget(lastMonth: Month(5));

        // Act
        var overlaps = budget.Overlaps(Month(startMonth), lastMonth is null ? null : Month(lastMonth.Value));

        // Assert
        overlaps.Should().Be(expected);
    }

    [Fact]
    public void ChangeAmount_Should_KeepThePreviousMonths()
    {
        // Arrange
        var budget = GetBudget();

        // Act
        var result = budget.ChangeAmount(450m, new DateOnly(2026, 5, 20), Today, UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        GetAmounts(budget, 3, 4, 5, 6).Should().Equal(400m, 400m, 450m, 450m);
        budget.GetAmount(Month(1, 2027)).Should().Be(new Money(450m, Currency.Usd));
        budget.UpdatedOnUtc.Should().Be(UpdatedOnUtc);
    }

    [Fact]
    public void ChangeAmount_Should_KeepLaterChanges()
    {
        // Arrange
        var budget = GetBudget();
        budget.ChangeAmount(450m, Month(5), Today, UpdatedOnUtc);

        // Act
        var result = budget.ChangeAmount(420m, Month(4), Today, UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        GetAmounts(budget, 3, 4, 5, 6).Should().Equal(400m, 420m, 450m, 450m);
    }

    [Fact]
    public void ChangeAmount_Should_ReplaceTheAmount_WhenThatMonthAlreadyChanged()
    {
        // Arrange
        var budget = GetBudget();
        budget.ChangeAmount(450m, Month(5), Today, UpdatedOnUtc);

        // Act
        budget.ChangeAmount(500m, Month(5), Today, UpdatedOnUtc);
        budget.ChangeAmount(410m, Month(3), Today, UpdatedOnUtc);

        // Assert
        GetAmounts(budget, 3, 4, 5).Should().Equal(410m, 410m, 500m);
        budget.Amounts.Should().HaveCount(2);
    }

    [Fact]
    public void ChangeAmount_Should_ChangeNothing_WhenItIsRefused()
    {
        // Arrange: from April to June
        var budget = GetBudget(startMonth: Month(4), lastMonth: Month(6));

        // Act & Assert
        AssertFails(budget.ChangeAmount(0m, Month(5), Today, UpdatedOnUtc), RecurringAmountErrors.InvalidAmount);
        AssertFails(budget.ChangeAmount(450m, Month(2), Today, UpdatedOnUtc), RecurringAmountErrors.MonthInPast);
        AssertFails(budget.ChangeAmount(450m, Month(3), Today, UpdatedOnUtc), RecurringAmountErrors.MonthOutOfRange);
        AssertFails(budget.ChangeAmount(450m, Month(7), Today, UpdatedOnUtc), RecurringAmountErrors.MonthOutOfRange);
        AssertFails(budget.ChangeAmount(450m, Month(8), new DateOnly(2026, 8, 15), UpdatedOnUtc), RecurringAmountErrors.HasEnded);
        budget.Amounts.Should().ContainSingle().Which.Amount.Amount.Should().Be(Amount);
        budget.UpdatedOnUtc.Should().BeNull();
    }

    [Fact]
    public void Changes_Should_Fail_WhenSubcategoryNoLongerAdmitsThem()
    {
        // Arrange
        var archived = GetBudget();
        archived.Subcategory.Category.ArchiveSubcategory(archived.SubcategoryId, UpdatedOnUtc);
        var occasional = GetBudget();
        occasional.Subcategory.Category.UpdateSubcategory(
            occasional.SubcategoryId,
            occasional.Subcategory.Name,
            BudgetType.Occasional,
            UpdatedOnUtc);

        // Act & Assert
        AssertFails(archived.ChangeAmount(450m, Month(5), Today, UpdatedOnUtc), CategoryErrors.SubcategoryIsArchived);
        AssertFails(archived.SetLastMonth(Month(5), Today, UpdatedOnUtc), CategoryErrors.SubcategoryIsArchived);
        AssertFails(occasional.ChangeAmount(450m, Month(5), Today, UpdatedOnUtc), BudgetErrors.TypeNotAllowed);
        AssertFails(occasional.SetLastMonth(null, Today, UpdatedOnUtc), BudgetErrors.TypeNotAllowed);
    }

    [Fact]
    public void SetLastMonth_Should_EndItAndDropLaterChanges()
    {
        // Arrange
        var budget = GetBudget();
        budget.ChangeAmount(450m, Month(5), Today, UpdatedOnUtc);
        budget.ChangeAmount(500m, Month(8), Today, UpdatedOnUtc);

        // Act
        var result = budget.SetLastMonth(new DateOnly(2026, 6, 30), Today, UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        budget.LastMonth.Should().Be(Month(6));
        GetAmounts(budget, 3, 5, 6, 7).Should().Equal(400m, 450m, 450m, null);
        budget.Amounts.Should().HaveCount(2);
        budget.UpdatedOnUtc.Should().Be(UpdatedOnUtc);
    }

    [Fact]
    public void SetLastMonth_Should_MoveItOrTakeItOff()
    {
        // Arrange
        var budget = GetBudget(lastMonth: Month(6));

        // Act & Assert
        budget.SetLastMonth(Month(9), Today, UpdatedOnUtc).IsSuccessful.Should().BeTrue();
        budget.LastMonth.Should().Be(Month(9));
        budget.SetLastMonth(null, Today, UpdatedOnUtc).IsSuccessful.Should().BeTrue();
        budget.LastMonth.Should().BeNull();
        budget.GetAmount(Month(3, 2028)).Should().NotBeNull();
    }

    [Fact]
    public void SetLastMonth_Should_AcceptThePreviousMonth_AndCannotBeUndone()
    {
        // Arrange
        var budget = GetBudget();
        var today = new DateOnly(2026, 5, 10);

        // Act
        var result = budget.SetLastMonth(Month(4), today, UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        GetAmounts(budget, 4, 5).Should().Equal(400m, null);
        AssertFails(budget.SetLastMonth(null, today, UpdatedOnUtc), RecurringAmountErrors.HasEnded);
    }

    [Fact]
    public void SetLastMonth_Should_ChangeNothing_WhenItIsRefused()
    {
        // Arrange
        var budget = GetBudget(lastMonth: Month(6));

        // Act & Assert
        AssertFails(budget.SetLastMonth(Month(2), Today, UpdatedOnUtc), RecurringAmountErrors.LastMonthBeforeStart);
        AssertFails(budget.SetLastMonth(Month(3), new DateOnly(2026, 5, 10), UpdatedOnUtc), RecurringAmountErrors.MonthInPast);
        AssertFails(budget.SetLastMonth(null, new DateOnly(2026, 7, 10), UpdatedOnUtc), RecurringAmountErrors.HasEnded);
        budget.LastMonth.Should().Be(Month(6));
        budget.UpdatedOnUtc.Should().BeNull();
    }

    [Fact]
    public void EndBy_Should_EndItAndDropLaterChanges()
    {
        // Arrange
        var budget = GetBudget();
        budget.ChangeAmount(450m, Month(8), Today, CreatedOnUtc);

        // Act
        var hasMonths = budget.EndBy(new DateOnly(2026, 5, 10), UpdatedOnUtc);

        // Assert
        hasMonths.Should().BeTrue();
        budget.LastMonth.Should().Be(Month(5));
        budget.Amounts.Should().ContainSingle();
        budget.UpdatedOnUtc.Should().Be(UpdatedOnUtc);
    }

    [Fact]
    public void EndBy_Should_ChangeNothing_WhenItEndsBefore()
    {
        // Arrange
        var budget = GetBudget(lastMonth: Month(4));

        // Act
        var hasMonths = budget.EndBy(Month(5), UpdatedOnUtc);

        // Assert
        hasMonths.Should().BeTrue();
        budget.LastMonth.Should().Be(Month(4));
        budget.UpdatedOnUtc.Should().BeNull();
    }

    [Fact]
    public void EndBy_Should_ReturnFalse_WhenNoMonthIsLeft()
    {
        // Arrange
        var budget = GetBudget(startMonth: Month(6));

        // Act & Assert
        budget.EndBy(Month(5), UpdatedOnUtc).Should().BeFalse();
        budget.EndBy(Month(6), UpdatedOnUtc).Should().BeTrue();
    }

    [Fact]
    public void Discard_Should_Fail_WhenItAlreadyCountedInAPastMonth()
    {
        // Arrange
        var budget = GetBudget();

        // Act & Assert
        budget.Discard(Today).IsSuccessful.Should().BeTrue();
        budget.Discard(new DateOnly(2026, 4, 1)).IsSuccessful.Should().BeTrue();
        AssertFails(budget.Discard(new DateOnly(2026, 4, 2)), RecurringAmountErrors.AlreadyStarted);
        GetBudget(startMonth: Month(9)).Discard(Today).IsSuccessful.Should().BeTrue();
    }

    private static IEnumerable<decimal?> GetAmounts(Budget budget, params int[] months) =>
        months.Select(x => budget.GetAmount(Month(x))?.Amount);

    private static void AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → no compila: `CS0117`, `CS1061`

- [x] Implementar

`src/Aurora.Coinly.Domain/Shared/AmountVersion.cs` (cambios):

```diff
@@ -17,4 +17,6 @@
     }
 
     internal static AmountVersion Create(DateOnly fromMonth, Money amount) => new(Guid.NewGuid(), fromMonth, amount);
+
+    internal void Change(Money amount) => Amount = amount;
 }
```

`src/Aurora.Coinly.Domain/Shared/RecurringAmount.cs` (completo):

```csharp
namespace Aurora.Coinly.Domain.Shared;

// An amount that repeats every month until it changes or ends. Months are stored as their first day,
// and every method accepts any day of the month
public abstract class RecurringAmount : BaseEntity
{
    // Not private: EF doesn't find a private field of a base class that isn't mapped
    private protected readonly List<AmountVersion> _amounts = [];

    public Guid UserId { get; private set; }
    public DateOnly StartMonth { get; private set; }
    public DateOnly? LastMonth { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public Currency Currency => _amounts[0].Amount.Currency;
    public IReadOnlyCollection<AmountVersion> Amounts => _amounts.AsReadOnly();

    protected RecurringAmount() : base(Guid.Empty) { } // EF Core

    protected RecurringAmount(
        Guid id,
        Guid userId,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateTime createdOnUtc) : base(id)
    {
        UserId = userId;
        StartMonth = ToMonth(startMonth);
        LastMonth = lastMonth is null ? null : ToMonth(lastMonth.Value);
        CreatedOnUtc = createdOnUtc;

        _amounts.Add(AmountVersion.Create(StartMonth, amount));
    }

    // Nothing when the month is before the starting one or after the last one
    public Money? GetAmount(DateOnly month)
    {
        DateOnly target = ToMonth(month);
        if (!Overlaps(target, target))
        {
            return null;
        }

        return _amounts
            .Where(x => x.FromMonth <= target)
            .MaxBy(x => x.FromMonth)!
            .Amount;
    }

    public bool Overlaps(DateOnly startMonth, DateOnly? lastMonth) =>
        StartMonth <= ToMonth(lastMonth ?? DateOnly.MaxValue) &&
        ToMonth(startMonth) <= (LastMonth ?? DateOnly.MaxValue);

    // Later changes stay as they were. What it is for must be loaded: see ValidateTarget
    public Result ChangeAmount(decimal amount, DateOnly fromMonth, DateOnly today, DateTime updatedOnUtc)
    {
        DateOnly month = ToMonth(fromMonth);

        BaseError? error = ValidateEditable(today) ?? ValidateAmountChange(amount, month, today);
        if (error is not null)
        {
            return Result.Fail(error);
        }

        var newAmount = new Money(amount, Currency);
        AmountVersion? version = _amounts.Find(x => x.FromMonth == month);

        if (version is null)
        {
            _amounts.Add(AmountVersion.Create(month, newAmount));
        }
        else
        {
            version.Change(newAmount);
        }

        UpdatedOnUtc = updatedOnUtc;

        return Result.Ok();
    }

    // Without a last month it repeats with no end. What it is for must be loaded: see ValidateTarget
    public Result SetLastMonth(DateOnly? lastMonth, DateOnly today, DateTime updatedOnUtc)
    {
        DateOnly? month = lastMonth is null ? null : ToMonth(lastMonth.Value);

        BaseError? error = ValidateEditable(today) ?? ValidateLastMonth(month, today);
        if (error is not null)
        {
            return Result.Fail(error);
        }

        ApplyLastMonth(month, updatedOnUtc);

        return Result.Ok();
    }

    // Ends it because what it is for no longer admits it. False when no month is left: whoever calls removes it
    public bool EndBy(DateOnly lastMonth, DateTime updatedOnUtc)
    {
        DateOnly month = ToMonth(lastMonth);
        if (StartMonth > month)
        {
            return false;
        }

        if (LastMonth is null || LastMonth > month)
        {
            ApplyLastMonth(month, updatedOnUtc);
        }

        return true;
    }

    // Only says whether it can be removed: it must not have counted in a past month
    public Result Discard(DateOnly today) => StartMonth < GetCurrentMonth(today)
        ? Result.Fail(RecurringAmountErrors.AlreadyStarted)
        : Result.Ok();

    // What the amount is for (a subcategory, a wallet) may stop admitting it: archived, or with other type
    protected abstract BaseError? ValidateTarget();

    protected BaseError? ValidateCreation(DateOnly today)
    {
        BaseError? error = ValidateTarget();
        if (error is not null)
        {
            return error;
        }

        if (_amounts[0].Amount.Amount <= 0)
        {
            return RecurringAmountErrors.InvalidAmount;
        }

        if (StartMonth < GetCurrentMonth(today))
        {
            return RecurringAmountErrors.MonthInPast;
        }

        return LastMonth < StartMonth ? RecurringAmountErrors.LastMonthBeforeStart : null;
    }

    protected bool HasEnded(DateOnly today) => LastMonth < GetCurrentMonth(today);

    protected static DateOnly ToMonth(DateOnly date) => new(date.Year, date.Month, 1);

    private BaseError? ValidateEditable(DateOnly today) =>
        HasEnded(today) ? RecurringAmountErrors.HasEnded : ValidateTarget();

    private BaseError? ValidateAmountChange(decimal amount, DateOnly month, DateOnly today)
    {
        if (amount <= 0)
        {
            return RecurringAmountErrors.InvalidAmount;
        }

        if (month < GetCurrentMonth(today))
        {
            return RecurringAmountErrors.MonthInPast;
        }

        return Overlaps(month, month) ? null : RecurringAmountErrors.MonthOutOfRange;
    }

    // The previous month is allowed: it means that the current one no longer counts
    private BaseError? ValidateLastMonth(DateOnly? month, DateOnly today)
    {
        if (month < StartMonth)
        {
            return RecurringAmountErrors.LastMonthBeforeStart;
        }

        return month < GetCurrentMonth(today).AddMonths(-1) ? RecurringAmountErrors.MonthInPast : null;
    }

    private void ApplyLastMonth(DateOnly? month, DateTime updatedOnUtc)
    {
        LastMonth = month;
        UpdatedOnUtc = updatedOnUtc;

        _amounts.RemoveAll(x => x.FromMonth > month);
    }

    // Today is in UTC: on the last night of the month it is already the next one, so yesterday counts too
    private static DateOnly GetCurrentMonth(DateOnly today) => ToMonth(today.AddDays(-1));
}
```

`src/Aurora.Coinly.Domain/Shared/RecurringAmountErrors.cs` (cambios):

```diff
@@ -13,4 +13,16 @@
     public static readonly BaseError LastMonthBeforeStart = BaseError.Validation(
         "RecurringAmount.LastMonthBeforeStart",
         "The last month must be the starting month or a later one");
+
+    public static readonly BaseError MonthOutOfRange = BaseError.Validation(
+        "RecurringAmount.MonthOutOfRange",
+        "The change must be between the starting month and the last one");
+
+    public static readonly BaseError HasEnded = BaseError.Validation(
+        "RecurringAmount.HasEnded",
+        "It has already ended, so it can no longer change");
+
+    public static readonly BaseError AlreadyStarted = BaseError.Validation(
+        "RecurringAmount.AlreadyStarted",
+        "It already counted in past months, so it can only be ended");
 }
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 639 tests, 0 fallos

- [x] Commit: `Change, end and discard a recurring amount` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/Shared/AmountVersion.cs
git add src/Aurora.Coinly.Domain/Shared/RecurringAmount.cs
git add src/Aurora.Coinly.Domain/Shared/RecurringAmountErrors.cs
git add test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Change, end and discard a recurring amount"
```

### Tarea 7: crear un presupuesto mensual

**Skill:** `create-feature` y `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs`
- Crear: `src/Aurora.Coinly.Application/Abstractions/Validations/PeriodRuleExtensions.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/GlobalUsings.cs`
- Crear: `src/Aurora.Coinly.Infrastructure/Configurations/BudgetConfiguration.cs`
- Crear: `src/Aurora.Coinly.Infrastructure/Configurations/RecurringAmountConfigurationExtensions.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/BudgetCommandData.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/Create/CreateBudgetHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/Create/CreateBudgetValidatorTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs`

COI-20.1, COI-20.4 y COI-20.5. Incluye el mapeo de EF: `ConfigureRecurringAmount` lo comparten las cuatro tablas. `PeriodRuleExtensions` admite desde 5 años antes hasta 5 después del actual, calculado en cada petición.

La clave de la tabla de montos lleva nombre explícito porque, sin él, `annual_goal_amounts` la recibe en mayúsculas (`PK_…`).

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Budgets/BudgetCommandData.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.UnitTests.Categories;

namespace Aurora.Coinly.Application.UnitTests.Budgets;

internal static class BudgetCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);

    public static DateOnly Month(int month, int year = 2026) => new(year, month, 1);

    public static Subcategory GetSubcategory(
        Guid userId,
        BudgetType budgetType = BudgetType.Variable,
        string name = "Supermercado",
        string categoryName = "Víveres") =>
        CategoryCommandData.GetExpenseCategory(userId, categoryName, budgetType, name).Subcategories.Single();

    // Created in its own first month, so it can start before today
    public static Budget GetBudget(
        Subcategory subcategory,
        decimal amount = 400m,
        DateOnly? startMonth = null,
        DateOnly? lastMonth = null,
        string currencyCode = "USD")
    {
        DateOnly start = startMonth ?? Month(3);

        return Budget.Create(
            subcategory.Category.UserId,
            subcategory,
            new Money(amount, Currency.FromCode(currencyCode)),
            start,
            lastMonth,
            start,
            UtcNow).Value;
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Budgets/Create/CreateBudgetHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.Create;

namespace Aurora.Coinly.Application.UnitTests.Budgets.Create;

public sealed class CreateBudgetHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateBudgetHandler _handler;

    public CreateBudgetHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dateTimeService.UtcNow.Returns(BudgetCommandData.UtcNow);
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _handler = new CreateBudgetHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_AddBudget_When_SubcategoryHasNone()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        SeedData(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, BudgetCommandData.Month(3), BudgetCommandData.Month(8));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.Budgets.Received(1).Add(Arg.Is<Budget>(x =>
            x.Id == result.Value &&
            x.UserId == BudgetCommandData.UserId &&
            x.SubcategoryId == subcategory.Id &&
            x.LastMonth == BudgetCommandData.Month(8) &&
            x.GetAmount(BudgetCommandData.Month(3)) == new Money(450m, Currency.Eur)));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_AddBudget_When_TheOtherOneHasEnded()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        SeedData(subcategory, BudgetCommandData.GetBudget(
            subcategory,
            startMonth: BudgetCommandData.Month(1),
            lastMonth: BudgetCommandData.Month(2)));

        // Act
        Result<Guid> result = await Create(subcategory.Id, BudgetCommandData.Month(3));

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_MonthsOverlapInOtherCurrency()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        SeedData(subcategory, BudgetCommandData.GetBudget(subcategory, startMonth: BudgetCommandData.Month(6)));

        // Act
        Result<Guid> result = await Create(subcategory.Id, BudgetCommandData.Month(3));

        // Assert
        await AssertFails(result, BudgetErrors.AlreadyExists);
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_SubcategoryIsOccasional()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId, BudgetType.Occasional);
        SeedData(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, BudgetCommandData.Month(3));

        // Assert
        await AssertFails(result, BudgetErrors.TypeNotAllowed);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_SubcategoryBelongsToOtherUser()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.OtherUserId);
        SeedData(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, BudgetCommandData.Month(3));

        // Assert
        await AssertFails(result, CategoryErrors.SubcategoryNotFound);
    }

    private void SeedData(Subcategory subcategory, params Budget[] budgets)
    {
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.Subcategories, subcategory);
        _dbContext.Seed(c => c.Budgets, budgets);
    }

    private Task<Result<Guid>> Create(Guid subcategoryId, DateOnly startMonth, DateOnly? lastMonth = null) => _handler.Handle(
        new CreateBudgetCommand(subcategoryId, "EUR", 450m, startMonth, lastMonth),
        CancellationToken.None);

    private async Task AssertFails(Result<Guid> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Budgets/Create/CreateBudgetValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.Create;

namespace Aurora.Coinly.Application.UnitTests.Budgets.Create;

public sealed class CreateBudgetValidatorTests
{
    private static readonly CreateBudgetCommand ValidCommand = new(
        Guid.NewGuid(),
        "USD",
        400m,
        BudgetCommandData.Month(3),
        null);

    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateBudgetValidator _validator;

    public CreateBudgetValidatorTests()
    {
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new CreateBudgetValidator(_dateTimeService);
    }

    // The years within 5 of 2026
    [Theory]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2026, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid)
    {
        AssertValidity(ValidCommand with { StartMonth = BudgetCommandData.Month(12, year) }, isValid);
        AssertValidity(ValidCommand with { LastMonth = BudgetCommandData.Month(1, year) }, isValid);
    }

    [Fact]
    public void Should_ReadTheCurrentYearOnEveryCall()
    {
        // Arrange: the validator outlives the year
        _dateTimeService.Today.Returns(new DateOnly(2027, 1, 1));

        // Act & Assert
        AssertValidity(ValidCommand with { StartMonth = BudgetCommandData.Month(1, 2032) }, true);
        AssertValidity(ValidCommand with { StartMonth = BudgetCommandData.Month(1, 2021) }, false);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { SubcategoryId = Guid.Empty }, false);
        AssertValidity(ValidCommand with { CurrencyCode = "XXX" }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { Amount = 10.123m }, false);
    }

    private void AssertValidity(CreateBudgetCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs` (cambios):

```diff
@@ -3,6 +3,7 @@
 global using Aurora.Coinly.Application.Abstractions.Time;
 global using Aurora.Coinly.Application.UnitTests.Abstractions;
 global using Aurora.Coinly.Domain.Abstractions;
+global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
 global using Aurora.Coinly.Domain.Methods;
 global using Aurora.Coinly.Domain.Shared;
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs` (cambios):

```diff
@@ -2,6 +2,7 @@
 
 public interface ICoinlyDbContext : IAsyncDisposable
 {
+    DbSet<Budget> Budgets { get; }
     DbSet<Category> Categories { get; }
     DbSet<Subcategory> Subcategories { get; }
     DbSet<MonthlySummary> MonthlySummaries { get; }
```

`src/Aurora.Coinly.Application/Abstractions/Validations/PeriodRuleExtensions.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Abstractions.Validations;

// A person plans or looks up months and years near today. The service is read on every call,
// because a validator can outlive the year in which it was built
internal static class PeriodRuleExtensions
{
    internal const int MaxYearsFromCurrent = 5;

    private static readonly string Message =
        $"'{{PropertyName}}' must be within {MaxYearsFromCurrent} years of the current one.";

    internal static IRuleBuilderOptions<T, int> MustBeNearbyYear<T>(
        this IRuleBuilder<T, int> ruleBuilder,
        IDateTimeService dateTimeService) =>
        ruleBuilder
            .Must(year => IsNearby(year, dateTimeService))
            .WithMessage(Message);

    internal static IRuleBuilderOptions<T, DateOnly> MustBeNearbyMonth<T>(
        this IRuleBuilder<T, DateOnly> ruleBuilder,
        IDateTimeService dateTimeService) =>
        ruleBuilder
            .Must(month => IsNearby(month.Year, dateTimeService))
            .WithMessage(Message);

    internal static IRuleBuilderOptions<T, DateOnly?> MustBeNearbyMonth<T>(
        this IRuleBuilder<T, DateOnly?> ruleBuilder,
        IDateTimeService dateTimeService) =>
        ruleBuilder
            .Must(month => month is null || IsNearby(month.Value.Year, dateTimeService))
            .WithMessage(Message);

    private static bool IsNearby(int year, IDateTimeService dateTimeService) =>
        Math.Abs(year - dateTimeService.Today.Year) <= MaxYearsFromCurrent;
}
```

`src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.Create;

public sealed record CreateBudgetCommand(
    Guid SubcategoryId,
    string CurrencyCode,
    decimal Amount,
    DateOnly StartMonth,
    DateOnly? LastMonth) : ICommand<Guid>;
```

`src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetHandler.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Transactions;

namespace Aurora.Coinly.Application.Budgets.Create;

internal sealed class CreateBudgetHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateBudgetCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateBudgetCommand command,
        CancellationToken cancellationToken)
    {
        // Get subcategory
        Result<Subcategory> subcategoryResult = await dbContext.GetSubcategoryAsync(
            command.SubcategoryId,
            userContext.UserId,
            cancellationToken);

        if (!subcategoryResult.IsSuccessful)
        {
            return Result.Fail<Guid>(subcategoryResult.Error);
        }

        // Create budget
        Result<Budget> result = Budget.Create(
            userContext.UserId,
            subcategoryResult.Value,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            command.StartMonth,
            command.LastMonth,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        // Check that the subcategory has no other budget in those months, whatever its currency
        List<Budget> budgets = await dbContext
            .Budgets
            .AsNoTracking()
            .Where(x => x.SubcategoryId == command.SubcategoryId && x.UserId == userContext.UserId)
            .ToListAsync(cancellationToken);

        if (budgets.Exists(x => x.Overlaps(command.StartMonth, command.LastMonth)))
        {
            return Result.Fail<Guid>(BudgetErrors.AlreadyExists);
        }

        dbContext.Budgets.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
```

`src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.Create;

internal sealed class CreateBudgetValidator : AbstractValidator<CreateBudgetCommand>
{
    public CreateBudgetValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.StartMonth).MustBeNearbyMonth(dateTimeService);

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/GlobalUsings.cs` (cambios):

```diff
@@ -5,6 +5,7 @@
 global using Aurora.Coinly.Application.Abstractions.Time;
 global using Aurora.Coinly.Application.Abstractions.Validations;
 global using Aurora.Coinly.Domain.Abstractions;
+global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
 global using Aurora.Coinly.Domain.Methods;
 global using Aurora.Coinly.Domain.Shared;
```

`src/Aurora.Coinly.Infrastructure/Configurations/BudgetConfiguration.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.Budgets;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class BudgetConfiguration : IEntityTypeConfiguration<Budget>
{
    public void Configure(EntityTypeBuilder<Budget> builder)
    {
        builder.ConfigureRecurringAmount("budgets", "budget_amounts", "BudgetId");

        builder
            .HasOne(x => x.Subcategory)
            .WithMany()
            .HasForeignKey(x => x.SubcategoryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
```

`src/Aurora.Coinly.Infrastructure/Configurations/RecurringAmountConfigurationExtensions.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Infrastructure.Configurations;

internal static class RecurringAmountConfigurationExtensions
{
    // RecurringAmount is not mapped: for EF, each entity that inherits it has its own tables
    internal static void ConfigureRecurringAmount<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        string tableName,
        string amountsTableName,
        string ownerKeyName) where TEntity : RecurringAmount
    {
        builder.ToTable(tableName);

        builder.HasKey(x => x.Id);

        // Read from its amounts
        builder.Ignore(x => x.Currency);

        builder.HasIndex(x => x.UserId);

        builder.OwnsMany(x => x.Amounts, version =>
        {
            version.ToTable(amountsTableName);

            version.WithOwner().HasForeignKey(ownerKeyName);

            // Named here because the snake_case convention skips it when the owner has another owned type
            version.HasKey(x => x.Id).HasName($"pk_{amountsTableName}");

            version.HasIndex(ownerKeyName, nameof(AmountVersion.FromMonth)).IsUnique();

            version.OwnsOne(x => x.Amount, y =>
            {
                y.Property(x => x.Amount)
                    .HasColumnName("amount")
                    .HasMoneyColumnType();

                y.Property(x => x.Currency)
                    .HasConversion(x => x.Code, code => Currency.FromCode(code))
                    .HasMaxLength(3);
            });

            version.Navigation(x => x.Amount).IsRequired();
        });

        builder.Navigation(x => x.Amounts)
            .HasField("_amounts")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
```

`src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 ﻿using Aurora.Coinly.Application.Abstractions.Data;
+using Aurora.Coinly.Domain.Budgets;
 using Aurora.Coinly.Domain.Categories;
 using Aurora.Coinly.Domain.Methods;
 using Aurora.Coinly.Domain.Summary;
@@ -14,6 +15,7 @@
 {
     internal const string DEFAULT_SCHEMA = "coinly";
 
+    public DbSet<Budget> Budgets { get; set; } = null!;
     public DbSet<Category> Categories { get; set; } = null!;
     public DbSet<Subcategory> Subcategories { get; set; } = null!;
     public DbSet<MonthlySummary> MonthlySummaries { get; set; } = null!;
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 651 tests, 0 fallos

- [x] Commit: `Create a monthly budget` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs
git add src/Aurora.Coinly.Application/Abstractions/Validations/PeriodRuleExtensions.cs
git add src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetCommand.cs
git add src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetHandler.cs
git add src/Aurora.Coinly.Application/Budgets/Create/CreateBudgetValidator.cs
git add src/Aurora.Coinly.Application/GlobalUsings.cs
git add src/Aurora.Coinly.Infrastructure/Configurations/BudgetConfiguration.cs
git add src/Aurora.Coinly.Infrastructure/Configurations/RecurringAmountConfigurationExtensions.cs
git add src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/BudgetCommandData.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/Create/CreateBudgetHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/Create/CreateBudgetValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Create a monthly budget"
```

### Tarea 8: cambiar, terminar y eliminar un presupuesto

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountValidator.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetValidator.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthValidator.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/ChangeAmount/ChangeBudgetAmountHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/ChangeAmount/ChangeBudgetAmountValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/Discard/DiscardBudgetHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/SetLastMonth/SetBudgetLastMonthHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/SetLastMonth/SetBudgetLastMonthValidatorTests.cs`

COI-20.2, COI-20.3 y COI-20.5. Alargar un presupuesto comprueba que no se cruce con otro de la misma subcategoría.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Budgets/ChangeAmount/ChangeBudgetAmountHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.Budgets.ChangeAmount;

public sealed class ChangeBudgetAmountHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ChangeBudgetAmountHandler _handler;

    public ChangeBudgetAmountHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dateTimeService.UtcNow.Returns(BudgetCommandData.UtcNow);
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _handler = new ChangeBudgetAmountHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeAmountFromThatMonth_When_BudgetIsOwn()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.UserId);

        // Act
        Result result = await ChangeAmount(budget, BudgetCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        budget.GetAmount(BudgetCommandData.Month(4))!.Amount.Should().Be(400m);
        budget.GetAmount(BudgetCommandData.Month(5))!.Amount.Should().Be(450m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_MonthHasPassed()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.UserId);

        // Act
        Result result = await ChangeAmount(budget, BudgetCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.MonthInPast);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_BudgetBelongsToOtherUser()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.OtherUserId);

        // Act
        Result result = await ChangeAmount(budget, BudgetCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.NotFound);
        budget.Amounts.Should().ContainSingle();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Budget SeedBudget(Guid userId)
    {
        Budget budget = BudgetCommandData.GetBudget(
            BudgetCommandData.GetSubcategory(userId),
            startMonth: BudgetCommandData.Month(1));
        _dbContext.Seed(c => c.Budgets, budget);

        return budget;
    }

    private Task<Result> ChangeAmount(Budget budget, DateOnly fromMonth) =>
        _handler.Handle(new ChangeBudgetAmountCommand(budget.Id, 450m, fromMonth), CancellationToken.None);
}
```

`test/Aurora.Coinly.Application.UnitTests/Budgets/ChangeAmount/ChangeBudgetAmountValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.Budgets.ChangeAmount;

public sealed class ChangeBudgetAmountValidatorTests
{
    private static readonly ChangeBudgetAmountCommand ValidCommand = new(Guid.NewGuid(), 450m, BudgetCommandData.Month(5));

    private readonly ChangeBudgetAmountValidator _validator;

    public ChangeBudgetAmountValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new ChangeBudgetAmountValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { FromMonth = BudgetCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(ChangeBudgetAmountCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/Budgets/Discard/DiscardBudgetHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.Discard;

namespace Aurora.Coinly.Application.UnitTests.Budgets.Discard;

public sealed class DiscardBudgetHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DiscardBudgetHandler _handler;

    public DiscardBudgetHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _handler = new DiscardBudgetHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_RemoveBudget_When_ItStartedThisMonth()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.UserId, startMonth: 3);

        // Act
        Result result = await Discard(budget);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.Budgets.Received(1).Remove(budget);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_ItAlreadyCountedInAPastMonth()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.UserId, startMonth: 2);

        // Act
        Result result = await Discard(budget);

        // Assert
        await AssertFails(result, RecurringAmountErrors.AlreadyStarted);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_BudgetBelongsToOtherUser()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.OtherUserId, startMonth: 3);

        // Act
        Result result = await Discard(budget);

        // Assert
        await AssertFails(result, BudgetErrors.NotFound);
    }

    private Budget SeedBudget(Guid userId, int startMonth)
    {
        Budget budget = BudgetCommandData.GetBudget(
            BudgetCommandData.GetSubcategory(userId),
            startMonth: BudgetCommandData.Month(startMonth));
        _dbContext.Seed(c => c.Budgets, budget);

        return budget;
    }

    private Task<Result> Discard(Budget budget) =>
        _handler.Handle(new DiscardBudgetCommand(budget.Id), CancellationToken.None);

    private async Task AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        _dbContext.Budgets.DidNotReceive().Remove(Arg.Any<Budget>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/Budgets/SetLastMonth/SetBudgetLastMonthHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.Budgets.SetLastMonth;

public sealed class SetBudgetLastMonthHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly SetBudgetLastMonthHandler _handler;

    public SetBudgetLastMonthHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dateTimeService.UtcNow.Returns(BudgetCommandData.UtcNow);
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _handler = new SetBudgetLastMonthHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_SetLastMonth_When_BudgetIsOwn()
    {
        // Arrange
        Budget budget = BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId));
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result result = await SetLastMonth(budget, BudgetCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        budget.LastMonth.Should().Be(BudgetCommandData.Month(6));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_ItReachesAnotherBudget()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        Budget budget = BudgetCommandData.GetBudget(subcategory, lastMonth: BudgetCommandData.Month(5));
        Budget nextBudget = BudgetCommandData.GetBudget(subcategory, startMonth: BudgetCommandData.Month(8));
        _dbContext.Seed(c => c.Budgets, budget, nextBudget);

        // Act
        Result result = await SetLastMonth(budget, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.AlreadyExists);
        budget.LastMonth.Should().Be(BudgetCommandData.Month(5));
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_LastMonthIsBeforeStart()
    {
        // Arrange
        Budget budget = BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId));
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result result = await SetLastMonth(budget, BudgetCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.LastMonthBeforeStart);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_BudgetBelongsToOtherUser()
    {
        // Arrange
        Budget budget = BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.OtherUserId));
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result result = await SetLastMonth(budget, BudgetCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.NotFound);
        budget.LastMonth.Should().BeNull();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Task<Result> SetLastMonth(Budget budget, DateOnly? lastMonth) =>
        _handler.Handle(new SetBudgetLastMonthCommand(budget.Id, lastMonth), CancellationToken.None);
}
```

`test/Aurora.Coinly.Application.UnitTests/Budgets/SetLastMonth/SetBudgetLastMonthValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.Budgets.SetLastMonth;

public sealed class SetBudgetLastMonthValidatorTests
{
    private static readonly SetBudgetLastMonthCommand ValidCommand = new(Guid.NewGuid(), BudgetCommandData.Month(6));

    private readonly SetBudgetLastMonthValidator _validator;

    public SetBudgetLastMonthValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new SetBudgetLastMonthValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { LastMonth = null }, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { LastMonth = BudgetCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(SetBudgetLastMonthCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.ChangeAmount;

public sealed record ChangeBudgetAmountCommand(
    Guid Id,
    decimal Amount,
    DateOnly FromMonth) : ICommand;
```

`src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.ChangeAmount;

internal sealed class ChangeBudgetAmountHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ChangeBudgetAmountCommand>
{
    public async Task<Result> Handle(
        ChangeBudgetAmountCommand command,
        CancellationToken cancellationToken)
    {
        // Get budget
        Budget? budget = await dbContext
            .Budgets
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (budget is null)
        {
            return Result.Fail(BudgetErrors.NotFound);
        }

        // Change amount
        Result result = budget.ChangeAmount(
            command.Amount,
            command.FromMonth,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.ChangeAmount;

internal sealed class ChangeBudgetAmountValidator : AbstractValidator<ChangeBudgetAmountCommand>
{
    public ChangeBudgetAmountValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.FromMonth).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.Discard;

public sealed record DiscardBudgetCommand(Guid Id) : ICommand;
```

`src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.Discard;

internal sealed class DiscardBudgetHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<DiscardBudgetCommand>
{
    public async Task<Result> Handle(
        DiscardBudgetCommand command,
        CancellationToken cancellationToken)
    {
        // Get budget
        Budget? budget = await dbContext
            .Budgets
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (budget is null)
        {
            return Result.Fail(BudgetErrors.NotFound);
        }

        // Discard budget
        Result result = budget.Discard(dateTimeService.Today);

        if (!result.IsSuccessful)
        {
            return result;
        }

        // Really deleted: it never counted in a past month
        dbContext.Budgets.Remove(budget);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.Discard;

internal sealed class DiscardBudgetValidator : AbstractValidator<DiscardBudgetCommand>
{
    public DiscardBudgetValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
```

`src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.SetLastMonth;

public sealed record SetBudgetLastMonthCommand(
    Guid Id,
    DateOnly? LastMonth) : ICommand;
```

`src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.SetLastMonth;

internal sealed class SetBudgetLastMonthHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<SetBudgetLastMonthCommand>
{
    public async Task<Result> Handle(
        SetBudgetLastMonthCommand command,
        CancellationToken cancellationToken)
    {
        // Get budget
        Budget? budget = await dbContext
            .Budgets
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (budget is null)
        {
            return Result.Fail(BudgetErrors.NotFound);
        }

        // Making it longer can't reach the months of another budget of the subcategory
        List<Budget> otherBudgets = await dbContext
            .Budgets
            .AsNoTracking()
            .Where(x => x.SubcategoryId == budget.SubcategoryId && x.UserId == userContext.UserId && x.Id != budget.Id)
            .ToListAsync(cancellationToken);

        if (otherBudgets.Exists(x => x.Overlaps(budget.StartMonth, command.LastMonth)))
        {
            return Result.Fail(BudgetErrors.AlreadyExists);
        }

        // Set last month
        Result result = budget.SetLastMonth(command.LastMonth, dateTimeService.Today, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.SetLastMonth;

internal sealed class SetBudgetLastMonthValidator : AbstractValidator<SetBudgetLastMonthCommand>
{
    public SetBudgetLastMonthValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 663 tests, 0 fallos

- [x] Commit: `Change, end and discard a monthly budget` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountCommand.cs
git add src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountHandler.cs
git add src/Aurora.Coinly.Application/Budgets/ChangeAmount/ChangeBudgetAmountValidator.cs
git add src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetCommand.cs
git add src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetHandler.cs
git add src/Aurora.Coinly.Application/Budgets/Discard/DiscardBudgetValidator.cs
git add src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthCommand.cs
git add src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthHandler.cs
git add src/Aurora.Coinly.Application/Budgets/SetLastMonth/SetBudgetLastMonthValidator.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/ChangeAmount/ChangeBudgetAmountHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/ChangeAmount/ChangeBudgetAmountValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/Discard/DiscardBudgetHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/SetLastMonth/SetBudgetLastMonthHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/SetLastMonth/SetBudgetLastMonthValidatorTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Change, end and discard a monthly budget"
```

### Tarea 9: terminar el presupuesto al archivar o cambiar de tipo

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Abstractions/Data/RecurringAmountExtensions.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/Archive/ArchiveCategoryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/ArchiveSubcategory/ArchiveSubcategoryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryHandler.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/Archive/ArchiveCategoryHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Categories/ArchiveSubcategory/ArchiveSubcategoryHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/UpdateSubcategory/UpdateSubcategoryHandlerTests.cs`

COI-20.3 y COI-22.4. Va en el mismo guardado, no por el outbox. `EndAsync` termina y elimina lo que se queda sin ningún mes, para que ningún handler olvide el segundo caso.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Categories/Archive/ArchiveCategoryHandlerTests.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 using Aurora.Coinly.Application.Categories.Archive;
+using Aurora.Coinly.Application.UnitTests.Budgets;
 
 namespace Aurora.Coinly.Application.UnitTests.Categories.Archive;
 
@@ -13,6 +14,8 @@
     {
         _userContext.UserId.Returns(CategoryCommandData.UserId);
         _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
+        _dateTimeService.Today.Returns(BudgetCommandData.Today);
+        _dbContext.Seed(c => c.Budgets);
         _handler = new ArchiveCategoryHandler(_dbContext, _userContext, _dateTimeService);
     }
 
@@ -33,6 +36,28 @@
         await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
     }
 
+    [Fact]
+    public async Task Should_EndItsBudgetsThisMonth_When_CategoryIsActive()
+    {
+        // Arrange
+        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Víveres", TransactionType.Expense, "Supermercado", "Tiendas");
+        Budget current = BudgetCommandData.GetBudget(category.Subcategories.First());
+        Budget future = BudgetCommandData.GetBudget(category.Subcategories.Last(), startMonth: BudgetCommandData.Month(4));
+        Budget other = BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(CategoryCommandData.UserId));
+        _dbContext.Seed(c => c.Categories, category);
+        _dbContext.Seed(c => c.Budgets, current, future, other);
+
+        // Act
+        Result result = await _handler.Handle(new ArchiveCategoryCommand(category.Id), CancellationToken.None);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        current.LastMonth.Should().Be(BudgetCommandData.Month(3));
+        other.LastMonth.Should().BeNull();
+        _dbContext.Budgets.Received(1).Remove(Arg.Any<Budget>());
+        _dbContext.Budgets.Received(1).Remove(future);
+    }
+
     [Fact]
     public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
     {
```

`test/Aurora.Coinly.Application.UnitTests/Categories/ArchiveSubcategory/ArchiveSubcategoryHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Categories.ArchiveSubcategory;
using Aurora.Coinly.Application.UnitTests.Budgets;

namespace Aurora.Coinly.Application.UnitTests.Categories.ArchiveSubcategory;

public sealed class ArchiveSubcategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ArchiveSubcategoryHandler _handler;

    public ArchiveSubcategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _handler = new ArchiveSubcategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_EndOnlyItsBudgetThisMonth_When_SubcategoryIsActive()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Víveres", TransactionType.Expense, "Supermercado", "Tiendas");
        Subcategory subcategory = category.Subcategories.First();
        Budget budget = BudgetCommandData.GetBudget(subcategory, startMonth: BudgetCommandData.Month(1));
        Budget other = BudgetCommandData.GetBudget(category.Subcategories.Last());
        _dbContext.Seed(c => c.Categories, category);
        _dbContext.Seed(c => c.Budgets, budget, other);

        // Act
        Result result = await Archive(subcategory);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        subcategory.IsArchived.Should().BeTrue();
        budget.LastMonth.Should().Be(BudgetCommandData.Month(3));
        other.LastMonth.Should().BeNull();
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(CategoryCommandData.OtherUserId);
        Budget budget = BudgetCommandData.GetBudget(subcategory);
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result result = await Archive(subcategory);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
        subcategory.IsArchived.Should().BeFalse();
        budget.LastMonth.Should().BeNull();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Task<Result> Archive(Subcategory subcategory) => _handler.Handle(
        new ArchiveSubcategoryCommand(subcategory.CategoryId, subcategory.Id),
        CancellationToken.None);
}
```

`test/Aurora.Coinly.Application.UnitTests/Categories/UpdateSubcategory/UpdateSubcategoryHandlerTests.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 using Aurora.Coinly.Application.Categories.UpdateSubcategory;
+using Aurora.Coinly.Application.UnitTests.Budgets;
 
 namespace Aurora.Coinly.Application.UnitTests.Categories.UpdateSubcategory;
 
@@ -13,6 +14,8 @@
     {
         _userContext.UserId.Returns(CategoryCommandData.UserId);
         _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
+        _dateTimeService.Today.Returns(BudgetCommandData.Today);
+        _dbContext.Seed(c => c.Budgets);
         _handler = new UpdateSubcategoryHandler(_dbContext, _userContext, _dateTimeService);
     }
 
@@ -32,6 +35,54 @@
         await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
     }
 
+    [Fact]
+    public async Task Should_EndItsBudgetInThePreviousMonth_When_ItBecomesOccasional()
+    {
+        // Arrange
+        Subcategory subcategory = SeedSubcategory(CategoryCommandData.UserId, BudgetType.Fixed);
+        Budget budget = BudgetCommandData.GetBudget(subcategory, startMonth: BudgetCommandData.Month(1));
+        _dbContext.Seed(c => c.Budgets, budget);
+
+        // Act
+        Result result = await Update(subcategory, subcategory.Name, BudgetType.Occasional);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        budget.LastMonth.Should().Be(BudgetCommandData.Month(2));
+        budget.GetAmount(BudgetCommandData.Month(2)).Should().NotBeNull();
+    }
+
+    [Fact]
+    public async Task Should_RemoveItsBudget_When_ItBecomesOccasionalInItsFirstMonth()
+    {
+        // Arrange
+        Subcategory subcategory = SeedSubcategory(CategoryCommandData.UserId, BudgetType.Variable);
+        Budget budget = BudgetCommandData.GetBudget(subcategory);
+        _dbContext.Seed(c => c.Budgets, budget);
+
+        // Act
+        await Update(subcategory, subcategory.Name, BudgetType.Occasional);
+
+        // Assert
+        _dbContext.Budgets.Received(1).Remove(budget);
+    }
+
+    [Fact]
+    public async Task Should_KeepItsBudget_When_ItChangesBetweenFixedAndVariable()
+    {
+        // Arrange
+        Subcategory subcategory = SeedSubcategory(CategoryCommandData.UserId, BudgetType.Fixed);
+        Budget budget = BudgetCommandData.GetBudget(subcategory);
+        _dbContext.Seed(c => c.Budgets, budget);
+
+        // Act
+        await Update(subcategory, subcategory.Name, BudgetType.Variable);
+
+        // Assert
+        budget.LastMonth.Should().BeNull();
+        _dbContext.Budgets.DidNotReceive().Remove(Arg.Any<Budget>());
+    }
+
     [Fact]
     public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
     {
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 4 fallos: `Should_EndOnlyItsBudgetThisMonth_When_SubcategoryIsActive`, `Should_EndItsBudgetsThisMonth_When_CategoryIsActive`, `Should_EndItsBudgetInThePreviousMonth_When_ItBecomesOccasional`, `Should_RemoveItsBudget_When_ItBecomesOccasionalInItsFirstMonth`

- [x] Implementar

`src/Aurora.Coinly.Application/Abstractions/Data/RecurringAmountExtensions.cs` (nuevo):

```csharp
using System.Linq.Expressions;

namespace Aurora.Coinly.Application.Abstractions.Data;

internal static class RecurringAmountExtensions
{
    // What they are for was archived or changed, so they end in the same save. The ones left with no month are deleted
    internal static async Task EndAsync<TEntity>(
        this DbSet<TEntity> amounts,
        Expression<Func<TEntity, bool>> isAffected,
        DateOnly lastMonth,
        DateTime updatedOnUtc,
        CancellationToken cancellationToken) where TEntity : RecurringAmount
    {
        List<TEntity> affected = await amounts
            .Where(isAffected)
            .ToListAsync(cancellationToken);

        foreach (TEntity amount in affected.Where(x => !x.EndBy(lastMonth, updatedOnUtc)))
        {
            amounts.Remove(amount);
        }
    }
}
```

`src/Aurora.Coinly.Application/Categories/Archive/ArchiveCategoryHandler.cs` (cambios):

```diff
@@ -27,6 +27,13 @@
             return Result.Fail(result.Error);
         }
 
+        // Its subcategories no longer admit budgets: this month is the last one
+        await dbContext.Budgets.EndAsync(
+            x => x.UserId == userContext.UserId && x.Subcategory.CategoryId == command.Id,
+            dateTimeService.Today,
+            dateTimeService.UtcNow,
+            cancellationToken);
+
         await dbContext.SaveChangesAsync(cancellationToken);
 
         return Result.Ok();
```

`src/Aurora.Coinly.Application/Categories/ArchiveSubcategory/ArchiveSubcategoryHandler.cs` (cambios):

```diff
@@ -28,6 +28,13 @@
             return Result.Fail(result.Error);
         }
 
+        // It no longer admits budgets: this month is the last one
+        await dbContext.Budgets.EndAsync(
+            x => x.UserId == userContext.UserId && x.SubcategoryId == command.SubcategoryId,
+            dateTimeService.Today,
+            dateTimeService.UtcNow,
+            cancellationToken);
+
         await dbContext.SaveChangesAsync(cancellationToken);
 
         return Result.Ok();
```

`src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryHandler.cs` (cambios):

```diff
@@ -20,6 +20,11 @@
             return Result.Fail(CategoryErrors.NotFound);
         }
 
+        BudgetType? previousBudgetType = category
+            .Subcategories
+            .SingleOrDefault(x => x.Id == command.SubcategoryId)?
+            .BudgetType;
+
         // Update subcategory
         var result = category.UpdateSubcategory(
             command.SubcategoryId,
@@ -32,6 +37,16 @@
             return Result.Fail(result.Error);
         }
 
+        // Its monthly budget ends in the previous month, so a goal can start in this one
+        if (command.BudgetType is BudgetType.Occasional && previousBudgetType is not BudgetType.Occasional)
+        {
+            await dbContext.Budgets.EndAsync(
+                x => x.UserId == userContext.UserId && x.SubcategoryId == command.SubcategoryId,
+                dateTimeService.Today.AddMonths(-1),
+                dateTimeService.UtcNow,
+                cancellationToken);
+        }
+
         await dbContext.SaveChangesAsync(cancellationToken);
 
         return Result.Ok();
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 669 tests, 0 fallos

- [x] Commit: `End the budget when its subcategory is archived or becomes occasional` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Abstractions/Data/RecurringAmountExtensions.cs
git add src/Aurora.Coinly.Application/Categories/Archive/ArchiveCategoryHandler.cs
git add src/Aurora.Coinly.Application/Categories/ArchiveSubcategory/ArchiveSubcategoryHandler.cs
git add src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryHandler.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/Archive/ArchiveCategoryHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/ArchiveSubcategory/ArchiveSubcategoryHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/UpdateSubcategory/UpdateSubcategoryHandlerTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "End the budget when its subcategory is archived or becomes occasional"
```

### Tarea 10: sumar lo gastado por fecha de compra

**Skill:** `create-feature` y `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Budgets/MonthlySpending.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/SpendingExtensions.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/SubcategorySpending.cs`
- Modificar: `src/Aurora.Coinly.Domain/Shared/DateRange.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/MonthlySpendingTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/SpendingExtensionsTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Shared/DateRangeTests.cs`

COI-21.1, COI-21.2 y COI-21.4. `GetSpendingAsync` suma en la base, y `MonthlySpending` coloca cada suma en un solo lugar. Las metas se añaden al reparto en la tarea 16.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Budgets/MonthlySpendingTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets;

namespace Aurora.Coinly.Application.UnitTests.Budgets;

public sealed class MonthlySpendingTests
{
    [Fact]
    public void Should_CountInTheBudget_When_CurrencyIsTheSame()
    {
        // Arrange
        Budget budget = GetBudget(BudgetType.Variable);
        SubcategorySpending spent = GetSpending(budget.Subcategory, Currency.Usd);

        // Act
        var result = MonthlySpending.Allocate([budget], [spent]);

        // Assert
        result.GetSpent(budget).Should().Be(spent.Amount);
        result.Unbudgeted.Should().BeEmpty();
        result.Occasional.Should().BeEmpty();
    }

    [Fact]
    public void Should_CountAsUnbudgeted_When_TheBudgetHasOtherCurrency()
    {
        // Arrange
        Budget budget = GetBudget(BudgetType.Variable);
        SubcategorySpending spent = GetSpending(budget.Subcategory, Currency.Eur);

        // Act
        var result = MonthlySpending.Allocate([budget], [spent]);

        // Assert
        result.GetSpent(budget).Should().Be(0m);
        result.Unbudgeted.Should().Equal(spent);
    }

    [Fact]
    public void Should_StayInTheBudget_When_SubcategoryBecameOccasionalLater()
    {
        // Arrange
        Budget budget = GetBudget(BudgetType.Variable);
        SubcategorySpending spent = GetSpending(budget.Subcategory, Currency.Usd) with { BudgetType = BudgetType.Occasional };

        // Act
        var result = MonthlySpending.Allocate([budget], [spent]);

        // Assert
        result.GetSpent(budget).Should().Be(spent.Amount);
        result.Occasional.Should().BeEmpty();
    }

    [Fact]
    public void Should_DependOnTheCurrentType_When_ThereIsNoBudget()
    {
        // Arrange
        SubcategorySpending variable = GetSpending(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId), Currency.Usd);
        SubcategorySpending occasional = GetSpending(
            BudgetCommandData.GetSubcategory(BudgetCommandData.UserId, BudgetType.Occasional),
            Currency.Usd);

        // Act
        var result = MonthlySpending.Allocate([], [variable, occasional]);

        // Assert
        result.Unbudgeted.Should().Equal(variable);
        result.Occasional.Should().Equal(occasional);
    }

    [Fact]
    public void Should_CountOnce_When_TwoSimultaneousCreationsLeftADuplicate()
    {
        // Arrange
        Budget budget = GetBudget(BudgetType.Variable);
        Budget duplicate = BudgetCommandData.GetBudget(budget.Subcategory);

        // Act
        var result = MonthlySpending.Allocate([budget, duplicate], [GetSpending(budget.Subcategory, Currency.Usd)]);

        // Assert
        (result.GetSpent(budget) + result.GetSpent(duplicate)).Should().Be(25m);
        result.Unbudgeted.Should().BeEmpty();
    }

    private static Budget GetBudget(BudgetType budgetType) =>
        BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId, budgetType));

    private static SubcategorySpending GetSpending(Subcategory subcategory, Currency currency) =>
        new(subcategory.Id, subcategory.BudgetType, currency, 3, 25m);
}
```

`test/Aurora.Coinly.Application.UnitTests/Budgets/SpendingExtensionsTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.Budgets;

public sealed class SpendingExtensionsTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();

    [Fact]
    public async Task Should_AddUpPurchasesByDate_When_TheyArePaidOrPending()
    {
        // Arrange: bought in March; one of them is paid in April
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        Transaction paidLater = TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 31), 80m);
        paidLater.Pay(TransactionCommandData.GetWallet(BudgetCommandData.UserId), new DateOnly(2026, 4, 5), BudgetCommandData.UtcNow);
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 1), 100m),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 20m),
            paidLater,
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 7m, "EUR"));

        // Act
        List<SubcategorySpending> spending = await GetMarchSpending();

        // Assert
        spending.Should().BeEquivalentTo(
        [
            new SubcategorySpending(subcategory.Id, BudgetType.Variable, Currency.Usd, 3, 200m),
            new SubcategorySpending(subcategory.Id, BudgetType.Variable, Currency.Eur, 3, 7m)
        ]);
    }

    [Fact]
    public async Task Should_LeaveOutWhatIsNotAPurchaseOfTheMonth()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        Transaction voided = TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10));
        voided.Void(BudgetCommandData.Today, BudgetCommandData.UtcNow);
        _dbContext.Seed(
            c => c.Transactions,
            voided,
            TransactionCommandData.GetPlannedTransaction(subcategory, new DateOnly(2026, 3, 20)),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 2, 28)),
            TransactionCommandData.GetPendingExpense(BudgetCommandData.GetSubcategory(BudgetCommandData.OtherUserId), new DateOnly(2026, 3, 10)),
            TransactionCommandData.GetPaidTransaction(
                TransactionCommandData.GetSubcategory(BudgetCommandData.UserId, TransactionType.Income),
                new DateOnly(2026, 3, 10)));

        // Act
        List<SubcategorySpending> spending = await GetMarchSpending();

        // Assert
        spending.Should().BeEmpty();
    }

    private Task<List<SubcategorySpending>> GetMarchSpending() => _dbContext.GetSpendingAsync(
        BudgetCommandData.UserId,
        DateRange.OfMonth(BudgetCommandData.Today),
        CancellationToken.None);
}
```

`test/Aurora.Coinly.Domain.UnitTests/Shared/DateRangeTests.cs` (cambios):

```diff
@@ -45,4 +45,30 @@
         result.IsSuccessful.Should().BeFalse();
         result.Error.Should().Be(DateRangeErrors.StartAfterEnd);
     }
+
+    [Theory]
+    [InlineData(2026, 2, 28)]
+    [InlineData(2028, 2, 29)]
+    [InlineData(2026, 12, 31)]
+    public void OfMonth_Should_CoverTheWholeMonth(int year, int month, int lastDay)
+    {
+        // Act
+        var range = DateRange.OfMonth(new DateOnly(year, month, 15));
+
+        // Assert
+        range.Start.Should().Be(new DateOnly(year, month, 1));
+        range.End.Should().Be(new DateOnly(year, month, lastDay));
+    }
+
+    [Fact]
+    public void OfYear_Should_CoverTheWholeYear()
+    {
+        // Act
+        var range = DateRange.OfYear(2028);
+
+        // Assert
+        range.Start.Should().Be(new DateOnly(2028, 1, 1));
+        range.End.Should().Be(new DateOnly(2028, 12, 31));
+        range.TotalDays.Should().Be(366);
+    }
 }
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → no compila: `CS0117`

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Application/Budgets/MonthlySpending.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets;

// Splits what was spent in a month so that everything counts in exactly one place. The budget list and
// the monthly plan share it, so they can't show different amounts
internal sealed class MonthlySpending
{
    private readonly Dictionary<Guid, decimal> _amountsByBudget = [];
    private readonly List<SubcategorySpending> _unbudgeted = [];
    private readonly List<SubcategorySpending> _occasional = [];

    private MonthlySpending() { }

    internal IReadOnlyCollection<SubcategorySpending> Unbudgeted => _unbudgeted.AsReadOnly();

    internal IReadOnlyCollection<SubcategorySpending> Occasional => _occasional.AsReadOnly();

    internal decimal GetSpent(Budget budget) => _amountsByBudget.GetValueOrDefault(budget.Id);

    // The budgets are the ones in force that month. They go before the current type of the subcategory,
    // so changing it doesn't move what was spent in past months
    internal static MonthlySpending Allocate(
        IReadOnlyCollection<Budget> budgets,
        IEnumerable<SubcategorySpending> spending)
    {
        ILookup<Guid, Budget> budgetsBySubcategory = budgets.ToLookup(x => x.SubcategoryId);
        var result = new MonthlySpending();

        foreach (SubcategorySpending spent in spending)
        {
            // Normally one, but two simultaneous creations can leave a duplicate that has to be seen to be deleted
            IEnumerable<Budget> candidates = budgetsBySubcategory[spent.SubcategoryId];
            Budget? budget = candidates.FirstOrDefault(x => x.Currency == spent.Currency);

            if (budget is not null)
            {
                result._amountsByBudget[budget.Id] = result.GetSpent(budget) + spent.Amount;
            }
            else if (!candidates.Any() && spent.BudgetType is BudgetType.Occasional)
            {
                result._occasional.Add(spent);
            }
            else
            {
                result._unbudgeted.Add(spent);
            }
        }

        return result;
    }
}
```

`src/Aurora.Coinly.Application/Budgets/SpendingExtensions.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets;

// Spending counts by purchase date, paid or not. It is never stored: every query adds up the transactions again
internal static class SpendingExtensions
{
    internal static IQueryable<Transaction> GetPurchases(
        this ICoinlyDbContext dbContext,
        Guid userId,
        DateRange dateRange) => dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userId &&
                (x.Status == TransactionStatus.Paid || x.Status == TransactionStatus.Pending) &&
                x.TransactionDate >= dateRange.Start &&
                x.TransactionDate <= dateRange.End &&
                x.Subcategory.Category.Type == TransactionType.Expense);

    // The range must be within one year, because it only groups by the month number
    internal static async Task<List<SubcategorySpending>> GetSpendingAsync(
        this ICoinlyDbContext dbContext,
        Guid userId,
        DateRange dateRange,
        CancellationToken cancellationToken) => await dbContext
            .GetPurchases(userId, dateRange)
            .GroupBy(x => new { x.SubcategoryId, x.Subcategory.BudgetType, x.Amount.Currency, x.TransactionDate.Month })
            .Select(g => new SubcategorySpending(
                g.Key.SubcategoryId,
                g.Key.BudgetType,
                g.Key.Currency,
                g.Key.Month,
                g.Sum(x => x.Amount.Amount)))
            .ToListAsync(cancellationToken);
}
```

`src/Aurora.Coinly.Application/Budgets/SubcategorySpending.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets;

// What was spent in a subcategory in one month and currency, with the budget type it has today
internal sealed record SubcategorySpending(
    Guid SubcategoryId,
    BudgetType? BudgetType,
    Currency Currency,
    int Month,
    decimal Amount);
```

`src/Aurora.Coinly.Domain/Shared/DateRange.cs` (cambios):

```diff
@@ -22,6 +22,16 @@
         };
     }
 
+    // From the first to the last day of the month of that date
+    public static DateRange OfMonth(DateOnly date)
+    {
+        var start = new DateOnly(date.Year, date.Month, 1);
+
+        return Create(start, start.AddMonths(1).AddDays(-1)).Value;
+    }
+
+    public static DateRange OfYear(int year) => Create(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31)).Value;
+
     public bool Contains(DateOnly date) => date >= Start && date <= End;
 
     public bool IsWithinSameYear() => Start.Year == End.Year;
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 680 tests, 0 fallos

- [x] Commit: `Add up what was spent in a month by purchase date` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Budgets/MonthlySpending.cs
git add src/Aurora.Coinly.Application/Budgets/SpendingExtensions.cs
git add src/Aurora.Coinly.Application/Budgets/SubcategorySpending.cs
git add src/Aurora.Coinly.Domain/Shared/DateRange.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/MonthlySpendingTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/SpendingExtensionsTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/Shared/DateRangeTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Add up what was spent in a month by purchase date"
```

### Tarea 11: listar los presupuestos de un mes

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Abstractions/Data/RecurringAmountExtensions.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListQuery.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListValidator.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/GetList/MonthlyBudgetsResponse.cs`
- Modificar: `src/Aurora.Coinly.Domain/Budgets/Budget.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/BudgetConfiguration.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/GetList/GetBudgetListHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/GetList/GetBudgetListValidatorTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs`

COI-20.1, COI-21.1, COI-21.3 y COI-21.4. En un mes pasado, un presupuesto cuya subcategoría es ahora ocasional figura como variable: no se guarda un historial de tipos (supuesto 11 del spec).

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Budgets/GetList/GetBudgetListHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.GetList;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.Budgets.GetList;

public sealed class GetBudgetListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetBudgetListHandler _handler;

    public GetBudgetListHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dbContext.Seed(c => c.Budgets);
        _dbContext.Seed(c => c.Subcategories);
        _dbContext.Seed(c => c.Transactions);
        _handler = new GetBudgetListHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnSpentAndRemaining_When_PurchasesArePaidOrPending()
    {
        // Arrange: 120 paid and 80 still pending
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        Budget budget = BudgetCommandData.GetBudget(subcategory);
        _dbContext.Seed(c => c.Budgets, budget);
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 2), 120m),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 80m));

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        response.Month.Should().Be(BudgetCommandData.Month(3));
        response.Unbudgeted.Should().BeEmpty();
        CategoryBudgetsResponse category = response.Categories.Should().ContainSingle().Which;
        category.Name.Should().Be("Víveres");
        category.Budgets.Should().Equal(new BudgetSummaryResponse(
            budget.Id,
            subcategory.Id,
            "Supermercado",
            BudgetType.Variable,
            "USD",
            400m,
            200m,
            200m,
            BudgetCommandData.Month(3),
            null));
    }

    [Fact]
    public async Task Should_ReturnNegativeRemaining_When_MoreThanTheBudgetWasSpent()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        _dbContext.Seed(c => c.Budgets, BudgetCommandData.GetBudget(subcategory));
        _dbContext.Seed(c => c.Transactions, TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 2), 430m));

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        response.Categories.Single().Budgets.Single().Remaining.Should().Be(-30m);
    }

    [Fact]
    public async Task Should_AddUpEachCategoryByCurrency()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(BudgetCommandData.UserId, "Víveres", TransactionType.Expense, "Tiendas", "Panadería", "Supermercado");
        Subcategory[] subcategories = [.. category.Subcategories];
        _dbContext.Seed(
            c => c.Budgets,
            BudgetCommandData.GetBudget(subcategories[0], 45m),
            BudgetCommandData.GetBudget(subcategories[1], 30m, currencyCode: "EUR"),
            BudgetCommandData.GetBudget(subcategories[2], 400m));
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPendingExpense(subcategories[0], new DateOnly(2026, 3, 2), 50m),
            TransactionCommandData.GetPendingExpense(subcategories[2], new DateOnly(2026, 3, 2), 100m));

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        CategoryBudgetsResponse result = response.Categories.Should().ContainSingle().Which;
        result.Budgets.Select(x => x.SubcategoryName).Should().Equal("Panadería", "Supermercado", "Tiendas");
        result.Totals.Should().Equal(
            new BudgetTotalResponse("EUR", 30m, 0m, 30m),
            new BudgetTotalResponse("USD", 445m, 150m, 295m));
    }

    [Theory]
    [InlineData(2, 2026, null)]
    [InlineData(4, 2026, 400)]
    [InlineData(5, 2026, 450)]
    [InlineData(1, 2027, 450)]
    [InlineData(2, 2027, null)]
    public async Task Should_ShowTheAmountOfThatMonth_When_ItIsInForce(int month, int year, int? expected)
    {
        // Arrange: 400 from March 2026, 450 from May, and it ends in January 2027
        Budget budget = BudgetCommandData.GetBudget(
            BudgetCommandData.GetSubcategory(BudgetCommandData.UserId),
            lastMonth: BudgetCommandData.Month(1, 2027));
        budget.ChangeAmount(450m, BudgetCommandData.Month(5), BudgetCommandData.Today, BudgetCommandData.UtcNow);
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        MonthlyBudgetsResponse response = await GetMonth(month, year);

        // Assert
        response.Categories.SelectMany(x => x.Budgets).Select(x => (int?)x.Amount).SingleOrDefault().Should().Be(expected);
    }

    [Fact]
    public async Task Should_ReturnUnbudgetedSpending_When_ThereIsNoBudgetInThatCurrency()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(BudgetCommandData.UserId, "Víveres", TransactionType.Expense, "Supermercado", "Tiendas");
        Subcategory budgeted = category.Subcategories.First();
        Subcategory unbudgeted = category.Subcategories.Last();
        _dbContext.Seed(c => c.Budgets, BudgetCommandData.GetBudget(budgeted));
        _dbContext.Seed(c => c.Subcategories, category.Subcategories);
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPendingExpense(budgeted, new DateOnly(2026, 3, 2), 7m, "EUR"),
            TransactionCommandData.GetPendingExpense(unbudgeted, new DateOnly(2026, 3, 2), 15m));

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        response.Categories.Single().Budgets.Single().Spent.Should().Be(0m);
        response.Unbudgeted.Should().Equal(
            new UnbudgetedSpendingResponse(category.Id, "Víveres", budgeted.Id, "Supermercado", "EUR", 7m),
            new UnbudgetedSpendingResponse(category.Id, "Víveres", unbudgeted.Id, "Tiendas", "USD", 15m));
    }

    [Fact]
    public async Task Should_FollowTheSubcategory_When_ItMovesToOtherCategory()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId, name: "Peajes", categoryName: "Transporte");
        Category target = CategoryCommandData.GetCategory(BudgetCommandData.UserId, "Vehículo");
        _dbContext.Seed(c => c.Budgets, BudgetCommandData.GetBudget(subcategory));
        _dbContext.Seed(c => c.Transactions, TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 2), 12m));
        subcategory.Category.MoveSubcategory(subcategory.Id, target, BudgetCommandData.UtcNow);

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        CategoryBudgetsResponse category = response.Categories.Should().ContainSingle().Which;
        category.Name.Should().Be("Vehículo");
        category.Budgets.Single().Spent.Should().Be(12m);
    }

    [Fact]
    public async Task Should_ExcludeBudgetsOfOtherUsers()
    {
        // Arrange
        _dbContext.Seed(c => c.Budgets, BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.OtherUserId)));

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        response.Categories.Should().BeEmpty();
    }

    private async Task<MonthlyBudgetsResponse> GetMonth(int month, int year = 2026) =>
        (await _handler.Handle(new GetBudgetListQuery(new DateOnly(year, month, 15)), CancellationToken.None)).Value;
}
```

`test/Aurora.Coinly.Application.UnitTests/Budgets/GetList/GetBudgetListValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.GetList;

namespace Aurora.Coinly.Application.UnitTests.Budgets.GetList;

public sealed class GetBudgetListValidatorTests
{
    private readonly GetBudgetListValidator _validator;

    public GetBudgetListValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new GetBudgetListValidator(dateTimeService);
    }

    [Theory]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid) =>
        _validator.Validate(new GetBudgetListQuery(BudgetCommandData.Month(6, year))).IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs` (cambios):

```diff
@@ -126,6 +126,26 @@
         overlaps.Should().Be(expected);
     }
 
+    [Theory]
+    [InlineData(BudgetType.Fixed, BudgetType.Fixed)]
+    [InlineData(BudgetType.Variable, BudgetType.Variable)]
+    [InlineData(BudgetType.Occasional, BudgetType.Variable)]
+    public void Type_Should_FollowItsSubcategory(BudgetType currentType, BudgetType expected)
+    {
+        // Arrange
+        var budget = GetBudget();
+
+        // Act
+        budget.Subcategory.Category.UpdateSubcategory(
+            budget.SubcategoryId,
+            budget.Subcategory.Name,
+            currentType,
+            UpdatedOnUtc);
+
+        // Assert
+        budget.Type.Should().Be(expected);
+    }
+
     [Fact]
     public void ChangeAmount_Should_KeepThePreviousMonths()
     {
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → no compila: `CS1061`

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Application/Abstractions/Data/RecurringAmountExtensions.cs` (cambios):

```diff
@@ -4,6 +4,12 @@
 
 internal static class RecurringAmountExtensions
 {
+    // The ones with some month within the range
+    internal static IQueryable<TEntity> InForceIn<TEntity>(
+        this IQueryable<TEntity> amounts,
+        DateRange dateRange) where TEntity : RecurringAmount =>
+        amounts.Where(x => x.StartMonth <= dateRange.End && (x.LastMonth == null || x.LastMonth >= dateRange.Start));
+
     // What they are for was archived or changed, so they end in the same save. The ones left with no month are deleted
     internal static async Task EndAsync<TEntity>(
         this DbSet<TEntity> amounts,
```

`src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.GetList;

internal sealed class GetBudgetListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetBudgetListQuery, MonthlyBudgetsResponse>
{
    public async Task<Result<MonthlyBudgetsResponse>> Handle(
        GetBudgetListQuery query,
        CancellationToken cancellationToken)
    {
        var month = DateRange.OfMonth(query.Month);

        // Get the budgets in force that month
        List<Budget> budgets = await dbContext
            .Budgets
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        // Get what was spent
        List<SubcategorySpending> spending = await dbContext.GetSpendingAsync(
            userContext.UserId,
            month,
            cancellationToken);

        var monthlySpending = MonthlySpending.Allocate(budgets, spending);

        return new MonthlyBudgetsResponse(
            month.Start,
            GetCategories(budgets, monthlySpending, month.Start),
            await GetUnbudgetedAsync(monthlySpending.Unbudgeted, cancellationToken));
    }

    private static List<CategoryBudgetsResponse> GetCategories(
        List<Budget> budgets,
        MonthlySpending monthlySpending,
        DateOnly month) =>
        [.. budgets
            .GroupBy(x => x.Subcategory.CategoryId)
            .Select(group =>
            {
                Category category = group.First().Subcategory.Category;
                List<BudgetSummaryResponse> summaries =
                    [.. group
                        .Select(x => MapBudget(x, month, monthlySpending.GetSpent(x)))
                        .OrderBy(x => x.SubcategoryName)];

                return new CategoryBudgetsResponse(
                    category.Id,
                    category.Name,
                    category.Icon,
                    category.Color,
                    summaries,
                    GetTotals(summaries));
            })
            .OrderBy(x => x.Name)];

    private static BudgetSummaryResponse MapBudget(Budget budget, DateOnly month, decimal spent)
    {
        decimal amount = budget.GetAmount(month)!.Amount;

        return new BudgetSummaryResponse(
            budget.Id,
            budget.SubcategoryId,
            budget.Subcategory.Name,
            budget.Type,
            budget.Currency.Code,
            amount,
            spent,
            amount - spent,
            budget.StartMonth,
            budget.LastMonth);
    }

    private static List<BudgetTotalResponse> GetTotals(List<BudgetSummaryResponse> budgets) =>
        [.. budgets
            .GroupBy(x => x.Currency)
            .Select(x => new BudgetTotalResponse(
                x.Key,
                x.Sum(b => b.Amount),
                x.Sum(b => b.Spent),
                x.Sum(b => b.Remaining)))
            .OrderBy(x => x.Currency)];

    private async Task<List<UnbudgetedSpendingResponse>> GetUnbudgetedAsync(
        IReadOnlyCollection<SubcategorySpending> unbudgeted,
        CancellationToken cancellationToken)
    {
        if (unbudgeted.Count == 0)
        {
            return [];
        }

        List<Guid> subcategoryIds = [.. unbudgeted.Select(x => x.SubcategoryId).Distinct()];

        Dictionary<Guid, Subcategory> subcategories = await dbContext
            .Subcategories
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x => x.Category.UserId == userContext.UserId && subcategoryIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        return
            [.. unbudgeted
                .Select(x => (Spending: x, Subcategory: subcategories[x.SubcategoryId]))
                .Select(x => new UnbudgetedSpendingResponse(
                    x.Subcategory.CategoryId,
                    x.Subcategory.Category.Name,
                    x.Subcategory.Id,
                    x.Subcategory.Name,
                    x.Spending.Currency.Code,
                    x.Spending.Amount))
                .OrderBy(x => x.CategoryName)
                .ThenBy(x => x.SubcategoryName)
                .ThenBy(x => x.Currency)];
    }
}
```

`src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListQuery.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.GetList;

public sealed record GetBudgetListQuery(DateOnly Month) : IQuery<MonthlyBudgetsResponse>;
```

`src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.GetList;

internal sealed class GetBudgetListValidator : AbstractValidator<GetBudgetListQuery>
{
    public GetBudgetListValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Month).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/Budgets/GetList/MonthlyBudgetsResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.GetList;

public sealed record MonthlyBudgetsResponse(
    DateOnly Month,
    IReadOnlyCollection<CategoryBudgetsResponse> Categories,
    IReadOnlyCollection<UnbudgetedSpendingResponse> Unbudgeted);

public sealed record CategoryBudgetsResponse(
    Guid CategoryId,
    string Name,
    string Icon,
    string Color,
    IReadOnlyCollection<BudgetSummaryResponse> Budgets,
    IReadOnlyCollection<BudgetTotalResponse> Totals);

// Remaining is negative when more than the budget was spent
public sealed record BudgetSummaryResponse(
    Guid BudgetId,
    Guid SubcategoryId,
    string SubcategoryName,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    BudgetType BudgetType,
    string Currency,
    decimal Amount,
    decimal Spent,
    decimal Remaining,
    DateOnly StartMonth,
    DateOnly? LastMonth);

public sealed record BudgetTotalResponse(
    string Currency,
    decimal Amount,
    decimal Spent,
    decimal Remaining);

public sealed record UnbudgetedSpendingResponse(
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    string Currency,
    decimal Amount);
```

`src/Aurora.Coinly.Domain/Budgets/Budget.cs` (cambios):

```diff
@@ -8,6 +8,9 @@
     public Guid SubcategoryId { get; private set; }
     public Subcategory Subcategory { get; private set; } = null!;
 
+    // The current type of its subcategory. If it became occasional, the past months stay among the variable ones
+    public BudgetType Type => Subcategory.BudgetType is BudgetType.Fixed ? BudgetType.Fixed : BudgetType.Variable;
+
     private Budget() { } // EF Core
 
     private Budget(
```

`src/Aurora.Coinly.Infrastructure/Configurations/BudgetConfiguration.cs` (cambios):

```diff
@@ -8,6 +8,9 @@
     {
         builder.ConfigureRecurringAmount("budgets", "budget_amounts", "BudgetId");
 
+        // Read from its subcategory
+        builder.Ignore(x => x.Type);
+
         builder
             .HasOne(x => x.Subcategory)
             .WithMany()
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 698 tests, 0 fallos

- [x] Commit: `List the budgets of a month with what was spent and what is left` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Abstractions/Data/RecurringAmountExtensions.cs
git add src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs
git add src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListQuery.cs
git add src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListValidator.cs
git add src/Aurora.Coinly.Application/Budgets/GetList/MonthlyBudgetsResponse.cs
git add src/Aurora.Coinly.Domain/Budgets/Budget.cs
git add src/Aurora.Coinly.Infrastructure/Configurations/BudgetConfiguration.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/GetList/GetBudgetListHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/GetList/GetBudgetListValidatorTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "List the budgets of a month with what was spent and what is left"
```

### Tarea 12: ver un presupuesto con sus compras

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Budgets/GetById/BudgetResponse.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdHandler.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdQuery.cs`
- Crear: `src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdValidator.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdValidatorTests.cs`

COI-21.1 y COI-21.5. Si no está vigente ese mes, responde 404.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.GetById;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.Budgets.GetById;

public sealed class GetBudgetByIdHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetBudgetByIdHandler _handler;

    public GetBudgetByIdHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dbContext.Seed(c => c.Transactions);
        _handler = new GetBudgetByIdHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnThePurchasesThatAddUpToWhatWasSpent()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        Budget budget = BudgetCommandData.GetBudget(subcategory);
        budget.ChangeAmount(450m, BudgetCommandData.Month(5), BudgetCommandData.Today, BudgetCommandData.UtcNow);
        Transaction pending = TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 80m);
        Transaction paid = TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 2), 120m);
        _dbContext.Seed(c => c.Budgets, budget);
        _dbContext.Seed(
            c => c.Transactions,
            pending,
            paid,
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 9m, "EUR"),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 4, 1), 9m),
            TransactionCommandData.GetPendingExpense(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId), new DateOnly(2026, 3, 10), 9m));

        // Act
        Result<BudgetResponse> result = await GetBudget(budget, 3);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        BudgetResponse response = result.Value;
        response.Category.CategoryName.Should().Be("Víveres");
        response.Category.SubcategoryName.Should().Be("Supermercado");
        response.BudgetType.Should().Be(BudgetType.Variable);
        (response.Amount, response.Spent, response.Remaining).Should().Be((400m, 200m, 200m));
        response.Amounts.Should().Equal(
            new BudgetAmountResponse(BudgetCommandData.Month(3), 400m),
            new BudgetAmountResponse(BudgetCommandData.Month(5), 450m));
        response.Purchases.Should().Equal(
            new BudgetPurchaseResponse(paid.Id, new DateOnly(2026, 3, 2), paid.Description, 120m, TransactionStatus.Paid),
            new BudgetPurchaseResponse(pending.Id, new DateOnly(2026, 3, 10), pending.Description, 80m, TransactionStatus.Pending));
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItIsNotInForceThatMonth()
    {
        // Arrange
        Budget budget = BudgetCommandData.GetBudget(
            BudgetCommandData.GetSubcategory(BudgetCommandData.UserId),
            lastMonth: BudgetCommandData.Month(5));
        _dbContext.Seed(c => c.Budgets, budget);

        // Act & Assert
        (await GetBudget(budget, 2)).Error.Should().Be(BudgetErrors.NotFound);
        (await GetBudget(budget, 6)).Error.Should().Be(BudgetErrors.NotFound);
        (await GetBudget(budget, 5)).IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_BudgetBelongsToOtherUser()
    {
        // Arrange
        Budget budget = BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.OtherUserId));
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result<BudgetResponse> result = await GetBudget(budget, 3);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.NotFound);
    }

    private Task<Result<BudgetResponse>> GetBudget(Budget budget, int month) =>
        _handler.Handle(new GetBudgetByIdQuery(budget.Id, new DateOnly(2026, month, 15)), CancellationToken.None);
}
```

`test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.GetById;

namespace Aurora.Coinly.Application.UnitTests.Budgets.GetById;

public sealed class GetBudgetByIdValidatorTests
{
    private readonly GetBudgetByIdValidator _validator;

    public GetBudgetByIdValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new GetBudgetByIdValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(new GetBudgetByIdQuery(Guid.NewGuid(), BudgetCommandData.Month(3)), true);
        AssertValidity(new GetBudgetByIdQuery(Guid.Empty, BudgetCommandData.Month(3)), false);
        AssertValidity(new GetBudgetByIdQuery(Guid.NewGuid(), BudgetCommandData.Month(3, 2032)), false);
    }

    private void AssertValidity(GetBudgetByIdQuery query, bool isValid) =>
        _validator.Validate(query).IsValid.Should().Be(isValid);
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Application/Budgets/GetById/BudgetResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.GetById;

// Remaining is negative when more than the budget was spent
public sealed record BudgetResponse(
    Guid BudgetId,
    DateOnly Month,
    BudgetCategoryResponse Category,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    BudgetType BudgetType,
    string Currency,
    decimal Amount,
    decimal Spent,
    decimal Remaining,
    DateOnly StartMonth,
    DateOnly? LastMonth,
    IReadOnlyCollection<BudgetAmountResponse> Amounts,
    IReadOnlyCollection<BudgetPurchaseResponse> Purchases);

public sealed record BudgetCategoryResponse(
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    string Icon,
    string Color);

public sealed record BudgetAmountResponse(
    DateOnly FromMonth,
    decimal Amount);

public sealed record BudgetPurchaseResponse(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    decimal Amount,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionStatus Status);
```

`src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.GetById;

internal sealed class GetBudgetByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetBudgetByIdQuery, BudgetResponse>
{
    public async Task<Result<BudgetResponse>> Handle(
        GetBudgetByIdQuery query,
        CancellationToken cancellationToken)
    {
        var month = DateRange.OfMonth(query.Month);

        // Get budget
        Budget? budget = await dbContext
            .Budgets
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        // In a month without the budget there is nothing to show
        Money? amount = budget?.GetAmount(month.Start);

        if (budget is null || amount is null)
        {
            return Result.Fail<BudgetResponse>(BudgetErrors.NotFound);
        }

        // Get the purchases that add up to what was spent
        List<BudgetPurchaseResponse> purchases = await dbContext
            .GetPurchases(userContext.UserId, month)
            .Where(x => x.SubcategoryId == budget.SubcategoryId && x.Amount.Currency == budget.Currency)
            .OrderBy(x => x.TransactionDate)
            .ThenBy(x => x.CreatedOnUtc)
            .Select(x => new BudgetPurchaseResponse(
                x.Id,
                x.TransactionDate,
                x.Description,
                x.Amount.Amount,
                x.Status))
            .ToListAsync(cancellationToken);

        decimal spent = purchases.Sum(x => x.Amount);
        Category category = budget.Subcategory.Category;

        return new BudgetResponse(
            budget.Id,
            month.Start,
            new BudgetCategoryResponse(
                category.Id,
                category.Name,
                budget.SubcategoryId,
                budget.Subcategory.Name,
                category.Icon,
                category.Color),
            budget.Type,
            budget.Currency.Code,
            amount.Amount,
            spent,
            amount.Amount - spent,
            budget.StartMonth,
            budget.LastMonth,
            [.. budget.Amounts
                .OrderBy(x => x.FromMonth)
                .Select(x => new BudgetAmountResponse(x.FromMonth, x.Amount.Amount))],
            purchases);
    }
}
```

`src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdQuery.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.GetById;

public sealed record GetBudgetByIdQuery(Guid Id, DateOnly Month) : IQuery<BudgetResponse>;
```

`src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.Budgets.GetById;

internal sealed class GetBudgetByIdValidator : AbstractValidator<GetBudgetByIdQuery>
{
    public GetBudgetByIdValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Month).MustBeNearbyMonth(dateTimeService);
    }
}
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 702 tests, 0 fallos

- [x] Commit: `Show a budget of a month with the purchases that add up` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Budgets/GetById/BudgetResponse.cs
git add src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdHandler.cs
git add src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdQuery.cs
git add src/Aurora.Coinly.Application/Budgets/GetById/GetBudgetByIdValidator.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/GetById/GetBudgetByIdValidatorTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Show a budget of a month with the purchases that add up"
```

### Tarea 13: endpoints de presupuestos

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Budgets/ChangeBudgetAmount.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Budgets/CreateBudget.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Budgets/DiscardBudget.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgetById.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgets.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/Budgets/SetBudgetLastMonth.cs`

COI-20 y COI-21. No tiene tests propios: los tests de arquitectura revisan los endpoints, y el comportamiento se comprueba por HTTP en la verificación final.

- [x] Implementar

`src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (cambios):

```diff
@@ -8,6 +8,7 @@
 @today = <fecha de hoy en UTC, YYYY-MM-DD>
 @methodId = <id de un método de pago>
 @transactionId = <id de una transacción>
+@budgetId = <id de un presupuesto>
 
 ### Login
 POST {{host}}/auth/login
@@ -422,6 +423,50 @@
   "undoneOn": "2026-12-20"
 }
 
+### Create a monthly budget (it repeats until its last month; without one, it has no end)
+POST {{host}}/budgets
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "subcategoryId": "{{subcategoryId}}",
+  "currencyCode": "USD",
+  "amount": 400.00,
+  "startMonth": "2026-12-01",
+  "lastMonth": null
+}
+
+### Budgets of a month, with what was spent and what is left (any day of the month)
+GET {{host}}/budgets?month=2026-12-01
+Authorization: Bearer {{token}}
+
+### A budget of a month, with its purchases
+GET {{host}}/budgets/{{budgetId}}?month=2026-12-01
+Authorization: Bearer {{token}}
+
+### Change the amount of a budget from a month on
+PUT {{host}}/budgets/{{budgetId}}/amount
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "amount": 450.00,
+  "fromMonth": "2027-02-01"
+}
+
+### Set the last month of a budget (null: no end)
+PUT {{host}}/budgets/{{budgetId}}/lastmonth
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "lastMonth": "2027-06-01"
+}
+
+### Delete a budget (only if it didn't count in a past month)
+DELETE {{host}}/budgets/{{budgetId}}
+Authorization: Bearer {{token}}
+
 ### Dashboard
 GET {{host}}/dashboard
 Authorization: Bearer {{token}}
```

`src/Aurora.Coinly.Api/Endpoints/Budgets/ChangeBudgetAmount.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.ChangeAmount;

namespace Aurora.Coinly.Api.Endpoints.Budgets;

public sealed class ChangeBudgetAmount : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "budgets/{id}/amount",
            async (
                Guid id,
                [FromBody] ChangeBudgetAmountRequest request,
                ICommandHandler<ChangeBudgetAmountCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ChangeBudgetAmountCommand(id, request.Amount, request.FromMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ChangeBudgetAmount")
            .WithTags(EndpointTags.Budgets)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record ChangeBudgetAmountRequest(
        decimal Amount,
        DateOnly FromMonth);
}
```

`src/Aurora.Coinly.Api/Endpoints/Budgets/CreateBudget.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.Create;

namespace Aurora.Coinly.Api.Endpoints.Budgets;

public sealed class CreateBudget : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "budgets",
            async (
                [FromBody] CreateBudgetRequest request,
                ICommandHandler<CreateBudgetCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateBudgetCommand(
                    request.SubcategoryId,
                    request.CurrencyCode,
                    request.Amount,
                    request.StartMonth,
                    request.LastMonth);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateBudget")
            .WithTags(EndpointTags.Budgets)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateBudgetRequest(
        Guid SubcategoryId,
        string CurrencyCode,
        decimal Amount,
        DateOnly StartMonth,
        DateOnly? LastMonth);
}
```

`src/Aurora.Coinly.Api/Endpoints/Budgets/DiscardBudget.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.Discard;

namespace Aurora.Coinly.Api.Endpoints.Budgets;

public sealed class DiscardBudget : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "budgets/{id}",
            async (
                Guid id,
                ICommandHandler<DiscardBudgetCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new DiscardBudgetCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("DiscardBudget")
            .WithTags(EndpointTags.Budgets)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgetById.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.GetById;

namespace Aurora.Coinly.Api.Endpoints.Budgets;

public sealed class GetBudgetById : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "budgets/{id}",
            async (
                Guid id,
                [FromQuery(Name = "month")] DateOnly month,
                IQueryHandler<GetBudgetByIdQuery, BudgetResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetBudgetByIdQuery(id, month);

                Result<BudgetResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetBudgetById")
            .WithTags(EndpointTags.Budgets)
            .Produces<BudgetResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgets.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.GetList;

namespace Aurora.Coinly.Api.Endpoints.Budgets;

public sealed class GetBudgets : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "budgets",
            async (
                [FromQuery(Name = "month")] DateOnly month,
                IQueryHandler<GetBudgetListQuery, MonthlyBudgetsResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetBudgetListQuery(month);

                Result<MonthlyBudgetsResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetBudgets")
            .WithTags(EndpointTags.Budgets)
            .Produces<MonthlyBudgetsResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/Budgets/SetBudgetLastMonth.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets.SetLastMonth;

namespace Aurora.Coinly.Api.Endpoints.Budgets;

public sealed class SetBudgetLastMonth : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "budgets/{id}/lastmonth",
            async (
                Guid id,
                [FromBody] SetBudgetLastMonthRequest request,
                ICommandHandler<SetBudgetLastMonthCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new SetBudgetLastMonthCommand(id, request.LastMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("SetBudgetLastMonth")
            .WithTags(EndpointTags.Budgets)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record SetBudgetLastMonthRequest(DateOnly? LastMonth);
}
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 702 tests, 0 fallos

- [x] Commit: `Expose the budget endpoints` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Api/Aurora.Coinly.Api.http
git add src/Aurora.Coinly.Api/Endpoints/Budgets/ChangeBudgetAmount.cs
git add src/Aurora.Coinly.Api/Endpoints/Budgets/CreateBudget.cs
git add src/Aurora.Coinly.Api/Endpoints/Budgets/DiscardBudget.cs
git add src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgetById.cs
git add src/Aurora.Coinly.Api/Endpoints/Budgets/GetBudgets.cs
git add src/Aurora.Coinly.Api/Endpoints/Budgets/SetBudgetLastMonth.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Expose the budget endpoints"
```

### Tarea 14: `AnnualGoal` y su aporte mensual

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Domain/AnnualGoals/AnnualGoal.cs`
- Crear: `src/Aurora.Coinly.Domain/AnnualGoals/AnnualGoalErrors.cs`
- Test (crear): `test/Aurora.Coinly.Domain.UnitTests/AnnualGoals/AnnualGoalData.cs`
- Test (crear): `test/Aurora.Coinly.Domain.UnitTests/AnnualGoals/AnnualGoalTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs`

COI-22.1, COI-22.2, COI-22.3 y COI-22.5. `GetContribution` reparte lo que falta entre los meses que quedan del año, redondea hacia abajo al centavo y deja la diferencia en diciembre.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/AnnualGoals/AnnualGoalData.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.UnitTests.Categories;

namespace Aurora.Coinly.Domain.UnitTests.AnnualGoals;

internal static class AnnualGoalData
{
    public static readonly DateTime CreatedOnUtc = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 7, 10, 12, 0, 0, DateTimeKind.Utc);

    public static DateOnly Month(int month, int year = 2026) => new(year, month, 1);

    // Created in its own first month, unless the test needs other day
    public static AnnualGoal GetGoal(decimal amount = 1200m, DateOnly? startMonth = null, decimal spentBefore = 0m) =>
        CreateGoal(amount: amount, startMonth: startMonth, spentBefore: spentBefore).Value;

    public static Result<AnnualGoal> CreateGoal(
        Subcategory? subcategory = null,
        decimal amount = 1200m,
        DateOnly? startMonth = null,
        decimal spentBefore = 0m,
        DateOnly? today = null)
    {
        Subcategory target = subcategory ?? CategoryData.GetSubcategory(BudgetType.Occasional);
        DateOnly start = startMonth ?? Month(1);

        return AnnualGoal.Create(
            target.Category.UserId,
            target,
            new Money(amount, Currency.Usd),
            start,
            new Money(spentBefore, Currency.Usd),
            today ?? start,
            CreatedOnUtc);
    }
}
```

`test/Aurora.Coinly.Domain.UnitTests/AnnualGoals/AnnualGoalTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.UnitTests.Categories;
using static Aurora.Coinly.Domain.UnitTests.AnnualGoals.AnnualGoalData;

namespace Aurora.Coinly.Domain.UnitTests.AnnualGoals;

public class AnnualGoalTests : BaseTest
{
    [Fact]
    public void Create_Should_SetProperties()
    {
        // Arrange
        var subcategory = CategoryData.GetSubcategory(BudgetType.Occasional);

        // Act
        var result = CreateGoal(subcategory, 600m, new DateOnly(2026, 7, 10), 120m);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        var goal = result.Value;
        goal.UserId.Should().Be(subcategory.Category.UserId);
        goal.SubcategoryId.Should().Be(subcategory.Id);
        goal.StartMonth.Should().Be(Month(7));
        goal.LastMonth.Should().BeNull();
        goal.SpentBefore.Should().Be(new Money(120m, Currency.Usd));
        goal.GetGoal(2026).Should().Be(new Money(600m, Currency.Usd));
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryIsNotOccasional()
    {
        // Arrange
        var income = CategoryData.GetCategory(TransactionType.Income).Subcategories.First();

        // Act & Assert
        AssertFails(CreateGoal(CategoryData.GetSubcategory(BudgetType.Fixed)), AnnualGoalErrors.TypeNotAllowed);
        AssertFails(CreateGoal(CategoryData.GetSubcategory(BudgetType.Variable)), AnnualGoalErrors.TypeNotAllowed);
        AssertFails(CreateGoal(income), AnnualGoalErrors.TypeNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenDataIsInvalid()
    {
        // Arrange
        var archived = CategoryData.GetSubcategory(BudgetType.Occasional);
        archived.Category.ArchiveSubcategory(archived.Id, CreatedOnUtc);

        // Act & Assert
        AssertFails(CreateGoal(archived), CategoryErrors.SubcategoryIsArchived);
        AssertFails(CreateGoal(amount: 0m), RecurringAmountErrors.InvalidAmount);
        AssertFails(CreateGoal(startMonth: Month(1), today: new DateOnly(2026, 2, 15)), RecurringAmountErrors.MonthInPast);
    }

    [Fact]
    public void GetContribution_Should_SplitTheGoalInTwelveMonths()
    {
        // Arrange
        var goal = GetGoal(1200m);

        // Act & Assert
        GetYear(goal, 2026).Should().AllBeEquivalentTo(100m).And.HaveCount(12);
        GetYear(goal, 2027).Should().AllBeEquivalentTo(100m).And.HaveCount(12);
        goal.GetContribution(Month(12, 2025)).Should().BeNull();
    }

    [Fact]
    public void GetContribution_Should_SplitWhatIsMissingBetweenTheMonthsLeft()
    {
        // Arrange: 600 from July, with 120 already spent that year
        var goal = GetGoal(600m, Month(7), 120m);

        // Act & Assert
        GetYear(goal, 2026).Should().Equal(80m, 80m, 80m, 80m, 80m, 80m);
        GetYear(goal, 2027).Should().AllBeEquivalentTo(50m).And.HaveCount(12);
    }

    [Fact]
    public void GetContribution_Should_LeaveTheRestToDecember()
    {
        // Arrange
        var goal = GetGoal(100m);

        // Act
        var contributions = GetYear(goal, 2026);

        // Assert
        contributions.Take(11).Should().AllBeEquivalentTo(8.33m);
        contributions[11].Should().Be(8.37m);
        contributions.Sum().Should().Be(100m);
    }

    [Fact]
    public void GetContribution_Should_KeepThePreviousMonths_WhenTheGoalGoesUp()
    {
        // Arrange
        var goal = GetGoal(1200m);

        // Act
        goal.ChangeAmount(1800m, Month(7), new DateOnly(2026, 7, 10), UpdatedOnUtc);

        // Assert
        GetYear(goal, 2026).Should().Equal(100m, 100m, 100m, 100m, 100m, 100m, 200m, 200m, 200m, 200m, 200m, 200m);
        GetYear(goal, 2027).Should().AllBeEquivalentTo(150m);
    }

    [Fact]
    public void GetContribution_Should_RoundAgain_WhenTheGoalChanges()
    {
        // Arrange: 49.98 were set aside until June, so 150.02 are left
        var goal = GetGoal(100m);

        // Act
        goal.ChangeAmount(200m, Month(7), new DateOnly(2026, 7, 10), UpdatedOnUtc);

        // Assert
        var contributions = GetYear(goal, 2026);
        contributions.Skip(6).Should().Equal(25m, 25m, 25m, 25m, 25m, 25.02m);
        contributions.Sum().Should().Be(200m);
    }

    [Fact]
    public void GetContribution_Should_BeZero_WhenTheGoalIsAlreadyCovered()
    {
        // Arrange
        var spentMore = GetGoal(600m, Month(7), 700m);
        var goesDown = GetGoal(1200m);

        // Act: 600 were set aside until June
        goesDown.ChangeAmount(500m, Month(7), new DateOnly(2026, 7, 10), UpdatedOnUtc);

        // Assert
        GetYear(spentMore, 2026).Should().AllBeEquivalentTo(0m);
        GetYear(spentMore, 2027).Should().AllBeEquivalentTo(50m);
        GetYear(goesDown, 2026).Skip(6).Should().AllBeEquivalentTo(0m);
    }

    [Fact]
    public void GetContribution_Should_TakeEverything_WhenItStartsInDecember()
    {
        // Arrange
        var goal = GetGoal(100m, Month(12), 30m);

        // Act & Assert
        GetYear(goal, 2026).Should().Equal(70m);
    }

    [Fact]
    public void End_Should_MakeThisMonthTheLast()
    {
        // Arrange
        var goal = GetGoal(1200m);

        // Act
        var result = goal.End(new DateOnly(2026, 7, 10), UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        goal.LastMonth.Should().Be(Month(7));
        GetYear(goal, 2026).Should().AllBeEquivalentTo(100m).And.HaveCount(7);
        goal.GetGoal(2026)!.Amount.Should().Be(1200m);
        goal.GetGoal(2027).Should().BeNull();
    }

    [Fact]
    public void End_Should_Fail_WhenItHasEndedOrHasNotStarted()
    {
        // Arrange
        var ended = GetGoal(1200m);
        ended.End(new DateOnly(2026, 3, 10), UpdatedOnUtc);
        var future = CreateGoal(startMonth: Month(9), today: new DateOnly(2026, 7, 10)).Value;

        // Act & Assert
        AssertFails(ended.End(new DateOnly(2026, 7, 10), UpdatedOnUtc), RecurringAmountErrors.HasEnded);
        AssertFails(future.End(new DateOnly(2026, 7, 10), UpdatedOnUtc), AnnualGoalErrors.NotStarted);
        ended.LastMonth.Should().Be(Month(3));
        future.LastMonth.Should().BeNull();
    }

    [Fact]
    public void GetGoal_Should_ReturnTheLastAmountOfTheYear()
    {
        // Arrange
        var goal = GetGoal(1200m, Month(3));
        goal.ChangeAmount(1800m, Month(7), new DateOnly(2026, 3, 10), UpdatedOnUtc);
        goal.ChangeAmount(900m, Month(2, 2027), new DateOnly(2026, 3, 10), UpdatedOnUtc);

        // Act & Assert
        goal.GetGoal(2025).Should().BeNull();
        goal.GetGoal(2026)!.Amount.Should().Be(1800m);
        goal.GetGoal(2027)!.Amount.Should().Be(900m);
    }

    // The contributions of the months in force
    private static List<decimal> GetYear(AnnualGoal goal, int year) =>
        [.. Enumerable.Range(1, 12)
            .Select(x => goal.GetContribution(Month(x, year)))
            .OfType<Money>()
            .Select(x => x.Amount)];

    private static void AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }
}
```

`test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 ﻿global using Aurora.Coinly.Domain.Abstractions;
+global using Aurora.Coinly.Domain.AnnualGoals;
 global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
 global using Aurora.Coinly.Domain.Methods;
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Domain/AnnualGoals/AnnualGoal.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.Categories;

namespace Aurora.Coinly.Domain.AnnualGoals;

// What a person expects to spend in a year in an occasional subcategory, and how much to set aside every month for it
public sealed class AnnualGoal : RecurringAmount
{
    private const int MonthsInYear = 12;

    public Guid SubcategoryId { get; private set; }
    public Subcategory Subcategory { get; private set; } = null!;

    // Already spent in the starting year when the goal was created. Later purchases don't change the contributions
    public Money SpentBefore { get; private set; } = null!;

    private AnnualGoal() { } // EF Core

    private AnnualGoal(
        Guid id,
        Guid userId,
        Subcategory subcategory,
        Money amount,
        DateOnly startMonth,
        Money spentBefore,
        DateTime createdOnUtc) : base(id, userId, amount, startMonth, null, createdOnUtc)
    {
        SubcategoryId = subcategory.Id;
        Subcategory = subcategory;
        SpentBefore = spentBefore;
    }

    // Nothing spent before counts for a goal that starts in a later year
    public static Result<AnnualGoal> Create(
        Guid userId,
        Subcategory subcategory,
        Money amount,
        DateOnly startMonth,
        Money spentBefore,
        DateOnly today,
        DateTime createdOnUtc)
    {
        var goal = new AnnualGoal(
            Guid.NewGuid(),
            userId,
            subcategory,
            amount,
            startMonth,
            spentBefore,
            createdOnUtc);

        BaseError? error = goal.ValidateCreation(today);

        return error is null ? goal : Result.Fail<AnnualGoal>(error);
    }

    // This month is the last one that asks for a contribution
    public Result End(DateOnly today, DateTime updatedOnUtc)
    {
        if (HasEnded(today))
        {
            return Result.Fail(RecurringAmountErrors.HasEnded);
        }

        return EndBy(today, updatedOnUtc)
            ? Result.Ok()
            : Result.Fail(AnnualGoalErrors.NotStarted);
    }

    // The goal in its last month of that year. Nothing when it isn't in force in any of them
    public Money? GetGoal(int year)
    {
        DateOnly lastMonth = LastMonth?.Year == year
            ? LastMonth.Value
            : new DateOnly(year, MonthsInYear, 1);

        return GetAmount(lastMonth);
    }

    // What is missing for the goal, split between the months left in the year. It is split again when the goal changes,
    // rounded down, and December takes the rest: the contributions of a whole year add up to the goal exactly
    public Money? GetContribution(DateOnly month)
    {
        DateOnly target = ToMonth(month);
        if (GetAmount(target) is null)
        {
            return null;
        }

        DateOnly firstMonth = StartMonth.Year == target.Year ? StartMonth : new DateOnly(target.Year, 1, 1);
        decimal covered = StartMonth.Year == target.Year ? SpentBefore.Amount : 0m;
        decimal? previousGoal = null;
        decimal share = 0m;
        decimal contribution = 0m;

        for (DateOnly current = firstMonth; current <= target; current = current.AddMonths(1))
        {
            decimal goal = GetAmount(current)!.Amount;
            decimal missing = Math.Max(goal - covered, 0m);

            if (goal != previousGoal)
            {
                int monthsLeft = MonthsInYear - current.Month + 1;
                share = Math.Round(missing / monthsLeft, Money.Scale, MidpointRounding.ToZero);
                previousGoal = goal;
            }

            contribution = current.Month == MonthsInYear ? missing : share;
            covered += contribution;
        }

        return new Money(contribution, Currency);
    }

    protected override BaseError? ValidateTarget() =>
        Subcategory.ValidateAvailability() ??
        (Subcategory.BudgetType is BudgetType.Occasional ? null : AnnualGoalErrors.TypeNotAllowed);
}
```

`src/Aurora.Coinly.Domain/AnnualGoals/AnnualGoalErrors.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.AnnualGoals;

public static class AnnualGoalErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "AnnualGoal.NotFound",
        "The annual goal with the specified identifier was not found");

    public static readonly BaseError AlreadyExists = BaseError.Conflict(
        "AnnualGoal.AlreadyExists",
        "The subcategory already has an annual goal in those months");

    public static readonly BaseError TypeNotAllowed = BaseError.Validation(
        "AnnualGoal.TypeNotAllowed",
        "Only an occasional expense subcategory can have an annual goal");

    public static readonly BaseError NotStarted = BaseError.Validation(
        "AnnualGoal.NotStarted",
        "The annual goal has not started yet, so it can only be deleted");
}
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 715 tests, 0 fallos

- [x] Commit: `Add annual goals with a monthly contribution` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/AnnualGoals/AnnualGoal.cs
git add src/Aurora.Coinly.Domain/AnnualGoals/AnnualGoalErrors.cs
git add test/Aurora.Coinly.Domain.UnitTests/AnnualGoals/AnnualGoalData.cs
git add test/Aurora.Coinly.Domain.UnitTests/AnnualGoals/AnnualGoalTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Add annual goals with a monthly contribution"
```

### Tarea 15: crear, cambiar, terminar y eliminar una meta

**Skill:** `create-feature` y `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountCommand.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountHandler.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountValidator.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalCommand.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalHandler.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalValidator.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalCommand.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalHandler.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalValidator.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalCommand.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalHandler.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/GlobalUsings.cs`
- Crear: `src/Aurora.Coinly.Infrastructure/Configurations/AnnualGoalConfiguration.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/AnnualGoalCommandData.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Create/CreateAnnualGoalHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Create/CreateAnnualGoalValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Discard/DiscardAnnualGoalHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/End/EndAnnualGoalHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs`

COI-22.1, COI-22.3 y COI-22.5. Al crearla se guarda lo ya gastado ese año en su moneda, para que el aporte no cambie con las compras posteriores.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/AnnualGoals/AnnualGoalCommandData.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.UnitTests.Budgets;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals;

internal static class AnnualGoalCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);

    public static DateOnly Month(int month, int year = 2026) => new(year, month, 1);

    public static Subcategory GetSubcategory(Guid userId, BudgetType budgetType = BudgetType.Occasional) =>
        BudgetCommandData.GetSubcategory(userId, budgetType, "Viajes", "Ocio");

    // Created in its own first month, so it can start before today
    public static AnnualGoal GetAnnualGoal(
        Subcategory subcategory,
        decimal amount = 1200m,
        DateOnly? startMonth = null,
        decimal spentBefore = 0m,
        string currencyCode = "USD")
    {
        DateOnly start = startMonth ?? Month(1);
        var currency = Currency.FromCode(currencyCode);

        return AnnualGoal.Create(
            subcategory.Category.UserId,
            subcategory,
            new Money(amount, currency),
            start,
            new Money(spentBefore, currency),
            start,
            UtcNow).Value;
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.ChangeAmount;

public sealed class ChangeAnnualGoalAmountHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ChangeAnnualGoalAmountHandler _handler;

    public ChangeAnnualGoalAmountHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dateTimeService.UtcNow.Returns(AnnualGoalCommandData.UtcNow);
        _dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _handler = new ChangeAnnualGoalAmountHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeAmountFromThatMonth_When_AnnualGoalIsOwn()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId);

        // Act
        Result result = await ChangeAmount(goal, AnnualGoalCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        goal.GetAmount(AnnualGoalCommandData.Month(4))!.Amount.Should().Be(1200m);
        goal.GetAmount(AnnualGoalCommandData.Month(5))!.Amount.Should().Be(450m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_MonthHasPassed()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId);

        // Act
        Result result = await ChangeAmount(goal, AnnualGoalCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.MonthInPast);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_AnnualGoalBelongsToOtherUser()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.OtherUserId);

        // Act
        Result result = await ChangeAmount(goal, AnnualGoalCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(AnnualGoalErrors.NotFound);
        goal.Amounts.Should().ContainSingle();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private AnnualGoal SeedGoal(Guid userId)
    {
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(
            AnnualGoalCommandData.GetSubcategory(userId),
            startMonth: AnnualGoalCommandData.Month(1));
        _dbContext.Seed(c => c.AnnualGoals, goal);

        return goal;
    }

    private Task<Result> ChangeAmount(AnnualGoal goal, DateOnly fromMonth) =>
        _handler.Handle(new ChangeAnnualGoalAmountCommand(goal.Id, 450m, fromMonth), CancellationToken.None);
}
```

`test/Aurora.Coinly.Application.UnitTests/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.ChangeAmount;

public sealed class ChangeAnnualGoalAmountValidatorTests
{
    private static readonly ChangeAnnualGoalAmountCommand ValidCommand = new(Guid.NewGuid(), 450m, AnnualGoalCommandData.Month(5));

    private readonly ChangeAnnualGoalAmountValidator _validator;

    public ChangeAnnualGoalAmountValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _validator = new ChangeAnnualGoalAmountValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { FromMonth = AnnualGoalCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(ChangeAnnualGoalAmountCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Create/CreateAnnualGoalHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.Create;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.Create;

public sealed class CreateAnnualGoalHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateAnnualGoalHandler _handler;

    public CreateAnnualGoalHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dateTimeService.UtcNow.Returns(AnnualGoalCommandData.UtcNow);
        _dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _handler = new CreateAnnualGoalHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_TakeOffWhatWasSpentThisYearInItsCurrency()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        SeedData(subcategory);
        SeedPurchases(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, AnnualGoalCommandData.Month(3));

        // Assert: 600 - 100, in ten months
        result.IsSuccessful.Should().BeTrue();
        _dbContext.AnnualGoals.Received(1).Add(Arg.Is<AnnualGoal>(x =>
            x.Id == result.Value &&
            x.UserId == AnnualGoalCommandData.UserId &&
            x.SubcategoryId == subcategory.Id &&
            x.SpentBefore == new Money(100m, Currency.Usd) &&
            x.GetContribution(AnnualGoalCommandData.Month(3)) == new Money(50m, Currency.Usd)));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_TakeOffNothing_When_ItStartsNextYear()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        SeedData(subcategory);
        SeedPurchases(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, AnnualGoalCommandData.Month(1, 2027));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.AnnualGoals.Received(1).Add(Arg.Is<AnnualGoal>(x => x.SpentBefore.IsZero()));
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_ItHasAGoalInOtherCurrency()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        SeedData(subcategory, AnnualGoalCommandData.GetAnnualGoal(subcategory, currencyCode: "EUR"));

        // Act
        Result<Guid> result = await Create(subcategory.Id, AnnualGoalCommandData.Month(3));

        // Assert
        await AssertFails(result, AnnualGoalErrors.AlreadyExists);
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_SubcategoryIsNotOccasional()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId, BudgetType.Fixed);
        SeedData(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, AnnualGoalCommandData.Month(3));

        // Assert
        await AssertFails(result, AnnualGoalErrors.TypeNotAllowed);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_SubcategoryBelongsToOtherUser()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.OtherUserId);
        SeedData(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, AnnualGoalCommandData.Month(3));

        // Assert
        await AssertFails(result, CategoryErrors.SubcategoryNotFound);
    }

    private void SeedData(Subcategory subcategory, params AnnualGoal[] goals)
    {
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.Subcategories, subcategory);
        _dbContext.Seed(c => c.Transactions);
        _dbContext.Seed(c => c.AnnualGoals, goals);
    }

    // 100 USD this year; the rest is from last year or in other currency
    private void SeedPurchases(Subcategory subcategory) => _dbContext.Seed(
        c => c.Transactions,
        TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 1, 1), 60m),
        TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 15), 40m),
        TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 2, 1), 9m, "EUR"),
        TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2025, 12, 31), 9m));

    private Task<Result<Guid>> Create(Guid subcategoryId, DateOnly startMonth) =>
        _handler.Handle(new CreateAnnualGoalCommand(subcategoryId, "USD", 600m, startMonth), CancellationToken.None);

    private async Task AssertFails(Result<Guid> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Create/CreateAnnualGoalValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.Create;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.Create;

public sealed class CreateAnnualGoalValidatorTests
{
    private static readonly CreateAnnualGoalCommand ValidCommand = new(
        Guid.NewGuid(),
        "USD",
        1200m,
        AnnualGoalCommandData.Month(3));

    private readonly CreateAnnualGoalValidator _validator;

    public CreateAnnualGoalValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _validator = new CreateAnnualGoalValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { SubcategoryId = Guid.Empty }, false);
        AssertValidity(ValidCommand with { CurrencyCode = "XXX" }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { StartMonth = AnnualGoalCommandData.Month(1, 2031) }, true);
        AssertValidity(ValidCommand with { StartMonth = AnnualGoalCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(CreateAnnualGoalCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Discard/DiscardAnnualGoalHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.Discard;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.Discard;

public sealed class DiscardAnnualGoalHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DiscardAnnualGoalHandler _handler;

    public DiscardAnnualGoalHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _handler = new DiscardAnnualGoalHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_RemoveAnnualGoal_When_ItStartedThisMonth()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId, startMonth: 3);

        // Act
        Result result = await Discard(goal);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.AnnualGoals.Received(1).Remove(goal);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_ItAlreadyCountedInAPastMonth()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId, startMonth: 2);

        // Act
        Result result = await Discard(goal);

        // Assert
        await AssertFails(result, RecurringAmountErrors.AlreadyStarted);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_AnnualGoalBelongsToOtherUser()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.OtherUserId, startMonth: 3);

        // Act
        Result result = await Discard(goal);

        // Assert
        await AssertFails(result, AnnualGoalErrors.NotFound);
    }

    private AnnualGoal SeedGoal(Guid userId, int startMonth)
    {
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(
            AnnualGoalCommandData.GetSubcategory(userId),
            startMonth: AnnualGoalCommandData.Month(startMonth));
        _dbContext.Seed(c => c.AnnualGoals, goal);

        return goal;
    }

    private Task<Result> Discard(AnnualGoal goal) =>
        _handler.Handle(new DiscardAnnualGoalCommand(goal.Id), CancellationToken.None);

    private async Task AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        _dbContext.AnnualGoals.DidNotReceive().Remove(Arg.Any<AnnualGoal>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/AnnualGoals/End/EndAnnualGoalHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.End;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.End;

public sealed class EndAnnualGoalHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly EndAnnualGoalHandler _handler;

    public EndAnnualGoalHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dateTimeService.UtcNow.Returns(AnnualGoalCommandData.UtcNow);
        _dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _handler = new EndAnnualGoalHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_EndThisMonth_When_GoalIsOwn()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId, AnnualGoalCommandData.Month(1));

        // Act
        Result result = await End(goal);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        goal.LastMonth.Should().Be(AnnualGoalCommandData.Month(3));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_ItHasNotStarted()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId, AnnualGoalCommandData.Month(4));

        // Act
        Result result = await End(goal);

        // Assert
        await AssertFails(result, AnnualGoalErrors.NotStarted);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_GoalBelongsToOtherUser()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.OtherUserId, AnnualGoalCommandData.Month(1));

        // Act
        Result result = await End(goal);

        // Assert
        await AssertFails(result, AnnualGoalErrors.NotFound);
        goal.LastMonth.Should().BeNull();
    }

    private AnnualGoal SeedGoal(Guid userId, DateOnly startMonth)
    {
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(
            AnnualGoalCommandData.GetSubcategory(userId),
            startMonth: startMonth);
        _dbContext.Seed(c => c.AnnualGoals, goal);

        return goal;
    }

    private Task<Result> End(AnnualGoal goal) =>
        _handler.Handle(new EndAnnualGoalCommand(goal.Id), CancellationToken.None);

    private async Task AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs` (cambios):

```diff
@@ -3,6 +3,7 @@
 global using Aurora.Coinly.Application.Abstractions.Time;
 global using Aurora.Coinly.Application.UnitTests.Abstractions;
 global using Aurora.Coinly.Domain.Abstractions;
+global using Aurora.Coinly.Domain.AnnualGoals;
 global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
 global using Aurora.Coinly.Domain.Methods;
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs` (cambios):

```diff
@@ -2,6 +2,7 @@
 
 public interface ICoinlyDbContext : IAsyncDisposable
 {
+    DbSet<AnnualGoal> AnnualGoals { get; }
     DbSet<Budget> Budgets { get; }
     DbSet<Category> Categories { get; }
     DbSet<Subcategory> Subcategories { get; }
```

`src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

public sealed record ChangeAnnualGoalAmountCommand(
    Guid Id,
    decimal Amount,
    DateOnly FromMonth) : ICommand;
```

`src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

internal sealed class ChangeAnnualGoalAmountHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ChangeAnnualGoalAmountCommand>
{
    public async Task<Result> Handle(
        ChangeAnnualGoalAmountCommand command,
        CancellationToken cancellationToken)
    {
        // Get goal
        AnnualGoal? goal = await dbContext
            .AnnualGoals
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (goal is null)
        {
            return Result.Fail(AnnualGoalErrors.NotFound);
        }

        // Change amount
        Result result = goal.ChangeAmount(
            command.Amount,
            command.FromMonth,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

internal sealed class ChangeAnnualGoalAmountValidator : AbstractValidator<ChangeAnnualGoalAmountCommand>
{
    public ChangeAnnualGoalAmountValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.FromMonth).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.Create;

public sealed record CreateAnnualGoalCommand(
    Guid SubcategoryId,
    string CurrencyCode,
    decimal Amount,
    DateOnly StartMonth) : ICommand<Guid>;
```

`src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalHandler.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets;
using Aurora.Coinly.Application.Transactions;

namespace Aurora.Coinly.Application.AnnualGoals.Create;

internal sealed class CreateAnnualGoalHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateAnnualGoalCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateAnnualGoalCommand command,
        CancellationToken cancellationToken)
    {
        // Get subcategory
        Result<Subcategory> subcategoryResult = await dbContext.GetSubcategoryAsync(
            command.SubcategoryId,
            userContext.UserId,
            cancellationToken);

        if (!subcategoryResult.IsSuccessful)
        {
            return Result.Fail<Guid>(subcategoryResult.Error);
        }

        // Create goal
        var currency = Currency.FromCode(command.CurrencyCode);

        Result<AnnualGoal> result = AnnualGoal.Create(
            userContext.UserId,
            subcategoryResult.Value,
            new Money(command.Amount, currency),
            command.StartMonth,
            await GetSpentBeforeAsync(command, currency, cancellationToken),
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        // Check that the subcategory has no other goal in those months, whatever its currency
        List<AnnualGoal> goals = await dbContext
            .AnnualGoals
            .AsNoTracking()
            .Where(x => x.SubcategoryId == command.SubcategoryId && x.UserId == userContext.UserId)
            .ToListAsync(cancellationToken);

        if (goals.Exists(x => x.Overlaps(command.StartMonth, null)))
        {
            return Result.Fail<Guid>(AnnualGoalErrors.AlreadyExists);
        }

        dbContext.AnnualGoals.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }

    // What was already spent in the starting year no longer has to be set aside
    private async Task<Money> GetSpentBeforeAsync(
        CreateAnnualGoalCommand command,
        Currency currency,
        CancellationToken cancellationToken)
    {
        if (command.StartMonth.Year > dateTimeService.Today.Year)
        {
            return Money.Zero(currency);
        }

        decimal spent = await dbContext
            .GetPurchases(userContext.UserId, DateRange.OfYear(command.StartMonth.Year))
            .Where(x => x.SubcategoryId == command.SubcategoryId && x.Amount.Currency == currency)
            .SumAsync(x => x.Amount.Amount, cancellationToken);

        return new Money(spent, currency);
    }
}
```

`src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.Create;

internal sealed class CreateAnnualGoalValidator : AbstractValidator<CreateAnnualGoalCommand>
{
    public CreateAnnualGoalValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.StartMonth).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.Discard;

public sealed record DiscardAnnualGoalCommand(Guid Id) : ICommand;
```

`src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.Discard;

internal sealed class DiscardAnnualGoalHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<DiscardAnnualGoalCommand>
{
    public async Task<Result> Handle(
        DiscardAnnualGoalCommand command,
        CancellationToken cancellationToken)
    {
        // Get goal
        AnnualGoal? goal = await dbContext
            .AnnualGoals
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (goal is null)
        {
            return Result.Fail(AnnualGoalErrors.NotFound);
        }

        // Discard goal
        Result result = goal.Discard(dateTimeService.Today);

        if (!result.IsSuccessful)
        {
            return result;
        }

        // Really deleted: it never counted in a past month
        dbContext.AnnualGoals.Remove(goal);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.Discard;

internal sealed class DiscardAnnualGoalValidator : AbstractValidator<DiscardAnnualGoalCommand>
{
    public DiscardAnnualGoalValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
```

`src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.End;

public sealed record EndAnnualGoalCommand(Guid Id) : ICommand;
```

`src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.End;

internal sealed class EndAnnualGoalHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<EndAnnualGoalCommand>
{
    public async Task<Result> Handle(
        EndAnnualGoalCommand command,
        CancellationToken cancellationToken)
    {
        // Get goal
        AnnualGoal? goal = await dbContext
            .AnnualGoals
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (goal is null)
        {
            return Result.Fail(AnnualGoalErrors.NotFound);
        }

        // End goal
        Result result = goal.End(dateTimeService.Today, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.End;

internal sealed class EndAnnualGoalValidator : AbstractValidator<EndAnnualGoalCommand>
{
    public EndAnnualGoalValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
```

`src/Aurora.Coinly.Application/GlobalUsings.cs` (cambios):

```diff
@@ -5,6 +5,7 @@
 global using Aurora.Coinly.Application.Abstractions.Time;
 global using Aurora.Coinly.Application.Abstractions.Validations;
 global using Aurora.Coinly.Domain.Abstractions;
+global using Aurora.Coinly.Domain.AnnualGoals;
 global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
 global using Aurora.Coinly.Domain.Methods;
```

`src/Aurora.Coinly.Infrastructure/Configurations/AnnualGoalConfiguration.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.AnnualGoals;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class AnnualGoalConfiguration : IEntityTypeConfiguration<AnnualGoal>
{
    public void Configure(EntityTypeBuilder<AnnualGoal> builder)
    {
        builder.ConfigureRecurringAmount("annual_goals", "annual_goal_amounts", "AnnualGoalId");

        builder.OwnsOne(x => x.SpentBefore, y =>
        {
            y.Property(x => x.Amount)
                .HasColumnName("spent_before")
                .HasMoneyColumnType();

            y.Property(x => x.Currency)
                .HasConversion(x => x.Code, code => Currency.FromCode(code))
                .HasMaxLength(3);
        });

        builder.Navigation(x => x.SpentBefore).IsRequired();

        builder
            .HasOne(x => x.Subcategory)
            .WithMany()
            .HasForeignKey(x => x.SubcategoryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
```

`src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 ﻿using Aurora.Coinly.Application.Abstractions.Data;
+using Aurora.Coinly.Domain.AnnualGoals;
 using Aurora.Coinly.Domain.Budgets;
 using Aurora.Coinly.Domain.Categories;
 using Aurora.Coinly.Domain.Methods;
@@ -15,6 +16,7 @@
 {
     internal const string DEFAULT_SCHEMA = "coinly";
 
+    public DbSet<AnnualGoal> AnnualGoals { get; set; } = null!;
     public DbSet<Budget> Budgets { get; set; } = null!;
     public DbSet<Category> Categories { get; set; } = null!;
     public DbSet<Subcategory> Subcategories { get; set; } = null!;
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 731 tests, 0 fallos

- [x] Commit: `Create, change, end and discard an annual goal` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs
git add src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountCommand.cs
git add src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountHandler.cs
git add src/Aurora.Coinly.Application/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountValidator.cs
git add src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalCommand.cs
git add src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalHandler.cs
git add src/Aurora.Coinly.Application/AnnualGoals/Create/CreateAnnualGoalValidator.cs
git add src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalCommand.cs
git add src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalHandler.cs
git add src/Aurora.Coinly.Application/AnnualGoals/Discard/DiscardAnnualGoalValidator.cs
git add src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalCommand.cs
git add src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalHandler.cs
git add src/Aurora.Coinly.Application/AnnualGoals/End/EndAnnualGoalValidator.cs
git add src/Aurora.Coinly.Application/GlobalUsings.cs
git add src/Aurora.Coinly.Infrastructure/Configurations/AnnualGoalConfiguration.cs
git add src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs
git add test/Aurora.Coinly.Application.UnitTests/AnnualGoals/AnnualGoalCommandData.cs
git add test/Aurora.Coinly.Application.UnitTests/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/AnnualGoals/ChangeAmount/ChangeAnnualGoalAmountValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Create/CreateAnnualGoalHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Create/CreateAnnualGoalValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/AnnualGoals/Discard/DiscardAnnualGoalHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/AnnualGoals/End/EndAnnualGoalHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Create, change, end and discard an annual goal"
```

### Tarea 16: terminar la meta y separar el gasto ocasional

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Budgets/MonthlySpending.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/Archive/ArchiveCategoryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/ArchiveSubcategory/ArchiveSubcategoryHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryHandler.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Budgets/GetList/GetBudgetListHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Budgets/MonthlySpendingTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/Archive/ArchiveCategoryHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/ArchiveSubcategory/ArchiveSubcategoryHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Categories/UpdateSubcategory/UpdateSubcategoryHandlerTests.cs`

COI-22.3 y COI-22.4. `MonthlySpending` recibe ahora qué subcategorías tienen meta ese mes: lo que estaba vigente manda sobre el tipo actual.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Budgets/GetList/GetBudgetListHandlerTests.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 using Aurora.Coinly.Application.Budgets.GetList;
+using Aurora.Coinly.Application.UnitTests.AnnualGoals;
 using Aurora.Coinly.Application.UnitTests.Categories;
 using Aurora.Coinly.Application.UnitTests.Transactions;
 
@@ -13,6 +14,7 @@
     public GetBudgetListHandlerTests()
     {
         _userContext.UserId.Returns(BudgetCommandData.UserId);
+        _dbContext.Seed(c => c.AnnualGoals);
         _dbContext.Seed(c => c.Budgets);
         _dbContext.Seed(c => c.Subcategories);
         _dbContext.Seed(c => c.Transactions);
@@ -140,6 +142,26 @@
             new UnbudgetedSpendingResponse(category.Id, "Víveres", unbudgeted.Id, "Tiendas", "USD", 15m));
     }
 
+    [Fact]
+    public async Task Should_LeaveOutOccasionalSpending_When_SubcategoryHasAGoalThatMonth()
+    {
+        // Arrange: the goal was in force until March, and now the subcategory is variable
+        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(BudgetCommandData.UserId);
+        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
+        goal.End(BudgetCommandData.Today, BudgetCommandData.UtcNow);
+        subcategory.Category.UpdateSubcategory(subcategory.Id, subcategory.Name, BudgetType.Variable, BudgetCommandData.UtcNow);
+        _dbContext.Seed(c => c.AnnualGoals, goal);
+        _dbContext.Seed(c => c.Subcategories, subcategory);
+        _dbContext.Seed(
+            c => c.Transactions,
+            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 2), 900m),
+            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 4, 2), 50m));
+
+        // Act & Assert
+        (await GetMonth(3)).Unbudgeted.Should().BeEmpty();
+        (await GetMonth(4)).Unbudgeted.Single().Amount.Should().Be(50m);
+    }
+
     [Fact]
     public async Task Should_FollowTheSubcategory_When_ItMovesToOtherCategory()
     {
```

`test/Aurora.Coinly.Application.UnitTests/Budgets/MonthlySpendingTests.cs` (cambios):

```diff
@@ -12,7 +12,7 @@
         SubcategorySpending spent = GetSpending(budget.Subcategory, Currency.Usd);
 
         // Act
-        var result = MonthlySpending.Allocate([budget], [spent]);
+        var result = MonthlySpending.Allocate([budget], [], [spent]);
 
         // Assert
         result.GetSpent(budget).Should().Be(spent.Amount);
@@ -28,7 +28,7 @@
         SubcategorySpending spent = GetSpending(budget.Subcategory, Currency.Eur);
 
         // Act
-        var result = MonthlySpending.Allocate([budget], [spent]);
+        var result = MonthlySpending.Allocate([budget], [], [spent]);
 
         // Assert
         result.GetSpent(budget).Should().Be(0m);
@@ -43,13 +43,27 @@
         SubcategorySpending spent = GetSpending(budget.Subcategory, Currency.Usd) with { BudgetType = BudgetType.Occasional };
 
         // Act
-        var result = MonthlySpending.Allocate([budget], [spent]);
+        var result = MonthlySpending.Allocate([budget], [], [spent]);
 
         // Assert
         result.GetSpent(budget).Should().Be(spent.Amount);
         result.Occasional.Should().BeEmpty();
     }
 
+    [Fact]
+    public void Should_StayAsOccasional_When_SubcategoryHadAGoalThatMonth()
+    {
+        // Arrange: it is variable now
+        SubcategorySpending spent = GetSpending(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId), Currency.Usd);
+
+        // Act
+        var result = MonthlySpending.Allocate([], [spent.SubcategoryId], [spent]);
+
+        // Assert
+        result.Occasional.Should().Equal(spent);
+        result.Unbudgeted.Should().BeEmpty();
+    }
+
     [Fact]
     public void Should_DependOnTheCurrentType_When_ThereIsNoBudget()
     {
@@ -60,7 +74,7 @@
             Currency.Usd);
 
         // Act
-        var result = MonthlySpending.Allocate([], [variable, occasional]);
+        var result = MonthlySpending.Allocate([], [], [variable, occasional]);
 
         // Assert
         result.Unbudgeted.Should().Equal(variable);
@@ -75,7 +89,7 @@
         Budget duplicate = BudgetCommandData.GetBudget(budget.Subcategory);
 
         // Act
-        var result = MonthlySpending.Allocate([budget, duplicate], [GetSpending(budget.Subcategory, Currency.Usd)]);
+        var result = MonthlySpending.Allocate([budget, duplicate], [], [GetSpending(budget.Subcategory, Currency.Usd)]);
 
         // Assert
         (result.GetSpent(budget) + result.GetSpent(duplicate)).Should().Be(25m);
```

`test/Aurora.Coinly.Application.UnitTests/Categories/Archive/ArchiveCategoryHandlerTests.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 using Aurora.Coinly.Application.Categories.Archive;
+using Aurora.Coinly.Application.UnitTests.AnnualGoals;
 using Aurora.Coinly.Application.UnitTests.Budgets;
 
 namespace Aurora.Coinly.Application.UnitTests.Categories.Archive;
@@ -15,6 +16,7 @@
         _userContext.UserId.Returns(CategoryCommandData.UserId);
         _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
         _dateTimeService.Today.Returns(BudgetCommandData.Today);
+        _dbContext.Seed(c => c.AnnualGoals);
         _dbContext.Seed(c => c.Budgets);
         _handler = new ArchiveCategoryHandler(_dbContext, _userContext, _dateTimeService);
     }
@@ -58,6 +60,23 @@
         _dbContext.Budgets.Received(1).Remove(future);
     }
 
+    [Fact]
+    public async Task Should_EndItsGoalsThisMonth_When_CategoryIsActive()
+    {
+        // Arrange
+        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(CategoryCommandData.UserId);
+        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
+        _dbContext.Seed(c => c.Categories, subcategory.Category);
+        _dbContext.Seed(c => c.AnnualGoals, goal);
+
+        // Act
+        Result result = await _handler.Handle(new ArchiveCategoryCommand(subcategory.CategoryId), CancellationToken.None);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        goal.LastMonth.Should().Be(AnnualGoalCommandData.Month(3));
+    }
+
     [Fact]
     public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
     {
```

`test/Aurora.Coinly.Application.UnitTests/Categories/ArchiveSubcategory/ArchiveSubcategoryHandlerTests.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 using Aurora.Coinly.Application.Categories.ArchiveSubcategory;
+using Aurora.Coinly.Application.UnitTests.AnnualGoals;
 using Aurora.Coinly.Application.UnitTests.Budgets;
 
 namespace Aurora.Coinly.Application.UnitTests.Categories.ArchiveSubcategory;
@@ -15,6 +16,8 @@
         _userContext.UserId.Returns(CategoryCommandData.UserId);
         _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
         _dateTimeService.Today.Returns(BudgetCommandData.Today);
+        _dbContext.Seed(c => c.AnnualGoals);
+        _dbContext.Seed(c => c.Budgets);
         _handler = new ArchiveSubcategoryHandler(_dbContext, _userContext, _dateTimeService);
     }
 
@@ -40,6 +43,23 @@
         await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
     }
 
+    [Fact]
+    public async Task Should_EndItsGoalThisMonth_When_SubcategoryIsActive()
+    {
+        // Arrange
+        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(CategoryCommandData.UserId);
+        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
+        _dbContext.Seed(c => c.Categories, subcategory.Category);
+        _dbContext.Seed(c => c.AnnualGoals, goal);
+
+        // Act
+        Result result = await Archive(subcategory);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        goal.LastMonth.Should().Be(AnnualGoalCommandData.Month(3));
+    }
+
     [Fact]
     public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
     {
```

`test/Aurora.Coinly.Application.UnitTests/Categories/UpdateSubcategory/UpdateSubcategoryHandlerTests.cs` (cambios):

```diff
@@ -1,4 +1,5 @@
 using Aurora.Coinly.Application.Categories.UpdateSubcategory;
+using Aurora.Coinly.Application.UnitTests.AnnualGoals;
 using Aurora.Coinly.Application.UnitTests.Budgets;
 
 namespace Aurora.Coinly.Application.UnitTests.Categories.UpdateSubcategory;
@@ -15,6 +16,7 @@
         _userContext.UserId.Returns(CategoryCommandData.UserId);
         _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
         _dateTimeService.Today.Returns(BudgetCommandData.Today);
+        _dbContext.Seed(c => c.AnnualGoals);
         _dbContext.Seed(c => c.Budgets);
         _handler = new UpdateSubcategoryHandler(_dbContext, _userContext, _dateTimeService);
     }
@@ -83,6 +85,24 @@
         _dbContext.Budgets.DidNotReceive().Remove(Arg.Any<Budget>());
     }
 
+    [Theory]
+    [InlineData(BudgetType.Fixed, 2)]
+    [InlineData(BudgetType.Occasional, null)]
+    public async Task Should_EndItsGoalInThePreviousMonth_When_ItIsNoLongerOccasional(BudgetType budgetType, int? lastMonth)
+    {
+        // Arrange
+        Subcategory subcategory = SeedSubcategory(CategoryCommandData.UserId, BudgetType.Occasional);
+        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
+        _dbContext.Seed(c => c.AnnualGoals, goal);
+
+        // Act
+        Result result = await Update(subcategory, subcategory.Name, budgetType);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        goal.LastMonth.Should().Be(lastMonth is null ? null : AnnualGoalCommandData.Month(lastMonth.Value));
+    }
+
     [Fact]
     public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
     {
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS1501`

- [x] Implementar

`src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs` (cambios):

```diff
@@ -20,13 +20,21 @@
             .InForceIn(month)
             .ToListAsync(cancellationToken);
 
+        List<Guid> subcategoriesWithGoal = await dbContext
+            .AnnualGoals
+            .AsNoTracking()
+            .Where(x => x.UserId == userContext.UserId)
+            .InForceIn(month)
+            .Select(x => x.SubcategoryId)
+            .ToListAsync(cancellationToken);
+
         // Get what was spent
         List<SubcategorySpending> spending = await dbContext.GetSpendingAsync(
             userContext.UserId,
             month,
             cancellationToken);
 
-        var monthlySpending = MonthlySpending.Allocate(budgets, spending);
+        var monthlySpending = MonthlySpending.Allocate(budgets, subcategoriesWithGoal, spending);
 
         return new MonthlyBudgetsResponse(
             month.Start,
```

`src/Aurora.Coinly.Application/Budgets/MonthlySpending.cs` (cambios):

```diff
@@ -16,10 +16,11 @@
 
     internal decimal GetSpent(Budget budget) => _amountsByBudget.GetValueOrDefault(budget.Id);
 
-    // The budgets are the ones in force that month. They go before the current type of the subcategory,
+    // The budgets and goals are the ones in force that month. They go before the current type of the subcategory,
     // so changing it doesn't move what was spent in past months
     internal static MonthlySpending Allocate(
         IReadOnlyCollection<Budget> budgets,
+        IReadOnlyCollection<Guid> subcategoriesWithGoal,
         IEnumerable<SubcategorySpending> spending)
     {
         ILookup<Guid, Budget> budgetsBySubcategory = budgets.ToLookup(x => x.SubcategoryId);
@@ -35,7 +36,8 @@
             {
                 result._amountsByBudget[budget.Id] = result.GetSpent(budget) + spent.Amount;
             }
-            else if (!candidates.Any() && spent.BudgetType is BudgetType.Occasional)
+            else if (!candidates.Any() &&
+                (subcategoriesWithGoal.Contains(spent.SubcategoryId) || spent.BudgetType is BudgetType.Occasional))
             {
                 result._occasional.Add(spent);
             }
```

`src/Aurora.Coinly.Application/Categories/Archive/ArchiveCategoryHandler.cs` (cambios):

```diff
@@ -27,13 +27,19 @@
             return Result.Fail(result.Error);
         }
 
-        // Its subcategories no longer admit budgets: this month is the last one
+        // Its subcategories no longer admit budgets or goals: this month is the last one
         await dbContext.Budgets.EndAsync(
             x => x.UserId == userContext.UserId && x.Subcategory.CategoryId == command.Id,
             dateTimeService.Today,
             dateTimeService.UtcNow,
             cancellationToken);
 
+        await dbContext.AnnualGoals.EndAsync(
+            x => x.UserId == userContext.UserId && x.Subcategory.CategoryId == command.Id,
+            dateTimeService.Today,
+            dateTimeService.UtcNow,
+            cancellationToken);
+
         await dbContext.SaveChangesAsync(cancellationToken);
 
         return Result.Ok();
```

`src/Aurora.Coinly.Application/Categories/ArchiveSubcategory/ArchiveSubcategoryHandler.cs` (cambios):

```diff
@@ -28,13 +28,19 @@
             return Result.Fail(result.Error);
         }
 
-        // It no longer admits budgets: this month is the last one
+        // It no longer admits budgets or goals: this month is the last one
         await dbContext.Budgets.EndAsync(
             x => x.UserId == userContext.UserId && x.SubcategoryId == command.SubcategoryId,
             dateTimeService.Today,
             dateTimeService.UtcNow,
             cancellationToken);
 
+        await dbContext.AnnualGoals.EndAsync(
+            x => x.UserId == userContext.UserId && x.SubcategoryId == command.SubcategoryId,
+            dateTimeService.Today,
+            dateTimeService.UtcNow,
+            cancellationToken);
+
         await dbContext.SaveChangesAsync(cancellationToken);
 
         return Result.Ok();
```

`src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryHandler.cs` (cambios):

```diff
@@ -47,6 +47,16 @@
                 cancellationToken);
         }
 
+        // And the other way around
+        if (command.BudgetType is not BudgetType.Occasional && previousBudgetType is BudgetType.Occasional)
+        {
+            await dbContext.AnnualGoals.EndAsync(
+                x => x.UserId == userContext.UserId && x.SubcategoryId == command.SubcategoryId,
+                dateTimeService.Today.AddMonths(-1),
+                dateTimeService.UtcNow,
+                cancellationToken);
+        }
+
         await dbContext.SaveChangesAsync(cancellationToken);
 
         return Result.Ok();
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 737 tests, 0 fallos

- [x] Commit: `End the goal and keep its spending apart when its subcategory changes` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs
git add src/Aurora.Coinly.Application/Budgets/MonthlySpending.cs
git add src/Aurora.Coinly.Application/Categories/Archive/ArchiveCategoryHandler.cs
git add src/Aurora.Coinly.Application/Categories/ArchiveSubcategory/ArchiveSubcategoryHandler.cs
git add src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryHandler.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/GetList/GetBudgetListHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Budgets/MonthlySpendingTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/Archive/ArchiveCategoryHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/ArchiveSubcategory/ArchiveSubcategoryHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Categories/UpdateSubcategory/UpdateSubcategoryHandlerTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "End the goal and keep its spending apart when its subcategory changes"
```

### Tarea 17: ver las metas de un año

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/AnnualGoalExtensions.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/GetById/AnnualGoalResponse.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdHandler.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdQuery.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdValidator.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/GetList/AnnualGoalSummaryResponse.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListHandler.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListQuery.cs`
- Crear: `src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListValidator.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetById/GetAnnualGoalByIdHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetById/GetAnnualGoalByIdValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetList/GetAnnualGoalListHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetList/GetAnnualGoalListValidatorTests.cs`

COI-22.1 y COI-22.2. Lo gastado va desde enero hasta el último mes de la meta, o hasta diciembre.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetById/GetAnnualGoalByIdHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.GetById;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.GetById;

public sealed class GetAnnualGoalByIdHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetAnnualGoalByIdHandler _handler;

    public GetAnnualGoalByIdHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dbContext.Seed(c => c.Transactions);
        _handler = new GetAnnualGoalByIdHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnThePurchasesThatAddUpToWhatWasSpent()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
        goal.ChangeAmount(1800m, AnnualGoalCommandData.Month(7), AnnualGoalCommandData.Today, AnnualGoalCommandData.UtcNow);
        Transaction trip = TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 900m);
        Transaction hotel = TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 1, 5), 100m);
        _dbContext.Seed(c => c.AnnualGoals, goal);
        _dbContext.Seed(
            c => c.Transactions,
            trip,
            hotel,
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 9m, "EUR"),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2027, 1, 1), 9m));

        // Act
        Result<AnnualGoalResponse> result = await GetGoal(goal, 2026);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        AnnualGoalResponse response = result.Value;
        response.Year.Should().Be(2026);
        response.Category.SubcategoryName.Should().Be("Viajes");
        (response.Goal, response.Spent, response.Remaining).Should().Be((1800m, 1000m, 800m));
        response.Contributions.Select(x => x.Amount).Distinct().Should().Equal(100m, 200m);
        response.Amounts.Should().Equal(
            new AnnualGoalAmountResponse(AnnualGoalCommandData.Month(1), 1200m),
            new AnnualGoalAmountResponse(AnnualGoalCommandData.Month(7), 1800m));
        response.Purchases.Select(x => x.TransactionId).Should().Equal(hotel.Id, trip.Id);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItIsNotInForceThatYear()
    {
        // Arrange
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId));
        _dbContext.Seed(c => c.AnnualGoals, goal);

        // Act & Assert
        (await GetGoal(goal, 2025)).Error.Should().Be(AnnualGoalErrors.NotFound);
        (await GetGoal(goal, 2027)).IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_GoalBelongsToOtherUser()
    {
        // Arrange
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.OtherUserId));
        _dbContext.Seed(c => c.AnnualGoals, goal);

        // Act
        Result<AnnualGoalResponse> result = await GetGoal(goal, 2026);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(AnnualGoalErrors.NotFound);
    }

    private Task<Result<AnnualGoalResponse>> GetGoal(AnnualGoal goal, int year) =>
        _handler.Handle(new GetAnnualGoalByIdQuery(goal.Id, year), CancellationToken.None);
}
```

`test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetById/GetAnnualGoalByIdValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.GetById;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.GetById;

public sealed class GetAnnualGoalByIdValidatorTests
{
    private readonly GetAnnualGoalByIdValidator _validator;

    public GetAnnualGoalByIdValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _validator = new GetAnnualGoalByIdValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(new GetAnnualGoalByIdQuery(Guid.NewGuid(), 2026), true);
        AssertValidity(new GetAnnualGoalByIdQuery(Guid.Empty, 2026), false);
        AssertValidity(new GetAnnualGoalByIdQuery(Guid.NewGuid(), 2032), false);
    }

    private void AssertValidity(GetAnnualGoalByIdQuery query, bool isValid) =>
        _validator.Validate(query).IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetList/GetAnnualGoalListHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.GetList;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.GetList;

public sealed class GetAnnualGoalListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetAnnualGoalListHandler _handler;

    public GetAnnualGoalListHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dbContext.Seed(c => c.Transactions);
        _handler = new GetAnnualGoalListHandler(_dbContext, _userContext);
    }

    [Theory]
    [InlineData(900, 300)]
    [InlineData(1500, -300)]
    public async Task Should_ReturnSpentAndRemaining_When_ThereArePurchases(int spent, int remaining)
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
        _dbContext.Seed(c => c.AnnualGoals, goal);
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), spent),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 9m, "EUR"),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2025, 12, 31), 9m));

        // Act
        AnnualGoalSummaryResponse response = (await GetYear(2026)).Should().ContainSingle().Which;

        // Assert: buying doesn't change the contributions
        response.AnnualGoalId.Should().Be(goal.Id);
        response.CategoryName.Should().Be("Ocio");
        response.SubcategoryName.Should().Be("Viajes");
        (response.Goal, response.Spent, response.Remaining).Should().Be((1200m, spent, remaining));
        response.Contributions.Should().HaveCount(12).And.OnlyContain(x => x.Amount == 100m);
    }

    [Fact]
    public async Task Should_CountUntilItsLastMonth_When_ItHasEnded()
    {
        // Arrange: it starts in February and ends in March
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory, startMonth: AnnualGoalCommandData.Month(2));
        goal.End(AnnualGoalCommandData.Today, AnnualGoalCommandData.UtcNow);
        _dbContext.Seed(c => c.AnnualGoals, goal);
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 1, 5), 10m),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 31), 20m),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 4, 1), 40m));

        // Act
        AnnualGoalSummaryResponse response = (await GetYear(2026)).Single();

        // Assert
        response.Spent.Should().Be(30m);
        response.Contributions.Select(x => x.Month).Should().Equal(
            AnnualGoalCommandData.Month(2),
            AnnualGoalCommandData.Month(3));
        (await GetYear(2027)).Should().BeEmpty();
    }

    [Fact]
    public async Task Should_ExcludeGoalsOfOtherUsersAndOtherYears()
    {
        // Arrange
        _dbContext.Seed(
            c => c.AnnualGoals,
            AnnualGoalCommandData.GetAnnualGoal(AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.OtherUserId)),
            AnnualGoalCommandData.GetAnnualGoal(
                AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId),
                startMonth: AnnualGoalCommandData.Month(1, 2027)));

        // Act & Assert
        (await GetYear(2026)).Should().BeEmpty();
        (await GetYear(2027)).Should().ContainSingle();
    }

    private async Task<IReadOnlyCollection<AnnualGoalSummaryResponse>> GetYear(int year) =>
        (await _handler.Handle(new GetAnnualGoalListQuery(year), CancellationToken.None)).Value;
}
```

`test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetList/GetAnnualGoalListValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.GetList;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.GetList;

public sealed class GetAnnualGoalListValidatorTests
{
    private readonly GetAnnualGoalListValidator _validator;

    public GetAnnualGoalListValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _validator = new GetAnnualGoalListValidator(dateTimeService);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid) =>
        _validator.Validate(new GetAnnualGoalListQuery(year)).IsValid.Should().Be(isValid);
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Application/AnnualGoals/AnnualGoalExtensions.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals;

internal static class AnnualGoalExtensions
{
    // What was spent in a year counts from January, even before the goal existed, until its last month
    internal static DateRange GetSpendingRange(this AnnualGoal goal, int year)
    {
        var range = DateRange.OfYear(year);

        return goal.LastMonth?.Year == year
            ? DateRange.Create(range.Start, DateRange.OfMonth(goal.LastMonth.Value).End).Value
            : range;
    }

    // One per month in force
    internal static IEnumerable<(DateOnly Month, decimal Amount)> GetContributions(this AnnualGoal goal, int year) =>
        Enumerable.Range(1, 12)
            .Select(x => new DateOnly(year, x, 1))
            .Select(x => (Month: x, Contribution: goal.GetContribution(x)))
            .Where(x => x.Contribution is not null)
            .Select(x => (x.Month, x.Contribution!.Amount));
}
```

`src/Aurora.Coinly.Application/AnnualGoals/GetById/AnnualGoalResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.GetById;

// Remaining is negative when more than the goal was spent
public sealed record AnnualGoalResponse(
    Guid AnnualGoalId,
    int Year,
    AnnualGoalCategoryResponse Category,
    string Currency,
    decimal Goal,
    decimal Spent,
    decimal Remaining,
    DateOnly StartMonth,
    DateOnly? LastMonth,
    IReadOnlyCollection<AnnualGoalContributionResponse> Contributions,
    IReadOnlyCollection<AnnualGoalAmountResponse> Amounts,
    IReadOnlyCollection<AnnualGoalPurchaseResponse> Purchases);

public sealed record AnnualGoalCategoryResponse(
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    string Icon,
    string Color);

public sealed record AnnualGoalContributionResponse(
    DateOnly Month,
    decimal Amount);

public sealed record AnnualGoalAmountResponse(
    DateOnly FromMonth,
    decimal Amount);

public sealed record AnnualGoalPurchaseResponse(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    decimal Amount,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionStatus Status);
```

`src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdHandler.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets;

namespace Aurora.Coinly.Application.AnnualGoals.GetById;

internal sealed class GetAnnualGoalByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetAnnualGoalByIdQuery, AnnualGoalResponse>
{
    public async Task<Result<AnnualGoalResponse>> Handle(
        GetAnnualGoalByIdQuery query,
        CancellationToken cancellationToken)
    {
        // Get goal
        AnnualGoal? goal = await dbContext
            .AnnualGoals
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        // In a year without the goal there is nothing to show
        Money? amount = goal?.GetGoal(query.Year);

        if (goal is null || amount is null)
        {
            return Result.Fail<AnnualGoalResponse>(AnnualGoalErrors.NotFound);
        }

        // Get the purchases that add up to what was spent
        List<AnnualGoalPurchaseResponse> purchases = await dbContext
            .GetPurchases(userContext.UserId, goal.GetSpendingRange(query.Year))
            .Where(x => x.SubcategoryId == goal.SubcategoryId && x.Amount.Currency == goal.Currency)
            .OrderBy(x => x.TransactionDate)
            .ThenBy(x => x.CreatedOnUtc)
            .Select(x => new AnnualGoalPurchaseResponse(
                x.Id,
                x.TransactionDate,
                x.Description,
                x.Amount.Amount,
                x.Status))
            .ToListAsync(cancellationToken);

        decimal spent = purchases.Sum(x => x.Amount);
        Category category = goal.Subcategory.Category;

        return new AnnualGoalResponse(
            goal.Id,
            query.Year,
            new AnnualGoalCategoryResponse(
                category.Id,
                category.Name,
                goal.SubcategoryId,
                goal.Subcategory.Name,
                category.Icon,
                category.Color),
            goal.Currency.Code,
            amount.Amount,
            spent,
            amount.Amount - spent,
            goal.StartMonth,
            goal.LastMonth,
            [.. goal.GetContributions(query.Year).Select(x => new AnnualGoalContributionResponse(x.Month, x.Amount))],
            [.. goal.Amounts
                .OrderBy(x => x.FromMonth)
                .Select(x => new AnnualGoalAmountResponse(x.FromMonth, x.Amount.Amount))],
            purchases);
    }
}
```

`src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdQuery.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.GetById;

public sealed record GetAnnualGoalByIdQuery(Guid Id, int Year) : IQuery<AnnualGoalResponse>;
```

`src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.GetById;

internal sealed class GetAnnualGoalByIdValidator : AbstractValidator<GetAnnualGoalByIdQuery>
{
    public GetAnnualGoalByIdValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Year).MustBeNearbyYear(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/AnnualGoals/GetList/AnnualGoalSummaryResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.GetList;

// Remaining is negative when more than the goal was spent
public sealed record AnnualGoalSummaryResponse(
    Guid AnnualGoalId,
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    string Currency,
    decimal Goal,
    decimal Spent,
    decimal Remaining,
    DateOnly StartMonth,
    DateOnly? LastMonth,
    IReadOnlyCollection<AnnualGoalSummaryContributionResponse> Contributions);

public sealed record AnnualGoalSummaryContributionResponse(
    DateOnly Month,
    decimal Amount);
```

`src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListHandler.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets;

namespace Aurora.Coinly.Application.AnnualGoals.GetList;

internal sealed class GetAnnualGoalListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetAnnualGoalListQuery, IReadOnlyCollection<AnnualGoalSummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<AnnualGoalSummaryResponse>>> Handle(
        GetAnnualGoalListQuery query,
        CancellationToken cancellationToken)
    {
        var year = DateRange.OfYear(query.Year);

        // Get the goals in force in some month of the year
        List<AnnualGoal> goals = await dbContext
            .AnnualGoals
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(year)
            .ToListAsync(cancellationToken);

        // Get what was spent
        List<SubcategorySpending> spending = await dbContext.GetSpendingAsync(
            userContext.UserId,
            year,
            cancellationToken);

        List<AnnualGoalSummaryResponse> response =
            [.. goals
                .Select(x => MapGoal(x, query.Year, spending))
                .OrderBy(x => x.CategoryName)
                .ThenBy(x => x.SubcategoryName)
                .ThenBy(x => x.StartMonth)];

        return response;
    }

    private static AnnualGoalSummaryResponse MapGoal(
        AnnualGoal goal,
        int year,
        List<SubcategorySpending> spending)
    {
        decimal amount = goal.GetGoal(year)!.Amount;
        int lastMonth = goal.GetSpendingRange(year).End.Month;

        decimal spent = spending
            .Where(x => x.SubcategoryId == goal.SubcategoryId && x.Currency == goal.Currency && x.Month <= lastMonth)
            .Sum(x => x.Amount);

        return new AnnualGoalSummaryResponse(
            goal.Id,
            goal.Subcategory.CategoryId,
            goal.Subcategory.Category.Name,
            goal.SubcategoryId,
            goal.Subcategory.Name,
            goal.Currency.Code,
            amount,
            spent,
            amount - spent,
            goal.StartMonth,
            goal.LastMonth,
            [.. goal.GetContributions(year).Select(x => new AnnualGoalSummaryContributionResponse(x.Month, x.Amount))]);
    }
}
```

`src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListQuery.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.GetList;

public sealed record GetAnnualGoalListQuery(int Year) : IQuery<IReadOnlyCollection<AnnualGoalSummaryResponse>>;
```

`src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.AnnualGoals.GetList;

internal sealed class GetAnnualGoalListValidator : AbstractValidator<GetAnnualGoalListQuery>
{
    public GetAnnualGoalListValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Year).MustBeNearbyYear(dateTimeService);
    }
}
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 750 tests, 0 fallos

- [x] Commit: `Show the annual goals with what was spent and their contributions` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/AnnualGoals/AnnualGoalExtensions.cs
git add src/Aurora.Coinly.Application/AnnualGoals/GetById/AnnualGoalResponse.cs
git add src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdHandler.cs
git add src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdQuery.cs
git add src/Aurora.Coinly.Application/AnnualGoals/GetById/GetAnnualGoalByIdValidator.cs
git add src/Aurora.Coinly.Application/AnnualGoals/GetList/AnnualGoalSummaryResponse.cs
git add src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListHandler.cs
git add src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListQuery.cs
git add src/Aurora.Coinly.Application/AnnualGoals/GetList/GetAnnualGoalListValidator.cs
git add test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetById/GetAnnualGoalByIdHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetById/GetAnnualGoalByIdValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetList/GetAnnualGoalListHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/AnnualGoals/GetList/GetAnnualGoalListValidatorTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Show the annual goals with what was spent and their contributions"
```

### Tarea 18: endpoints de metas

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`
- Crear: `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/ChangeAnnualGoalAmount.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/CreateAnnualGoal.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/DiscardAnnualGoal.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/EndAnnualGoal.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/GetAnnualGoalById.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/AnnualGoals/GetAnnualGoals.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/EndpointTags.cs`

COI-22. Sin tests propios, como en la tarea 13.

- [x] Implementar

`src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (cambios):

```diff
@@ -9,6 +9,8 @@
 @methodId = <id de un método de pago>
 @transactionId = <id de una transacción>
 @budgetId = <id de un presupuesto>
+@annualGoalId = <id de una meta anual>
+@occasionalSubcategoryId = <id de una subcategoría ocasional>
 
 ### Login
 POST {{host}}/auth/login
@@ -467,6 +469,44 @@
 DELETE {{host}}/budgets/{{budgetId}}
 Authorization: Bearer {{token}}
 
+### Create an annual goal for an occasional subcategory
+POST {{host}}/annualgoals
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "subcategoryId": "{{occasionalSubcategoryId}}",
+  "currencyCode": "USD",
+  "amount": 1200.00,
+  "startMonth": "2026-12-01"
+}
+
+### Annual goals of a year, with the contribution of each month
+GET {{host}}/annualgoals?year=2026
+Authorization: Bearer {{token}}
+
+### An annual goal of a year, with its purchases
+GET {{host}}/annualgoals/{{annualGoalId}}?year=2026
+Authorization: Bearer {{token}}
+
+### Change an annual goal from a month on
+PUT {{host}}/annualgoals/{{annualGoalId}}/amount
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "amount": 1800.00,
+  "fromMonth": "2027-07-01"
+}
+
+### End an annual goal (this month is the last one)
+PUT {{host}}/annualgoals/{{annualGoalId}}/end
+Authorization: Bearer {{token}}
+
+### Delete an annual goal (only if it didn't count in a past month)
+DELETE {{host}}/annualgoals/{{annualGoalId}}
+Authorization: Bearer {{token}}
+
 ### Dashboard
 GET {{host}}/dashboard
 Authorization: Bearer {{token}}
```

`src/Aurora.Coinly.Api/Endpoints/AnnualGoals/ChangeAnnualGoalAmount.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class ChangeAnnualGoalAmount : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "annualgoals/{id}/amount",
            async (
                Guid id,
                [FromBody] ChangeAnnualGoalAmountRequest request,
                ICommandHandler<ChangeAnnualGoalAmountCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ChangeAnnualGoalAmountCommand(id, request.Amount, request.FromMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ChangeAnnualGoalAmount")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record ChangeAnnualGoalAmountRequest(
        decimal Amount,
        DateOnly FromMonth);
}
```

`src/Aurora.Coinly.Api/Endpoints/AnnualGoals/CreateAnnualGoal.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.Create;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class CreateAnnualGoal : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "annualgoals",
            async (
                [FromBody] CreateAnnualGoalRequest request,
                ICommandHandler<CreateAnnualGoalCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateAnnualGoalCommand(
                    request.SubcategoryId,
                    request.CurrencyCode,
                    request.Amount,
                    request.StartMonth);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateAnnualGoal")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateAnnualGoalRequest(
        Guid SubcategoryId,
        string CurrencyCode,
        decimal Amount,
        DateOnly StartMonth);
}
```

`src/Aurora.Coinly.Api/Endpoints/AnnualGoals/DiscardAnnualGoal.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.Discard;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class DiscardAnnualGoal : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "annualgoals/{id}",
            async (
                Guid id,
                ICommandHandler<DiscardAnnualGoalCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new DiscardAnnualGoalCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("DiscardAnnualGoal")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/AnnualGoals/EndAnnualGoal.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.End;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class EndAnnualGoal : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "annualgoals/{id}/end",
            async (
                Guid id,
                ICommandHandler<EndAnnualGoalCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new EndAnnualGoalCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("EndAnnualGoal")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/AnnualGoals/GetAnnualGoalById.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.GetById;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class GetAnnualGoalById : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "annualgoals/{id}",
            async (
                Guid id,
                [FromQuery(Name = "year")] int year,
                IQueryHandler<GetAnnualGoalByIdQuery, AnnualGoalResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetAnnualGoalByIdQuery(id, year);

                Result<AnnualGoalResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetAnnualGoalById")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces<AnnualGoalResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/AnnualGoals/GetAnnualGoals.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.AnnualGoals.GetList;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class GetAnnualGoals : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "annualgoals",
            async (
                [FromQuery(Name = "year")] int year,
                IQueryHandler<GetAnnualGoalListQuery, IReadOnlyCollection<AnnualGoalSummaryResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetAnnualGoalListQuery(year);

                Result<IReadOnlyCollection<AnnualGoalSummaryResponse>> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetAnnualGoals")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces<IReadOnlyCollection<AnnualGoalSummaryResponse>>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/EndpointTags.cs` (cambios):

```diff
@@ -2,6 +2,7 @@
 
 internal static class EndpointTags
 {
+    internal const string AnnualGoals = "AnnualGoals";
     internal const string Authentication = "Authentication";
     internal const string Budgets = "Budgets";
     internal const string Categories = "Categories";
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 750 tests, 0 fallos

- [x] Commit: `Expose the annual goal endpoints` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Api/Aurora.Coinly.Api.http
git add src/Aurora.Coinly.Api/Endpoints/AnnualGoals/ChangeAnnualGoalAmount.cs
git add src/Aurora.Coinly.Api/Endpoints/AnnualGoals/CreateAnnualGoal.cs
git add src/Aurora.Coinly.Api/Endpoints/AnnualGoals/DiscardAnnualGoal.cs
git add src/Aurora.Coinly.Api/Endpoints/AnnualGoals/EndAnnualGoal.cs
git add src/Aurora.Coinly.Api/Endpoints/AnnualGoals/GetAnnualGoalById.cs
git add src/Aurora.Coinly.Api/Endpoints/AnnualGoals/GetAnnualGoals.cs
git add src/Aurora.Coinly.Api/Endpoints/EndpointTags.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Expose the annual goal endpoints"
```

### Tarea 19: `SavingsContribution`

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Domain/SavingsContributions/SavingsContribution.cs`
- Crear: `src/Aurora.Coinly.Domain/SavingsContributions/SavingsContributionErrors.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs`
- Test (crear): `test/Aurora.Coinly.Domain.UnitTests/SavingsContributions/SavingsContributionTests.cs`

COI-23.1 y COI-23.5. Hereda la lógica común y añade solo su destino: un wallet de ahorro activo que no sea para gastos ocasionales. El monto va en la moneda del wallet.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs` (cambios):

```diff
@@ -3,6 +3,7 @@
 global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
 global using Aurora.Coinly.Domain.Methods;
+global using Aurora.Coinly.Domain.SavingsContributions;
 global using Aurora.Coinly.Domain.Shared;
 global using Aurora.Coinly.Domain.Transactions;
 global using Aurora.Coinly.Domain.UnitTests.Abstractions;
```

`test/Aurora.Coinly.Domain.UnitTests/SavingsContributions/SavingsContributionTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.UnitTests.Wallets;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.SavingsContributions;

public class SavingsContributionTests : BaseTest
{
    private static readonly DateOnly StartMonth = new(2026, 3, 1);
    private static readonly DateOnly LastMonth = new(2026, 9, 1);
    private static readonly DateOnly Today = new(2026, 3, 15);
    private static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_Should_SetProperties_InTheCurrencyOfTheWallet()
    {
        // Arrange
        var wallet = WalletData.GetSavingsWallet(Money.Zero(Currency.Eur));

        // Act
        var result = CreateContribution(wallet);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        var contribution = result.Value;
        contribution.UserId.Should().Be(wallet.UserId);
        contribution.WalletId.Should().Be(wallet.Id);
        contribution.Wallet.Should().BeSameAs(wallet);
        contribution.StartMonth.Should().Be(StartMonth);
        contribution.LastMonth.Should().Be(LastMonth);
        contribution.GetAmount(StartMonth).Should().Be(new Money(400m, Currency.Eur));
        contribution.CreatedOnUtc.Should().Be(UtcNow);
    }

    [Theory]
    [InlineData(SavingsPurpose.EmergencyFund, true)]
    [InlineData(SavingsPurpose.SpecificGoal, true)]
    [InlineData(SavingsPurpose.LongTerm, true)]
    [InlineData(SavingsPurpose.General, true)]
    [InlineData(SavingsPurpose.OccasionalExpenses, false)]
    public void Create_Should_DependOnThePurposeOfTheWallet(SavingsPurpose purpose, bool isAllowed)
    {
        // Arrange
        var wallet = WalletData.CreateWallet(WalletType.Savings, purpose, Money.Zero(Currency.Usd), false).Value;

        // Act
        var result = CreateContribution(wallet);

        // Assert
        result.IsSuccessful.Should().Be(isAllowed);
        result.Error.Should().Be(isAllowed ? BaseError.None : SavingsContributionErrors.WalletNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenDataIsInvalid()
    {
        // Arrange
        var archived = WalletData.GetSavingsWallet(Money.Zero(Currency.Usd));
        archived.Archive(UtcNow);

        // Act & Assert
        AssertFails(CreateContribution(WalletData.GetWallet()), SavingsContributionErrors.WalletNotAllowed);
        AssertFails(CreateContribution(archived), WalletErrors.IsArchived);
        AssertFails(CreateContribution(WalletData.GetSavingsWallet(), 0m), RecurringAmountErrors.InvalidAmount);
        AssertFails(
            CreateContribution(WalletData.GetSavingsWallet(), startMonth: StartMonth.AddMonths(-1)),
            RecurringAmountErrors.MonthInPast);
    }

    [Fact]
    public void ChangeAmount_Should_Fail_WhenWalletNoLongerAdmitsIt()
    {
        // Arrange
        var wallet = WalletData.GetSavingsWallet(Money.Zero(Currency.Usd));
        var contribution = CreateContribution(wallet).Value;
        wallet.Archive(UtcNow);

        // Act
        var result = contribution.ChangeAmount(500m, StartMonth, Today, UtcNow);

        // Assert
        AssertFails(result, WalletErrors.IsArchived);
        contribution.GetAmount(StartMonth)!.Amount.Should().Be(400m);
    }

    private static Result<SavingsContribution> CreateContribution(
        Wallet wallet,
        decimal amount = 400m,
        DateOnly? startMonth = null) => SavingsContribution.Create(
            wallet.UserId,
            wallet,
            amount,
            startMonth ?? StartMonth,
            LastMonth,
            Today,
            UtcNow);

    private static void AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Domain/SavingsContributions/SavingsContribution.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.SavingsContributions;

// What a person expects to move every month to a savings wallet, in its currency
public sealed class SavingsContribution : RecurringAmount
{
    public Guid WalletId { get; private set; }
    public Wallet Wallet { get; private set; } = null!;

    private SavingsContribution() { } // EF Core

    private SavingsContribution(
        Guid id,
        Guid userId,
        Wallet wallet,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateTime createdOnUtc) : base(id, userId, amount, startMonth, lastMonth, createdOnUtc)
    {
        WalletId = wallet.Id;
        Wallet = wallet;
    }

    public static Result<SavingsContribution> Create(
        Guid userId,
        Wallet wallet,
        decimal amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateOnly today,
        DateTime createdOnUtc)
    {
        var contribution = new SavingsContribution(
            Guid.NewGuid(),
            userId,
            wallet,
            new Money(amount, wallet.Balance.Currency),
            startMonth,
            lastMonth,
            createdOnUtc);

        BaseError? error = contribution.ValidateCreation(today);

        return error is null ? contribution : Result.Fail<SavingsContribution>(error);
    }

    // What goes to a wallet for occasional expenses comes from the annual goals, so planning it here would count it twice
    protected override BaseError? ValidateTarget()
    {
        if (Wallet.IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        return Wallet.Type is WalletType.Savings && Wallet.Purpose is not SavingsPurpose.OccasionalExpenses
            ? null
            : SavingsContributionErrors.WalletNotAllowed;
    }
}
```

`src/Aurora.Coinly.Domain/SavingsContributions/SavingsContributionErrors.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.SavingsContributions;

public static class SavingsContributionErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "SavingsContribution.NotFound",
        "The savings contribution with the specified identifier was not found");

    public static readonly BaseError AlreadyExists = BaseError.Conflict(
        "SavingsContribution.AlreadyExists",
        "The wallet already has a contribution in those months");

    public static readonly BaseError WalletNotAllowed = BaseError.Validation(
        "SavingsContribution.WalletNotAllowed",
        "Only a savings wallet that is not for occasional expenses can have a contribution");
}
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 758 tests, 0 fallos

- [x] Commit: `Add monthly contributions to savings wallets` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/SavingsContributions/SavingsContribution.cs
git add src/Aurora.Coinly.Domain/SavingsContributions/SavingsContributionErrors.cs
git add test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs
git add test/Aurora.Coinly.Domain.UnitTests/SavingsContributions/SavingsContributionTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Add monthly contributions to savings wallets"
```

### Tarea 20: crear, cambiar, terminar y eliminar un aporte

**Skill:** `create-feature` y `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs`
- Modificar: `src/Aurora.Coinly.Application/GlobalUsings.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountCommand.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountHandler.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountValidator.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionCommand.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionHandler.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionValidator.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionCommand.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionHandler.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionValidator.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthCommand.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthHandler.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthValidator.cs`
- Crear: `src/Aurora.Coinly.Infrastructure/Configurations/SavingsContributionConfiguration.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Create/CreateSavingsContributionHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Create/CreateSavingsContributionValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Discard/DiscardSavingsContributionHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SavingsContributionCommandData.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthValidatorTests.cs`

COI-23.1 y COI-23.5.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs` (cambios):

```diff
@@ -7,6 +7,7 @@
 global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
 global using Aurora.Coinly.Domain.Methods;
+global using Aurora.Coinly.Domain.SavingsContributions;
 global using Aurora.Coinly.Domain.Shared;
 global using Aurora.Coinly.Domain.Transactions;
 global using Aurora.Coinly.Domain.Users;
```

`test/Aurora.Coinly.Application.UnitTests/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.ChangeAmount;

public sealed class ChangeSavingsContributionAmountHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ChangeSavingsContributionAmountHandler _handler;

    public ChangeSavingsContributionAmountHandlerTests()
    {
        _userContext.UserId.Returns(SavingsContributionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(SavingsContributionCommandData.UtcNow);
        _dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _handler = new ChangeSavingsContributionAmountHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeAmountFromThatMonth_When_ContributionIsOwn()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.UserId);

        // Act
        Result result = await ChangeAmount(contribution, SavingsContributionCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        contribution.GetAmount(SavingsContributionCommandData.Month(4))!.Amount.Should().Be(400m);
        contribution.GetAmount(SavingsContributionCommandData.Month(5))!.Amount.Should().Be(450m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_MonthHasPassed()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.UserId);

        // Act
        Result result = await ChangeAmount(contribution, SavingsContributionCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.MonthInPast);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ContributionBelongsToOtherUser()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.OtherUserId);

        // Act
        Result result = await ChangeAmount(contribution, SavingsContributionCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(SavingsContributionErrors.NotFound);
        contribution.Amounts.Should().ContainSingle();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private SavingsContribution SeedContribution(Guid userId)
    {
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(
            SavingsContributionCommandData.GetWallet(userId),
            startMonth: SavingsContributionCommandData.Month(1));
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        return contribution;
    }

    private Task<Result> ChangeAmount(SavingsContribution contribution, DateOnly fromMonth) =>
        _handler.Handle(new ChangeSavingsContributionAmountCommand(contribution.Id, 450m, fromMonth), CancellationToken.None);
}
```

`test/Aurora.Coinly.Application.UnitTests/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.ChangeAmount;

public sealed class ChangeSavingsContributionAmountValidatorTests
{
    private static readonly ChangeSavingsContributionAmountCommand ValidCommand = new(Guid.NewGuid(), 450m, SavingsContributionCommandData.Month(5));

    private readonly ChangeSavingsContributionAmountValidator _validator;

    public ChangeSavingsContributionAmountValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _validator = new ChangeSavingsContributionAmountValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { FromMonth = SavingsContributionCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(ChangeSavingsContributionAmountCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Create/CreateSavingsContributionHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.Create;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.Create;

public sealed class CreateSavingsContributionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateSavingsContributionHandler _handler;

    public CreateSavingsContributionHandlerTests()
    {
        _userContext.UserId.Returns(SavingsContributionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(SavingsContributionCommandData.UtcNow);
        _dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _dbContext.Seed(c => c.SavingsContributions);
        _handler = new CreateSavingsContributionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_AddContribution_When_WalletHasNone()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Create(wallet.Id);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.SavingsContributions.Received(1).Add(Arg.Is<SavingsContribution>(x =>
            x.Id == result.Value &&
            x.UserId == SavingsContributionCommandData.UserId &&
            x.WalletId == wallet.Id &&
            x.GetAmount(SavingsContributionCommandData.Month(3)) == new Money(250m, Currency.Usd)));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_MonthsOverlap()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.SavingsContributions, SavingsContributionCommandData.GetContribution(wallet));

        // Act
        Result<Guid> result = await Create(wallet.Id);

        // Assert
        await AssertFails(result, SavingsContributionErrors.AlreadyExists);
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_WalletIsForDailyUse()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, null);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Create(wallet.Id);

        // Assert
        await AssertFails(result, SavingsContributionErrors.WalletNotAllowed);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Create(wallet.Id);

        // Assert
        await AssertFails(result, WalletErrors.NotFound);
    }

    private Task<Result<Guid>> Create(Guid walletId) => _handler.Handle(
        new CreateSavingsContributionCommand(walletId, 250m, SavingsContributionCommandData.Month(3), null),
        CancellationToken.None);

    private async Task AssertFails(Result<Guid> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Create/CreateSavingsContributionValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.Create;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.Create;

public sealed class CreateSavingsContributionValidatorTests
{
    private static readonly CreateSavingsContributionCommand ValidCommand = new(
        Guid.NewGuid(),
        400m,
        SavingsContributionCommandData.Month(3),
        null);

    private readonly CreateSavingsContributionValidator _validator;

    public CreateSavingsContributionValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _validator = new CreateSavingsContributionValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { WalletId = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { StartMonth = SavingsContributionCommandData.Month(1, 2032) }, false);
        AssertValidity(ValidCommand with { LastMonth = SavingsContributionCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(CreateSavingsContributionCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Discard/DiscardSavingsContributionHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.Discard;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.Discard;

public sealed class DiscardSavingsContributionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DiscardSavingsContributionHandler _handler;

    public DiscardSavingsContributionHandlerTests()
    {
        _userContext.UserId.Returns(SavingsContributionCommandData.UserId);
        _dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _handler = new DiscardSavingsContributionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_RemoveContribution_When_ItStartedThisMonth()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.UserId, startMonth: 3);

        // Act
        Result result = await Discard(contribution);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.SavingsContributions.Received(1).Remove(contribution);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_ItAlreadyCountedInAPastMonth()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.UserId, startMonth: 2);

        // Act
        Result result = await Discard(contribution);

        // Assert
        await AssertFails(result, RecurringAmountErrors.AlreadyStarted);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ContributionBelongsToOtherUser()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.OtherUserId, startMonth: 3);

        // Act
        Result result = await Discard(contribution);

        // Assert
        await AssertFails(result, SavingsContributionErrors.NotFound);
    }

    private SavingsContribution SeedContribution(Guid userId, int startMonth)
    {
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(
            SavingsContributionCommandData.GetWallet(userId),
            startMonth: SavingsContributionCommandData.Month(startMonth));
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        return contribution;
    }

    private Task<Result> Discard(SavingsContribution contribution) =>
        _handler.Handle(new DiscardSavingsContributionCommand(contribution.Id), CancellationToken.None);

    private async Task AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        _dbContext.SavingsContributions.DidNotReceive().Remove(Arg.Any<SavingsContribution>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SavingsContributionCommandData.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.UnitTests.SavingsContributions;

internal static class SavingsContributionCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);

    public static DateOnly Month(int month, int year = 2026) => new(year, month, 1);

    // A savings wallet, or a daily one when it has no purpose
    public static Wallet GetWallet(
        Guid userId,
        SavingsPurpose? purpose = SavingsPurpose.EmergencyFund,
        string name = "Emergencia",
        decimal initialBalance = 0m,
        string currencyCode = "USD") => Wallet.Create(
            userId,
            name,
            new Money(initialBalance, Currency.FromCode(currencyCode)),
            purpose is null ? WalletType.Daily : WalletType.Savings,
            purpose,
            false,
            Icon.Create("piggy-bank").Value,
            Color.Create("#1E88E5").Value,
            null,
            Month(1),
            UtcNow).Value;

    // Created in its own first month, so it can start before today
    public static SavingsContribution GetContribution(
        Wallet wallet,
        decimal amount = 400m,
        DateOnly? startMonth = null,
        DateOnly? lastMonth = null)
    {
        DateOnly start = startMonth ?? Month(3);

        return SavingsContribution.Create(wallet.UserId, wallet, amount, start, lastMonth, start, UtcNow).Value;
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.SetLastMonth;

public sealed class SetSavingsContributionLastMonthHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly SetSavingsContributionLastMonthHandler _handler;

    public SetSavingsContributionLastMonthHandlerTests()
    {
        _userContext.UserId.Returns(SavingsContributionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(SavingsContributionCommandData.UtcNow);
        _dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _handler = new SetSavingsContributionLastMonthHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_SetLastMonth_When_ContributionIsOwn()
    {
        // Arrange
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId));
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        // Act
        Result result = await SetLastMonth(contribution, SavingsContributionCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        contribution.LastMonth.Should().Be(SavingsContributionCommandData.Month(6));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_ItReachesAnotherContribution()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId);
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(wallet, lastMonth: SavingsContributionCommandData.Month(5));
        SavingsContribution nextContribution = SavingsContributionCommandData.GetContribution(wallet, startMonth: SavingsContributionCommandData.Month(8));
        _dbContext.Seed(c => c.SavingsContributions, contribution, nextContribution);

        // Act
        Result result = await SetLastMonth(contribution, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(SavingsContributionErrors.AlreadyExists);
        contribution.LastMonth.Should().Be(SavingsContributionCommandData.Month(5));
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_LastMonthIsBeforeStart()
    {
        // Arrange
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId));
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        // Act
        Result result = await SetLastMonth(contribution, SavingsContributionCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.LastMonthBeforeStart);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ContributionBelongsToOtherUser()
    {
        // Arrange
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.OtherUserId));
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        // Act
        Result result = await SetLastMonth(contribution, SavingsContributionCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(SavingsContributionErrors.NotFound);
        contribution.LastMonth.Should().BeNull();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Task<Result> SetLastMonth(SavingsContribution contribution, DateOnly? lastMonth) =>
        _handler.Handle(new SetSavingsContributionLastMonthCommand(contribution.Id, lastMonth), CancellationToken.None);
}
```

`test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.SetLastMonth;

public sealed class SetSavingsContributionLastMonthValidatorTests
{
    private static readonly SetSavingsContributionLastMonthCommand ValidCommand = new(Guid.NewGuid(), SavingsContributionCommandData.Month(6));

    private readonly SetSavingsContributionLastMonthValidator _validator;

    public SetSavingsContributionLastMonthValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _validator = new SetSavingsContributionLastMonthValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { LastMonth = null }, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { LastMonth = SavingsContributionCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(SetSavingsContributionLastMonthCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs` (cambios):

```diff
@@ -8,6 +8,7 @@
     DbSet<Subcategory> Subcategories { get; }
     DbSet<MonthlySummary> MonthlySummaries { get; }
     DbSet<PaymentMethod> PaymentMethods { get; }
+    DbSet<SavingsContribution> SavingsContributions { get; }
     DbSet<Transaction> Transactions { get; }
     DbSet<User> Users { get; }
     DbSet<UserToken> UserTokens { get; }
```

`src/Aurora.Coinly.Application/GlobalUsings.cs` (cambios):

```diff
@@ -9,6 +9,7 @@
 global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
 global using Aurora.Coinly.Domain.Methods;
+global using Aurora.Coinly.Domain.SavingsContributions;
 global using Aurora.Coinly.Domain.Shared;
 global using Aurora.Coinly.Domain.Summary;
 global using Aurora.Coinly.Domain.Transactions;
```

`src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

public sealed record ChangeSavingsContributionAmountCommand(
    Guid Id,
    decimal Amount,
    DateOnly FromMonth) : ICommand;
```

`src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

internal sealed class ChangeSavingsContributionAmountHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ChangeSavingsContributionAmountCommand>
{
    public async Task<Result> Handle(
        ChangeSavingsContributionAmountCommand command,
        CancellationToken cancellationToken)
    {
        // Get contribution
        SavingsContribution? contribution = await dbContext
            .SavingsContributions
            .Include(x => x.Wallet)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (contribution is null)
        {
            return Result.Fail(SavingsContributionErrors.NotFound);
        }

        // Change amount
        Result result = contribution.ChangeAmount(
            command.Amount,
            command.FromMonth,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

internal sealed class ChangeSavingsContributionAmountValidator : AbstractValidator<ChangeSavingsContributionAmountCommand>
{
    public ChangeSavingsContributionAmountValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.FromMonth).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.Create;

public sealed record CreateSavingsContributionCommand(
    Guid WalletId,
    decimal Amount,
    DateOnly StartMonth,
    DateOnly? LastMonth) : ICommand<Guid>;
```

`src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.Create;

internal sealed class CreateSavingsContributionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateSavingsContributionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateSavingsContributionCommand command,
        CancellationToken cancellationToken)
    {
        // Get wallet
        Wallet? wallet = await dbContext
            .Wallets
            .SingleOrDefaultAsync(x => x.Id == command.WalletId && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail<Guid>(WalletErrors.NotFound);
        }

        // Create contribution
        Result<SavingsContribution> result = SavingsContribution.Create(
            userContext.UserId,
            wallet,
            command.Amount,
            command.StartMonth,
            command.LastMonth,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        // Check that the wallet has no other contribution in those months
        List<SavingsContribution> contributions = await dbContext
            .SavingsContributions
            .AsNoTracking()
            .Where(x => x.WalletId == command.WalletId && x.UserId == userContext.UserId)
            .ToListAsync(cancellationToken);

        if (contributions.Exists(x => x.Overlaps(command.StartMonth, command.LastMonth)))
        {
            return Result.Fail<Guid>(SavingsContributionErrors.AlreadyExists);
        }

        dbContext.SavingsContributions.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
```

`src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.Create;

internal sealed class CreateSavingsContributionValidator : AbstractValidator<CreateSavingsContributionCommand>
{
    public CreateSavingsContributionValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.WalletId).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.StartMonth).MustBeNearbyMonth(dateTimeService);

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.Discard;

public sealed record DiscardSavingsContributionCommand(Guid Id) : ICommand;
```

`src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.Discard;

internal sealed class DiscardSavingsContributionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<DiscardSavingsContributionCommand>
{
    public async Task<Result> Handle(
        DiscardSavingsContributionCommand command,
        CancellationToken cancellationToken)
    {
        // Get contribution
        SavingsContribution? contribution = await dbContext
            .SavingsContributions
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (contribution is null)
        {
            return Result.Fail(SavingsContributionErrors.NotFound);
        }

        // Discard contribution
        Result result = contribution.Discard(dateTimeService.Today);

        if (!result.IsSuccessful)
        {
            return result;
        }

        // Really deleted: it never counted in a past month
        dbContext.SavingsContributions.Remove(contribution);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.Discard;

internal sealed class DiscardSavingsContributionValidator : AbstractValidator<DiscardSavingsContributionCommand>
{
    public DiscardSavingsContributionValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
```

`src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

public sealed record SetSavingsContributionLastMonthCommand(
    Guid Id,
    DateOnly? LastMonth) : ICommand;
```

`src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

internal sealed class SetSavingsContributionLastMonthHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<SetSavingsContributionLastMonthCommand>
{
    public async Task<Result> Handle(
        SetSavingsContributionLastMonthCommand command,
        CancellationToken cancellationToken)
    {
        // Get contribution
        SavingsContribution? contribution = await dbContext
            .SavingsContributions
            .Include(x => x.Wallet)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (contribution is null)
        {
            return Result.Fail(SavingsContributionErrors.NotFound);
        }

        // Making it longer can't reach the months of another contribution of the wallet
        List<SavingsContribution> otherContributions = await dbContext
            .SavingsContributions
            .AsNoTracking()
            .Where(x => x.WalletId == contribution.WalletId && x.UserId == userContext.UserId && x.Id != contribution.Id)
            .ToListAsync(cancellationToken);

        if (otherContributions.Exists(x => x.Overlaps(contribution.StartMonth, command.LastMonth)))
        {
            return Result.Fail(SavingsContributionErrors.AlreadyExists);
        }

        // Set last month
        Result result = contribution.SetLastMonth(command.LastMonth, dateTimeService.Today, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

internal sealed class SetSavingsContributionLastMonthValidator : AbstractValidator<SetSavingsContributionLastMonthCommand>
{
    public SetSavingsContributionLastMonthValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Infrastructure/Configurations/SavingsContributionConfiguration.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.SavingsContributions;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class SavingsContributionConfiguration : IEntityTypeConfiguration<SavingsContribution>
{
    public void Configure(EntityTypeBuilder<SavingsContribution> builder)
    {
        builder.ConfigureRecurringAmount(
            "savings_contributions",
            "savings_contribution_amounts",
            "SavingsContributionId");

        builder
            .HasOne(x => x.Wallet)
            .WithMany()
            .HasForeignKey(x => x.WalletId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
```

`src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs` (cambios):

```diff
@@ -3,6 +3,7 @@
 using Aurora.Coinly.Domain.Budgets;
 using Aurora.Coinly.Domain.Categories;
 using Aurora.Coinly.Domain.Methods;
+using Aurora.Coinly.Domain.SavingsContributions;
 using Aurora.Coinly.Domain.Summary;
 using Aurora.Coinly.Domain.Transactions;
 using Aurora.Coinly.Domain.Users;
@@ -22,6 +23,7 @@
     public DbSet<Subcategory> Subcategories { get; set; } = null!;
     public DbSet<MonthlySummary> MonthlySummaries { get; set; } = null!;
     public DbSet<PaymentMethod> PaymentMethods { get; set; } = null!;
+    public DbSet<SavingsContribution> SavingsContributions { get; set; } = null!;
     public DbSet<Transaction> Transactions { get; set; } = null!;
     public DbSet<User> Users { get; set; } = null!;
     public DbSet<UserToken> UserTokens { get; set; } = null!;
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 775 tests, 0 fallos

- [x] Commit: `Create, change, end and discard a savings contribution` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs
git add src/Aurora.Coinly.Application/GlobalUsings.cs
git add src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountCommand.cs
git add src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountHandler.cs
git add src/Aurora.Coinly.Application/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountValidator.cs
git add src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionCommand.cs
git add src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionHandler.cs
git add src/Aurora.Coinly.Application/SavingsContributions/Create/CreateSavingsContributionValidator.cs
git add src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionCommand.cs
git add src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionHandler.cs
git add src/Aurora.Coinly.Application/SavingsContributions/Discard/DiscardSavingsContributionValidator.cs
git add src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthCommand.cs
git add src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthHandler.cs
git add src/Aurora.Coinly.Application/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthValidator.cs
git add src/Aurora.Coinly.Infrastructure/Configurations/SavingsContributionConfiguration.cs
git add src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs
git add test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs
git add test/Aurora.Coinly.Application.UnitTests/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/SavingsContributions/ChangeAmount/ChangeSavingsContributionAmountValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Create/CreateSavingsContributionHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Create/CreateSavingsContributionValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/SavingsContributions/Discard/DiscardSavingsContributionHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SavingsContributionCommandData.cs
git add test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SetLastMonth/SetSavingsContributionLastMonthValidatorTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Create, change, end and discard a savings contribution"
```

### Tarea 21: terminar el aporte al archivar el wallet o cambiar su propósito

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletHandler.cs`
- Modificar: `src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletHandler.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Wallets/Archive/ArchiveWalletHandlerTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/Wallets/Update/UpdateWalletHandlerTests.cs`

COI-23.4. Reutiliza `EndAsync`.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/Wallets/Archive/ArchiveWalletHandlerTests.cs` (cambios):

```diff
@@ -1,3 +1,4 @@
+using Aurora.Coinly.Application.UnitTests.SavingsContributions;
 using Aurora.Coinly.Application.Wallets.Archive;
 
 namespace Aurora.Coinly.Application.UnitTests.Wallets.Archive;
@@ -13,6 +14,8 @@
     {
         _userContext.UserId.Returns(WalletCommandData.UserId);
         _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
+        _dateTimeService.Today.Returns(WalletCommandData.Today);
+        _dbContext.Seed(c => c.SavingsContributions);
         _handler = new ArchiveWalletHandler(_dbContext, _userContext, _dateTimeService);
     }
 
@@ -33,6 +36,25 @@
         await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
     }
 
+    [Fact]
+    public async Task Should_EndItsContributionThisMonth_When_BalanceIsZero()
+    {
+        // Arrange
+        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId, 0m);
+        Wallet otherWallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId, 0m);
+        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(wallet);
+        SavingsContribution otherContribution = SavingsContributionCommandData.GetContribution(otherWallet);
+        _dbContext.Seed(c => c.Wallets, wallet, otherWallet);
+        _dbContext.Seed(c => c.SavingsContributions, contribution, otherContribution);
+
+        // Act
+        await _handler.Handle(new ArchiveWalletCommand(wallet.Id), CancellationToken.None);
+
+        // Assert
+        contribution.LastMonth.Should().Be(SavingsContributionCommandData.Month(3));
+        otherContribution.LastMonth.Should().BeNull();
+    }
+
     [Fact]
     public async Task Should_SaveNothing_When_BalanceIsNotZero()
     {
```

`test/Aurora.Coinly.Application.UnitTests/Wallets/Update/UpdateWalletHandlerTests.cs` (cambios):

```diff
@@ -1,3 +1,4 @@
+using Aurora.Coinly.Application.UnitTests.SavingsContributions;
 using Aurora.Coinly.Application.Wallets.Update;
 
 namespace Aurora.Coinly.Application.UnitTests.Wallets.Update;
@@ -13,6 +14,7 @@
     {
         _userContext.UserId.Returns(WalletCommandData.UserId);
         _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
+        _dateTimeService.Today.Returns(WalletCommandData.Today);
         _handler = new UpdateWalletHandler(_dbContext, _userContext, _dateTimeService);
     }
 
@@ -34,6 +36,29 @@
         await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
     }
 
+    [Theory]
+    [InlineData(SavingsPurpose.OccasionalExpenses, 2)]
+    [InlineData(SavingsPurpose.LongTerm, null)]
+    public async Task Should_EndItsContributionInThePreviousMonth_When_ItIsNowForOccasionalExpenses(
+        SavingsPurpose purpose,
+        int? lastMonth)
+    {
+        // Arrange
+        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
+        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(
+            wallet,
+            startMonth: SavingsContributionCommandData.Month(1));
+        _dbContext.Seed(c => c.Wallets, wallet);
+        _dbContext.Seed(c => c.SavingsContributions, contribution);
+
+        // Act
+        Result result = await _handler.Handle(GetCommand(wallet.Id, purpose), CancellationToken.None);
+
+        // Assert
+        result.IsSuccessful.Should().BeTrue();
+        contribution.LastMonth.Should().Be(lastMonth is null ? null : SavingsContributionCommandData.Month(lastMonth.Value));
+    }
+
     [Fact]
     public async Task Should_SaveNothing_When_DomainRejectsTheData()
     {
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → 2 fallos: `Should_EndItsContributionThisMonth_When_BalanceIsZero`, `Should_EndItsContributionInThePreviousMonth_When_ItIsNowForOccasionalExpenses`

- [x] Implementar

`src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletHandler.cs` (cambios):

```diff
@@ -28,6 +28,13 @@
             return Result.Fail(result.Error);
         }
 
+        // It no longer admits contributions: this month is the last one
+        await dbContext.SavingsContributions.EndAsync(
+            x => x.UserId == userContext.UserId && x.WalletId == command.Id,
+            dateTimeService.Today,
+            dateTimeService.UtcNow,
+            cancellationToken);
+
         await dbContext.SaveChangesAsync(cancellationToken);
 
         return Result.Ok();
```

`src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletHandler.cs` (cambios):

```diff
@@ -31,6 +31,8 @@
             return Result.Fail(color.Error);
         }
 
+        SavingsPurpose? previousPurpose = wallet.Purpose;
+
         // Update wallet
         Result<Wallet> result = wallet.Update(
             command.Name,
@@ -46,6 +48,16 @@
             return Result.Fail(result.Error);
         }
 
+        // What goes to it now comes from the annual goals, so its contribution ends in the previous month
+        if (wallet.Purpose is SavingsPurpose.OccasionalExpenses && previousPurpose is not SavingsPurpose.OccasionalExpenses)
+        {
+            await dbContext.SavingsContributions.EndAsync(
+                x => x.UserId == userContext.UserId && x.WalletId == command.Id,
+                dateTimeService.Today.AddMonths(-1),
+                dateTimeService.UtcNow,
+                cancellationToken);
+        }
+
         await dbContext.SaveChangesAsync(cancellationToken);
 
         return Result.Ok();
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 778 tests, 0 fallos

- [x] Commit: `End the contribution when its wallet is archived or changes its purpose` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Wallets/Archive/ArchiveWalletHandler.cs
git add src/Aurora.Coinly.Application/Wallets/Update/UpdateWalletHandler.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/Archive/ArchiveWalletHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/Wallets/Update/UpdateWalletHandlerTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "End the contribution when its wallet is archived or changes its purpose"
```

### Tarea 22: comparar los aportes con lo aportado

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListHandler.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListQuery.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListValidator.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/GetList/MonthlyContributionsResponse.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/SavingsMovement.cs`
- Crear: `src/Aurora.Coinly.Application/SavingsContributions/SavingsMovementExtensions.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/GetList/GetSavingsContributionListHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/GetList/GetSavingsContributionListValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SavingsMovementExtensionsTests.cs`

COI-23.1, COI-23.2 y COI-23.3. Lo aportado y lo retirado salen del historial de los wallets, sumados en la base.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/SavingsContributions/GetList/GetSavingsContributionListHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.GetList;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.GetList;

public sealed class GetSavingsContributionListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetSavingsContributionListHandler _handler;

    public GetSavingsContributionListHandlerTests()
    {
        _userContext.UserId.Returns(SavingsContributionCommandData.UserId);
        _dbContext.Seed(c => c.Transactions);
        _handler = new GetSavingsContributionListHandler(_dbContext, _userContext);
    }

    [Theory]
    [InlineData(300, 100)]
    [InlineData(450, -50)]
    public async Task Should_CompareWhatWasExpectedWithWhatWasContributed(int contributed, int remaining)
    {
        // Arrange
        Wallet bank = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, null, "Banco", 5000m);
        Wallet emergency = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId);
        Transfer(bank, emergency, contributed);
        Transfer(emergency, bank, 50m);
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(emergency);
        _dbContext.Seed(c => c.Wallets, bank, emergency);
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        // Act
        MonthlyContributionsResponse response = await GetMonth(3);

        // Assert
        SavingsContributionSummaryResponse summary = response.Contributions.Should().ContainSingle().Which;
        summary.SavingsContributionId.Should().Be(contribution.Id);
        summary.Wallet.Name.Should().Be("Emergencia");
        summary.Wallet.Purpose.Should().Be(SavingsPurpose.EmergencyFund);
        (summary.Amount, summary.Contributed, summary.Remaining, summary.Withdrawn)
            .Should().Be((400m, contributed, remaining, 50m));
        response.Totals.Should().Equal(new SavingsContributionTotalResponse("USD", 400m, contributed, remaining, 50m));
    }

    [Fact]
    public async Task Should_AddUpByCurrencyWithTheAmountOfThatMonth()
    {
        // Arrange
        Wallet emergency = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId);
        Wallet investment = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, SavingsPurpose.LongTerm, "Inversión");
        Wallet euros = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, SavingsPurpose.General, "Euros", currencyCode: "EUR");
        SavingsContribution first = SavingsContributionCommandData.GetContribution(emergency);
        first.ChangeAmount(
            500m,
            SavingsContributionCommandData.Month(5),
            SavingsContributionCommandData.Today,
            SavingsContributionCommandData.UtcNow);
        _dbContext.Seed(c => c.Wallets, emergency, investment, euros);
        _dbContext.Seed(
            c => c.SavingsContributions,
            first,
            SavingsContributionCommandData.GetContribution(investment, 250m, lastMonth: SavingsContributionCommandData.Month(5)),
            SavingsContributionCommandData.GetContribution(euros, 30m));

        // Act & Assert
        (await GetTotals(2)).Should().BeEmpty();
        (await GetTotals(4)).Should().Equal(("EUR", 30m), ("USD", 650m));
        (await GetTotals(5)).Should().Equal(("EUR", 30m), ("USD", 750m));
        (await GetTotals(6)).Should().Equal(("EUR", 30m), ("USD", 500m));
    }

    [Fact]
    public async Task Should_ExcludeContributionsOfOtherUsers()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.SavingsContributions, SavingsContributionCommandData.GetContribution(wallet));

        // Act & Assert
        (await GetMonth(3)).Contributions.Should().BeEmpty();
    }

    private static void Transfer(Wallet from, Wallet to, decimal amount) => from.TransferTo(
        to,
        new Money(amount, Currency.Usd),
        SavingsContributionCommandData.Today,
        SavingsContributionCommandData.UtcNow);

    private async Task<IEnumerable<(string Currency, decimal Amount)>> GetTotals(int month) =>
        (await GetMonth(month)).Totals.Select(x => (x.Currency, x.Amount));

    private async Task<MonthlyContributionsResponse> GetMonth(int month) => (await _handler.Handle(
        new GetSavingsContributionListQuery(new DateOnly(2026, month, 15)),
        CancellationToken.None)).Value;
}
```

`test/Aurora.Coinly.Application.UnitTests/SavingsContributions/GetList/GetSavingsContributionListValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.GetList;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.GetList;

public sealed class GetSavingsContributionListValidatorTests
{
    private readonly GetSavingsContributionListValidator _validator;

    public GetSavingsContributionListValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _validator = new GetSavingsContributionListValidator(dateTimeService);
    }

    [Theory]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid) => _validator
        .Validate(new GetSavingsContributionListQuery(SavingsContributionCommandData.Month(6, year)))
        .IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SavingsMovementExtensionsTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions;

public sealed class SavingsMovementExtensionsTests
{
    private static readonly DateOnly March = new(2026, 3, 10);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly Wallet _bank = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, null, "Banco", 5000m);
    private readonly Wallet _emergency = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, initialBalance: 1000m);

    public SavingsMovementExtensionsTests()
    {
        _dbContext.Seed(c => c.Transactions);
        _dbContext.Seed(c => c.Wallets, _bank, _emergency);
    }

    [Fact]
    public async Task Should_ShowContributedAndWithdrawnApart_When_MoneyMovesFromAndToADailyWallet()
    {
        // Arrange
        Transfer(_bank, _emergency, 300m, March);
        Transfer(_emergency, _bank, 50m, March);

        // Act
        List<SavingsMovement> movements = await GetMarchMovements();

        // Assert
        movements.Should().Equal(
            new SavingsMovement(_emergency.Id, SavingsPurpose.EmergencyFund, Currency.Usd, 300m, 50m));
    }

    [Fact]
    public async Task Should_CountIncomes_When_TheyWereNotVoided()
    {
        // Arrange
        Transaction interest = GetIncome(12m);
        Transaction voided = GetIncome(500m);
        voided.Void(March, SavingsContributionCommandData.UtcNow);
        _dbContext.Seed(c => c.Transactions, interest, voided);

        // Act
        List<SavingsMovement> movements = await GetMarchMovements();

        // Assert
        SavingsMovement movement = movements.Should().ContainSingle().Which;
        (movement.Contributed, movement.Withdrawn).Should().Be((12m, 0m));
    }

    [Fact]
    public async Task Should_LeaveOutWhatIsNotNewSavings()
    {
        // Arrange
        Wallet travel = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, SavingsPurpose.General, "Viajes", 100m);
        _dbContext.Seed(c => c.Wallets, _bank, _emergency, travel);
        Transfer(_emergency, travel, 200m, March);
        _emergency.AdjustBalance(new Money(900m, Currency.Usd), null, March, SavingsContributionCommandData.UtcNow);
        Transfer(_bank, _emergency, 70m, new DateOnly(2026, 4, 1));

        // Act
        List<SavingsMovement> movements = await GetMarchMovements();

        // Assert
        movements.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_ExcludeWalletsOfOtherUsers()
    {
        // Arrange
        Wallet bank = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.OtherUserId, null, "Banco", 5000m);
        Wallet savings = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.OtherUserId);
        Transfer(bank, savings, 300m, March);
        _dbContext.Seed(c => c.Wallets, bank, savings);

        // Act & Assert
        (await GetMarchMovements()).Should().BeEmpty();
    }

    private Transaction GetIncome(decimal amount) => TransactionCommandData.GetPaidTransaction(
        TransactionCommandData.GetSubcategory(SavingsContributionCommandData.UserId, TransactionType.Income),
        March,
        _emergency,
        amount);

    private static void Transfer(Wallet from, Wallet to, decimal amount, DateOnly date) =>
        from.TransferTo(to, new Money(amount, Currency.Usd), date, SavingsContributionCommandData.UtcNow)
            .IsSuccessful.Should().BeTrue();

    private Task<List<SavingsMovement>> GetMarchMovements() => _dbContext.GetSavingsMovementsAsync(
        SavingsContributionCommandData.UserId,
        DateRange.OfMonth(March),
        CancellationToken.None);
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.GetList;

internal sealed class GetSavingsContributionListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetSavingsContributionListQuery, MonthlyContributionsResponse>
{
    public async Task<Result<MonthlyContributionsResponse>> Handle(
        GetSavingsContributionListQuery query,
        CancellationToken cancellationToken)
    {
        var month = DateRange.OfMonth(query.Month);

        // Get the contributions in force that month
        List<SavingsContribution> contributions = await dbContext
            .SavingsContributions
            .AsNoTracking()
            .Include(x => x.Wallet)
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        // Get what came into the savings wallets and what was taken out
        List<SavingsMovement> movements = await dbContext.GetSavingsMovementsAsync(
            userContext.UserId,
            month,
            cancellationToken);

        List<SavingsContributionSummaryResponse> summaries =
            [.. contributions
                .Select(x => MapContribution(x, month.Start, movements.Find(m => m.WalletId == x.WalletId)))
                .OrderBy(x => x.Wallet.Name)];

        return new MonthlyContributionsResponse(month.Start, summaries, GetTotals(summaries));
    }

    private static SavingsContributionSummaryResponse MapContribution(
        SavingsContribution contribution,
        DateOnly month,
        SavingsMovement? movement)
    {
        decimal amount = contribution.GetAmount(month)!.Amount;
        decimal contributed = movement?.Contributed ?? 0m;

        return new SavingsContributionSummaryResponse(
            contribution.Id,
            new SavingsContributionWalletResponse(
                contribution.WalletId,
                contribution.Wallet.Name,
                contribution.Wallet.Purpose,
                contribution.Wallet.Icon.Value,
                contribution.Wallet.Color),
            contribution.Currency.Code,
            amount,
            contributed,
            amount - contributed,
            movement?.Withdrawn ?? 0m,
            contribution.StartMonth,
            contribution.LastMonth,
            [.. contribution.Amounts
                .OrderBy(x => x.FromMonth)
                .Select(x => new SavingsContributionAmountResponse(x.FromMonth, x.Amount.Amount))]);
    }

    private static List<SavingsContributionTotalResponse> GetTotals(
        List<SavingsContributionSummaryResponse> contributions) =>
        [.. contributions
            .GroupBy(x => x.Currency)
            .Select(x => new SavingsContributionTotalResponse(
                x.Key,
                x.Sum(c => c.Amount),
                x.Sum(c => c.Contributed),
                x.Sum(c => c.Remaining),
                x.Sum(c => c.Withdrawn)))
            .OrderBy(x => x.Currency)];
}
```

`src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListQuery.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.GetList;

public sealed record GetSavingsContributionListQuery(DateOnly Month) : IQuery<MonthlyContributionsResponse>;
```

`src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.GetList;

internal sealed class GetSavingsContributionListValidator : AbstractValidator<GetSavingsContributionListQuery>
{
    public GetSavingsContributionListValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Month).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/SavingsContributions/GetList/MonthlyContributionsResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions.GetList;

public sealed record MonthlyContributionsResponse(
    DateOnly Month,
    IReadOnlyCollection<SavingsContributionSummaryResponse> Contributions,
    IReadOnlyCollection<SavingsContributionTotalResponse> Totals);

// Remaining is negative when more than expected was contributed. What was withdrawn doesn't reduce what was contributed
public sealed record SavingsContributionSummaryResponse(
    Guid SavingsContributionId,
    SavingsContributionWalletResponse Wallet,
    string Currency,
    decimal Amount,
    decimal Contributed,
    decimal Remaining,
    decimal Withdrawn,
    DateOnly StartMonth,
    DateOnly? LastMonth,
    IReadOnlyCollection<SavingsContributionAmountResponse> Amounts);

public sealed record SavingsContributionWalletResponse(
    Guid WalletId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    SavingsPurpose? Purpose,
    string Icon,
    string Color);

public sealed record SavingsContributionAmountResponse(
    DateOnly FromMonth,
    decimal Amount);

public sealed record SavingsContributionTotalResponse(
    string Currency,
    decimal Amount,
    decimal Contributed,
    decimal Remaining,
    decimal Withdrawn);
```

`src/Aurora.Coinly.Application/SavingsContributions/SavingsMovement.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions;

// What came into a savings wallet and what was taken out of it, both positive
internal sealed record SavingsMovement(
    Guid WalletId,
    SavingsPurpose? Purpose,
    Currency Currency,
    decimal Contributed,
    decimal Withdrawn);
```

`src/Aurora.Coinly.Application/SavingsContributions/SavingsMovementExtensions.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.SavingsContributions;

// Never stored: every query adds up the wallet history again
internal static class SavingsMovementExtensions
{
    // Only what is new savings: transfers from or to a daily wallet, and incomes that weren't voided. Initial balances,
    // adjustments and transfers between savings wallets don't count
    internal static async Task<List<SavingsMovement>> GetSavingsMovementsAsync(
        this ICoinlyDbContext dbContext,
        Guid userId,
        DateRange dateRange,
        CancellationToken cancellationToken) => await dbContext
            .Wallets
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.Type == WalletType.Savings)
            .SelectMany(
                x => x.Operations.Where(o =>
                    o.Date >= dateRange.Start &&
                    o.Date <= dateRange.End &&
                    ((o.Type == WalletHistoryType.Transfer && o.CounterpartWallet!.Type == WalletType.Daily) ||
                    (o.Type == WalletHistoryType.Income && dbContext.Transactions.Any(t =>
                        t.Id == o.TransactionId && t.Status != TransactionStatus.Voided)))),
                (wallet, operation) => new { wallet.Id, wallet.Purpose, operation.Amount.Currency, operation.Amount.Amount })
            .GroupBy(x => new { x.Id, x.Purpose, x.Currency })
            .Select(g => new SavingsMovement(
                g.Key.Id,
                g.Key.Purpose,
                g.Key.Currency,
                g.Sum(x => x.Amount > 0 ? x.Amount : 0),
                g.Sum(x => x.Amount < 0 ? -x.Amount : 0)))
            .ToListAsync(cancellationToken);
}
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 790 tests, 0 fallos

- [x] Commit: `Compare the savings contributions of a month with what was contributed` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListHandler.cs
git add src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListQuery.cs
git add src/Aurora.Coinly.Application/SavingsContributions/GetList/GetSavingsContributionListValidator.cs
git add src/Aurora.Coinly.Application/SavingsContributions/GetList/MonthlyContributionsResponse.cs
git add src/Aurora.Coinly.Application/SavingsContributions/SavingsMovement.cs
git add src/Aurora.Coinly.Application/SavingsContributions/SavingsMovementExtensions.cs
git add test/Aurora.Coinly.Application.UnitTests/SavingsContributions/GetList/GetSavingsContributionListHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/SavingsContributions/GetList/GetSavingsContributionListValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/SavingsContributions/SavingsMovementExtensionsTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Compare the savings contributions of a month with what was contributed"
```

### Tarea 23: endpoints de aportes

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/EndpointTags.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/SavingsContributions/ChangeSavingsContributionAmount.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/SavingsContributions/CreateSavingsContribution.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/SavingsContributions/DiscardSavingsContribution.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/SavingsContributions/GetSavingsContributions.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/SavingsContributions/SetSavingsContributionLastMonth.cs`

COI-23. Sin tests propios, como en la tarea 13.

- [x] Implementar

`src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (cambios):

```diff
@@ -10,6 +10,7 @@
 @transactionId = <id de una transacción>
 @budgetId = <id de un presupuesto>
 @annualGoalId = <id de una meta anual>
+@contributionId = <id de un aporte de ahorro>
 @occasionalSubcategoryId = <id de una subcategoría ocasional>
 
 ### Login
@@ -507,6 +508,45 @@
 DELETE {{host}}/annualgoals/{{annualGoalId}}
 Authorization: Bearer {{token}}
 
+### Plan a monthly contribution to a savings wallet (in the currency of the wallet)
+POST {{host}}/contributions
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "walletId": "{{savingsWalletId}}",
+  "amount": 400.00,
+  "startMonth": "2026-12-01",
+  "lastMonth": null
+}
+
+### Contributions of a month, with what was contributed and withdrawn
+GET {{host}}/contributions?month=2026-12-01
+Authorization: Bearer {{token}}
+
+### Change the amount of a contribution from a month on
+PUT {{host}}/contributions/{{contributionId}}/amount
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "amount": 500.00,
+  "fromMonth": "2027-02-01"
+}
+
+### Set the last month of a contribution (null: no end)
+PUT {{host}}/contributions/{{contributionId}}/lastmonth
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "lastMonth": "2027-06-01"
+}
+
+### Delete a contribution (only if it didn't count in a past month)
+DELETE {{host}}/contributions/{{contributionId}}
+Authorization: Bearer {{token}}
+
 ### Dashboard
 GET {{host}}/dashboard
 Authorization: Bearer {{token}}
```

`src/Aurora.Coinly.Api/Endpoints/EndpointTags.cs` (cambios):

```diff
@@ -8,6 +8,7 @@
     internal const string Categories = "Categories";
     internal const string Dashboard = "Dashboard";
     internal const string PaymentMethods = "PaymentMethods";
+    internal const string SavingsContributions = "SavingsContributions";
     internal const string Users = "Users";
     internal const string Transactions = "Transactions";
     internal const string Wallets = "Wallets";
```

`src/Aurora.Coinly.Api/Endpoints/SavingsContributions/ChangeSavingsContributionAmount.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

namespace Aurora.Coinly.Api.Endpoints.SavingsContributions;

public sealed class ChangeSavingsContributionAmount : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "contributions/{id}/amount",
            async (
                Guid id,
                [FromBody] ChangeSavingsContributionAmountRequest request,
                ICommandHandler<ChangeSavingsContributionAmountCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ChangeSavingsContributionAmountCommand(id, request.Amount, request.FromMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ChangeSavingsContributionAmount")
            .WithTags(EndpointTags.SavingsContributions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record ChangeSavingsContributionAmountRequest(
        decimal Amount,
        DateOnly FromMonth);
}
```

`src/Aurora.Coinly.Api/Endpoints/SavingsContributions/CreateSavingsContribution.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.Create;

namespace Aurora.Coinly.Api.Endpoints.SavingsContributions;

public sealed class CreateSavingsContribution : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "contributions",
            async (
                [FromBody] CreateSavingsContributionRequest request,
                ICommandHandler<CreateSavingsContributionCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateSavingsContributionCommand(
                    request.WalletId,
                    request.Amount,
                    request.StartMonth,
                    request.LastMonth);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateSavingsContribution")
            .WithTags(EndpointTags.SavingsContributions)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateSavingsContributionRequest(
        Guid WalletId,
        decimal Amount,
        DateOnly StartMonth,
        DateOnly? LastMonth);
}
```

`src/Aurora.Coinly.Api/Endpoints/SavingsContributions/DiscardSavingsContribution.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.Discard;

namespace Aurora.Coinly.Api.Endpoints.SavingsContributions;

public sealed class DiscardSavingsContribution : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "contributions/{id}",
            async (
                Guid id,
                ICommandHandler<DiscardSavingsContributionCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new DiscardSavingsContributionCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("DiscardSavingsContribution")
            .WithTags(EndpointTags.SavingsContributions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/SavingsContributions/GetSavingsContributions.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.GetList;

namespace Aurora.Coinly.Api.Endpoints.SavingsContributions;

public sealed class GetSavingsContributions : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "contributions",
            async (
                [FromQuery(Name = "month")] DateOnly month,
                IQueryHandler<GetSavingsContributionListQuery, MonthlyContributionsResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetSavingsContributionListQuery(month);

                Result<MonthlyContributionsResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetSavingsContributions")
            .WithTags(EndpointTags.SavingsContributions)
            .Produces<MonthlyContributionsResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/SavingsContributions/SetSavingsContributionLastMonth.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

namespace Aurora.Coinly.Api.Endpoints.SavingsContributions;

public sealed class SetSavingsContributionLastMonth : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "contributions/{id}/lastmonth",
            async (
                Guid id,
                [FromBody] SetSavingsContributionLastMonthRequest request,
                ICommandHandler<SetSavingsContributionLastMonthCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new SetSavingsContributionLastMonthCommand(id, request.LastMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("SetSavingsContributionLastMonth")
            .WithTags(EndpointTags.SavingsContributions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record SetSavingsContributionLastMonthRequest(DateOnly? LastMonth);
}
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 790 tests, 0 fallos

- [x] Commit: `Expose the savings contribution endpoints` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Api/Aurora.Coinly.Api.http
git add src/Aurora.Coinly.Api/Endpoints/EndpointTags.cs
git add src/Aurora.Coinly.Api/Endpoints/SavingsContributions/ChangeSavingsContributionAmount.cs
git add src/Aurora.Coinly.Api/Endpoints/SavingsContributions/CreateSavingsContribution.cs
git add src/Aurora.Coinly.Api/Endpoints/SavingsContributions/DiscardSavingsContribution.cs
git add src/Aurora.Coinly.Api/Endpoints/SavingsContributions/GetSavingsContributions.cs
git add src/Aurora.Coinly.Api/Endpoints/SavingsContributions/SetSavingsContributionLastMonth.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Expose the savings contribution endpoints"
```

### Tarea 24: `ExpectedIncome`

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Domain/ExpectedIncomes/ExpectedIncome.cs`
- Crear: `src/Aurora.Coinly.Domain/ExpectedIncomes/ExpectedIncomeErrors.cs`
- Test (crear): `test/Aurora.Coinly.Domain.UnitTests/ExpectedIncomes/ExpectedIncomeTests.cs`
- Test (modificar): `test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs`

COI-24.1 y COI-24.5. No se ata a nada que se pueda archivar.

- [x] Escribir los tests

`test/Aurora.Coinly.Domain.UnitTests/ExpectedIncomes/ExpectedIncomeTests.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.UnitTests.ExpectedIncomes;

public class ExpectedIncomeTests : BaseTest
{
    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Money Amount = new(2500m, Currency.Usd);
    private static readonly DateOnly StartMonth = new(2026, 3, 1);
    private static readonly DateOnly Today = new(2026, 3, 15);
    private static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_Should_RepeatEveryMonthUntilItChangesOrEnds()
    {
        // Arrange
        var income = CreateIncome().Value;

        // Act
        income.ChangeAmount(2700m, StartMonth.AddMonths(2), Today, UtcNow);
        income.SetLastMonth(StartMonth.AddMonths(5), Today, UtcNow);

        // Assert
        income.UserId.Should().Be(UserId);
        income.Currency.Should().Be(Currency.Usd);
        income.CreatedOnUtc.Should().Be(UtcNow);
        income.GetAmount(StartMonth.AddMonths(-1)).Should().BeNull();
        income.GetAmount(StartMonth.AddMonths(1)).Should().Be(Amount);
        income.GetAmount(StartMonth.AddMonths(5))!.Amount.Should().Be(2700m);
        income.GetAmount(StartMonth.AddMonths(6)).Should().BeNull();
    }

    [Fact]
    public void Create_Should_Fail_WhenDataIsInvalid()
    {
        AssertFails(CreateIncome(0m), RecurringAmountErrors.InvalidAmount);
        AssertFails(CreateIncome(startMonth: StartMonth.AddMonths(-1)), RecurringAmountErrors.MonthInPast);
        AssertFails(CreateIncome(lastMonth: StartMonth.AddMonths(-1)), RecurringAmountErrors.LastMonthBeforeStart);
    }

    private static Result<ExpectedIncome> CreateIncome(
        decimal amount = 2500m,
        DateOnly? startMonth = null,
        DateOnly? lastMonth = null) => ExpectedIncome.Create(
            UserId,
            new Money(amount, Currency.Usd),
            startMonth ?? StartMonth,
            lastMonth,
            Today,
            UtcNow);

    private static void AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }
}
```

`test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs` (cambios):

```diff
@@ -2,6 +2,7 @@
 global using Aurora.Coinly.Domain.AnnualGoals;
 global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
+global using Aurora.Coinly.Domain.ExpectedIncomes;
 global using Aurora.Coinly.Domain.Methods;
 global using Aurora.Coinly.Domain.SavingsContributions;
 global using Aurora.Coinly.Domain.Shared;
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Domain.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Domain/ExpectedIncomes/ExpectedIncome.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.ExpectedIncomes;

// What a person expects to receive every month in one currency, adding up all its sources
public sealed class ExpectedIncome : RecurringAmount
{
    private ExpectedIncome() { } // EF Core

    private ExpectedIncome(
        Guid id,
        Guid userId,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateTime createdOnUtc) : base(id, userId, amount, startMonth, lastMonth, createdOnUtc)
    {
    }

    public static Result<ExpectedIncome> Create(
        Guid userId,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateOnly today,
        DateTime createdOnUtc)
    {
        var income = new ExpectedIncome(
            Guid.NewGuid(),
            userId,
            amount,
            startMonth,
            lastMonth,
            createdOnUtc);

        BaseError? error = income.ValidateCreation(today);

        return error is null ? income : Result.Fail<ExpectedIncome>(error);
    }

    // It isn't tied to anything that can be archived
    protected override BaseError? ValidateTarget() => null;
}
```

`src/Aurora.Coinly.Domain/ExpectedIncomes/ExpectedIncomeErrors.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Domain.ExpectedIncomes;

public static class ExpectedIncomeErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "ExpectedIncome.NotFound",
        "The expected income with the specified identifier was not found");

    public static readonly BaseError AlreadyExists = BaseError.Conflict(
        "ExpectedIncome.AlreadyExists",
        "There is already an expected income in that currency in those months");
}
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 792 tests, 0 fallos

- [x] Commit: `Add the expected monthly income` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Domain/ExpectedIncomes/ExpectedIncome.cs
git add src/Aurora.Coinly.Domain/ExpectedIncomes/ExpectedIncomeErrors.cs
git add test/Aurora.Coinly.Domain.UnitTests/ExpectedIncomes/ExpectedIncomeTests.cs
git add test/Aurora.Coinly.Domain.UnitTests/GlobalUsings.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Add the expected monthly income"
```

### Tarea 25: crear, cambiar, terminar, eliminar y listar el ingreso esperado

**Skill:** `create-feature` y `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountCommand.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountHandler.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountValidator.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeCommand.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeHandler.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeValidator.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeCommand.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeHandler.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeValidator.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/GetList/ExpectedIncomeSummaryResponse.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListHandler.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListQuery.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListValidator.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthCommand.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthHandler.cs`
- Crear: `src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthValidator.cs`
- Modificar: `src/Aurora.Coinly.Application/GlobalUsings.cs`
- Crear: `src/Aurora.Coinly.Infrastructure/Configurations/ExpectedIncomeConfiguration.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Create/CreateExpectedIncomeHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Create/CreateExpectedIncomeValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Discard/DiscardExpectedIncomeHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ExpectedIncomeCommandData.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/GetList/GetExpectedIncomeListHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/GetList/GetExpectedIncomeListValidatorTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthValidatorTests.cs`
- Test (modificar): `test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs`

COI-24.1 y COI-24.5. El cruce de meses solo se compara dentro de la misma moneda.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.ChangeAmount;

public sealed class ChangeExpectedIncomeAmountHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ChangeExpectedIncomeAmountHandler _handler;

    public ChangeExpectedIncomeAmountHandlerTests()
    {
        _userContext.UserId.Returns(ExpectedIncomeCommandData.UserId);
        _dateTimeService.UtcNow.Returns(ExpectedIncomeCommandData.UtcNow);
        _dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _handler = new ChangeExpectedIncomeAmountHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeAmountFromThatMonth_When_IncomeIsOwn()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.UserId);

        // Act
        Result result = await ChangeAmount(income, ExpectedIncomeCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        income.GetAmount(ExpectedIncomeCommandData.Month(4))!.Amount.Should().Be(400m);
        income.GetAmount(ExpectedIncomeCommandData.Month(5))!.Amount.Should().Be(450m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_MonthHasPassed()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.UserId);

        // Act
        Result result = await ChangeAmount(income, ExpectedIncomeCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.MonthInPast);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_IncomeBelongsToOtherUser()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.OtherUserId);

        // Act
        Result result = await ChangeAmount(income, ExpectedIncomeCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(ExpectedIncomeErrors.NotFound);
        income.Amounts.Should().ContainSingle();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private ExpectedIncome SeedIncome(Guid userId)
    {
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(
            userId,
            startMonth: ExpectedIncomeCommandData.Month(1));
        _dbContext.Seed(c => c.ExpectedIncomes, income);

        return income;
    }

    private Task<Result> ChangeAmount(ExpectedIncome income, DateOnly fromMonth) =>
        _handler.Handle(new ChangeExpectedIncomeAmountCommand(income.Id, 450m, fromMonth), CancellationToken.None);
}
```

`test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.ChangeAmount;

public sealed class ChangeExpectedIncomeAmountValidatorTests
{
    private static readonly ChangeExpectedIncomeAmountCommand ValidCommand = new(Guid.NewGuid(), 450m, ExpectedIncomeCommandData.Month(5));

    private readonly ChangeExpectedIncomeAmountValidator _validator;

    public ChangeExpectedIncomeAmountValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _validator = new ChangeExpectedIncomeAmountValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { FromMonth = ExpectedIncomeCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(ChangeExpectedIncomeAmountCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Create/CreateExpectedIncomeHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.Create;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.Create;

public sealed class CreateExpectedIncomeHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateExpectedIncomeHandler _handler;

    public CreateExpectedIncomeHandlerTests()
    {
        _userContext.UserId.Returns(ExpectedIncomeCommandData.UserId);
        _dateTimeService.UtcNow.Returns(ExpectedIncomeCommandData.UtcNow);
        _dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _handler = new CreateExpectedIncomeHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_AddIncome_When_TheOthersAreInOtherCurrencyOrOfOtherUser()
    {
        // Arrange
        _dbContext.Seed(
            c => c.ExpectedIncomes,
            ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId, currencyCode: "EUR"),
            ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.OtherUserId));

        // Act
        Result<Guid> result = await Create(ExpectedIncomeCommandData.Month(3));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.ExpectedIncomes.Received(1).Add(Arg.Is<ExpectedIncome>(x =>
            x.Id == result.Value &&
            x.UserId == ExpectedIncomeCommandData.UserId &&
            x.GetAmount(ExpectedIncomeCommandData.Month(3)) == new Money(2500m, Currency.Usd)));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_MonthsOverlapInTheSameCurrency()
    {
        // Arrange
        _dbContext.Seed(c => c.ExpectedIncomes, ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId));

        // Act
        Result<Guid> result = await Create(ExpectedIncomeCommandData.Month(3));

        // Assert
        await AssertFails(result, ExpectedIncomeErrors.AlreadyExists);
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_MonthHasPassed()
    {
        // Arrange
        _dbContext.Seed(c => c.ExpectedIncomes);

        // Act
        Result<Guid> result = await Create(ExpectedIncomeCommandData.Month(2));

        // Assert
        await AssertFails(result, RecurringAmountErrors.MonthInPast);
    }

    private Task<Result<Guid>> Create(DateOnly startMonth) =>
        _handler.Handle(new CreateExpectedIncomeCommand("USD", 2500m, startMonth, null), CancellationToken.None);

    private async Task AssertFails(Result<Guid> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Create/CreateExpectedIncomeValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.Create;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.Create;

public sealed class CreateExpectedIncomeValidatorTests
{
    private static readonly CreateExpectedIncomeCommand ValidCommand = new(
        "USD",
        2500m,
        ExpectedIncomeCommandData.Month(3),
        null);

    private readonly CreateExpectedIncomeValidator _validator;

    public CreateExpectedIncomeValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _validator = new CreateExpectedIncomeValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { CurrencyCode = "XXX" }, false);
        AssertValidity(ValidCommand with { Amount = 0m }, false);
        AssertValidity(ValidCommand with { StartMonth = ExpectedIncomeCommandData.Month(1, 2032) }, false);
        AssertValidity(ValidCommand with { LastMonth = ExpectedIncomeCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(CreateExpectedIncomeCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Discard/DiscardExpectedIncomeHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.Discard;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.Discard;

public sealed class DiscardExpectedIncomeHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DiscardExpectedIncomeHandler _handler;

    public DiscardExpectedIncomeHandlerTests()
    {
        _userContext.UserId.Returns(ExpectedIncomeCommandData.UserId);
        _dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _handler = new DiscardExpectedIncomeHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_RemoveIncome_When_ItStartedThisMonth()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.UserId, startMonth: 3);

        // Act
        Result result = await Discard(income);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.ExpectedIncomes.Received(1).Remove(income);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_ItAlreadyCountedInAPastMonth()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.UserId, startMonth: 2);

        // Act
        Result result = await Discard(income);

        // Assert
        await AssertFails(result, RecurringAmountErrors.AlreadyStarted);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_IncomeBelongsToOtherUser()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.OtherUserId, startMonth: 3);

        // Act
        Result result = await Discard(income);

        // Assert
        await AssertFails(result, ExpectedIncomeErrors.NotFound);
    }

    private ExpectedIncome SeedIncome(Guid userId, int startMonth)
    {
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(
            userId,
            startMonth: ExpectedIncomeCommandData.Month(startMonth));
        _dbContext.Seed(c => c.ExpectedIncomes, income);

        return income;
    }

    private Task<Result> Discard(ExpectedIncome income) =>
        _handler.Handle(new DiscardExpectedIncomeCommand(income.Id), CancellationToken.None);

    private async Task AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        _dbContext.ExpectedIncomes.DidNotReceive().Remove(Arg.Any<ExpectedIncome>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ExpectedIncomeCommandData.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes;

internal static class ExpectedIncomeCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);

    public static DateOnly Month(int month, int year = 2026) => new(year, month, 1);

    // Created in its own first month, so it can start before today
    public static ExpectedIncome GetIncome(
        Guid userId,
        decimal amount = 400m,
        DateOnly? startMonth = null,
        DateOnly? lastMonth = null,
        string currencyCode = "USD")
    {
        DateOnly start = startMonth ?? Month(3);

        return ExpectedIncome.Create(
            userId,
            new Money(amount, Currency.FromCode(currencyCode)),
            start,
            lastMonth,
            start,
            UtcNow).Value;
    }
}
```

`test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/GetList/GetExpectedIncomeListHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.GetList;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.GetList;

public sealed class GetExpectedIncomeListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetExpectedIncomeListHandler _handler;

    public GetExpectedIncomeListHandlerTests()
    {
        _userContext.UserId.Returns(ExpectedIncomeCommandData.UserId);
        _handler = new GetExpectedIncomeListHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ShowTheAmountOfThatMonth_When_ItIsInForce()
    {
        // Arrange: 2500 from March and 2700 from May; the euros end in April
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId, 2500m);
        income.ChangeAmount(
            2700m,
            ExpectedIncomeCommandData.Month(5),
            ExpectedIncomeCommandData.Today,
            ExpectedIncomeCommandData.UtcNow);
        _dbContext.Seed(
            c => c.ExpectedIncomes,
            income,
            ExpectedIncomeCommandData.GetIncome(
                ExpectedIncomeCommandData.UserId,
                100m,
                lastMonth: ExpectedIncomeCommandData.Month(4),
                currencyCode: "EUR"),
            ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.OtherUserId));

        // Act & Assert
        (await GetAmounts(2)).Should().BeEmpty();
        (await GetAmounts(4)).Should().Equal(("EUR", 100m), ("USD", 2500m));
        (await GetAmounts(5)).Should().Equal(("USD", 2700m));
        (await GetMonth(5)).Single().Amounts.Should().Equal(
            new ExpectedIncomeAmountResponse(ExpectedIncomeCommandData.Month(3), 2500m),
            new ExpectedIncomeAmountResponse(ExpectedIncomeCommandData.Month(5), 2700m));
    }

    private async Task<IEnumerable<(string Currency, decimal Amount)>> GetAmounts(int month) =>
        (await GetMonth(month)).Select(x => (x.Currency, x.Amount));

    private async Task<IReadOnlyCollection<ExpectedIncomeSummaryResponse>> GetMonth(int month) => (await _handler.Handle(
        new GetExpectedIncomeListQuery(new DateOnly(2026, month, 15)),
        CancellationToken.None)).Value;
}
```

`test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/GetList/GetExpectedIncomeListValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.GetList;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.GetList;

public sealed class GetExpectedIncomeListValidatorTests
{
    private readonly GetExpectedIncomeListValidator _validator;

    public GetExpectedIncomeListValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _validator = new GetExpectedIncomeListValidator(dateTimeService);
    }

    [Theory]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid) => _validator
        .Validate(new GetExpectedIncomeListQuery(ExpectedIncomeCommandData.Month(6, year)))
        .IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.SetLastMonth;

public sealed class SetExpectedIncomeLastMonthHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly SetExpectedIncomeLastMonthHandler _handler;

    public SetExpectedIncomeLastMonthHandlerTests()
    {
        _userContext.UserId.Returns(ExpectedIncomeCommandData.UserId);
        _dateTimeService.UtcNow.Returns(ExpectedIncomeCommandData.UtcNow);
        _dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _handler = new SetExpectedIncomeLastMonthHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_SetLastMonth_When_IncomeIsOwn()
    {
        // Arrange
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId);
        _dbContext.Seed(c => c.ExpectedIncomes, income);

        // Act
        Result result = await SetLastMonth(income, ExpectedIncomeCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        income.LastMonth.Should().Be(ExpectedIncomeCommandData.Month(6));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_ItReachesAnotherIncome()
    {
        // Arrange
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId, lastMonth: ExpectedIncomeCommandData.Month(5));
        ExpectedIncome nextIncome = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId, startMonth: ExpectedIncomeCommandData.Month(8));
        _dbContext.Seed(c => c.ExpectedIncomes, income, nextIncome);

        // Act
        Result result = await SetLastMonth(income, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(ExpectedIncomeErrors.AlreadyExists);
        income.LastMonth.Should().Be(ExpectedIncomeCommandData.Month(5));
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_LastMonthIsBeforeStart()
    {
        // Arrange
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId);
        _dbContext.Seed(c => c.ExpectedIncomes, income);

        // Act
        Result result = await SetLastMonth(income, ExpectedIncomeCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.LastMonthBeforeStart);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_IncomeBelongsToOtherUser()
    {
        // Arrange
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.OtherUserId);
        _dbContext.Seed(c => c.ExpectedIncomes, income);

        // Act
        Result result = await SetLastMonth(income, ExpectedIncomeCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(ExpectedIncomeErrors.NotFound);
        income.LastMonth.Should().BeNull();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Task<Result> SetLastMonth(ExpectedIncome income, DateOnly? lastMonth) =>
        _handler.Handle(new SetExpectedIncomeLastMonthCommand(income.Id, lastMonth), CancellationToken.None);
}
```

`test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.SetLastMonth;

public sealed class SetExpectedIncomeLastMonthValidatorTests
{
    private static readonly SetExpectedIncomeLastMonthCommand ValidCommand = new(Guid.NewGuid(), ExpectedIncomeCommandData.Month(6));

    private readonly SetExpectedIncomeLastMonthValidator _validator;

    public SetExpectedIncomeLastMonthValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _validator = new SetExpectedIncomeLastMonthValidator(dateTimeService);
    }

    [Fact]
    public void Should_RejectInvalidData()
    {
        AssertValidity(ValidCommand, true);
        AssertValidity(ValidCommand with { LastMonth = null }, true);
        AssertValidity(ValidCommand with { Id = Guid.Empty }, false);
        AssertValidity(ValidCommand with { LastMonth = ExpectedIncomeCommandData.Month(1, 2032) }, false);
    }

    private void AssertValidity(SetExpectedIncomeLastMonthCommand command, bool isValid) =>
        _validator.Validate(command).IsValid.Should().Be(isValid);
}
```

`test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs` (cambios):

```diff
@@ -6,6 +6,7 @@
 global using Aurora.Coinly.Domain.AnnualGoals;
 global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
+global using Aurora.Coinly.Domain.ExpectedIncomes;
 global using Aurora.Coinly.Domain.Methods;
 global using Aurora.Coinly.Domain.SavingsContributions;
 global using Aurora.Coinly.Domain.Shared;
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs` (cambios):

```diff
@@ -6,6 +6,7 @@
     DbSet<Budget> Budgets { get; }
     DbSet<Category> Categories { get; }
     DbSet<Subcategory> Subcategories { get; }
+    DbSet<ExpectedIncome> ExpectedIncomes { get; }
     DbSet<MonthlySummary> MonthlySummaries { get; }
     DbSet<PaymentMethod> PaymentMethods { get; }
     DbSet<SavingsContribution> SavingsContributions { get; }
```

`src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

public sealed record ChangeExpectedIncomeAmountCommand(
    Guid Id,
    decimal Amount,
    DateOnly FromMonth) : ICommand;
```

`src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

internal sealed class ChangeExpectedIncomeAmountHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ChangeExpectedIncomeAmountCommand>
{
    public async Task<Result> Handle(
        ChangeExpectedIncomeAmountCommand command,
        CancellationToken cancellationToken)
    {
        // Get income
        ExpectedIncome? income = await dbContext
            .ExpectedIncomes
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (income is null)
        {
            return Result.Fail(ExpectedIncomeErrors.NotFound);
        }

        // Change amount
        Result result = income.ChangeAmount(
            command.Amount,
            command.FromMonth,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

internal sealed class ChangeExpectedIncomeAmountValidator : AbstractValidator<ChangeExpectedIncomeAmountCommand>
{
    public ChangeExpectedIncomeAmountValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.FromMonth).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.Create;

public sealed record CreateExpectedIncomeCommand(
    string CurrencyCode,
    decimal Amount,
    DateOnly StartMonth,
    DateOnly? LastMonth) : ICommand<Guid>;
```

`src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.Create;

internal sealed class CreateExpectedIncomeHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateExpectedIncomeCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateExpectedIncomeCommand command,
        CancellationToken cancellationToken)
    {
        // Create income
        Result<ExpectedIncome> result = ExpectedIncome.Create(
            userContext.UserId,
            new Money(command.Amount, Currency.FromCode(command.CurrencyCode)),
            command.StartMonth,
            command.LastMonth,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        ExpectedIncome income = result.Value;

        // Check that there is no other income in that currency in those months
        List<ExpectedIncome> incomes = await dbContext
            .ExpectedIncomes
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .ToListAsync(cancellationToken);

        if (incomes.Exists(x => x.Currency == income.Currency && x.Overlaps(command.StartMonth, command.LastMonth)))
        {
            return Result.Fail<Guid>(ExpectedIncomeErrors.AlreadyExists);
        }

        dbContext.ExpectedIncomes.Add(income);

        await dbContext.SaveChangesAsync(cancellationToken);

        return income.Id;
    }
}
```

`src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.Create;

internal sealed class CreateExpectedIncomeValidator : AbstractValidator<CreateExpectedIncomeCommand>
{
    public CreateExpectedIncomeValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.StartMonth).MustBeNearbyMonth(dateTimeService);

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.Discard;

public sealed record DiscardExpectedIncomeCommand(Guid Id) : ICommand;
```

`src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.Discard;

internal sealed class DiscardExpectedIncomeHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<DiscardExpectedIncomeCommand>
{
    public async Task<Result> Handle(
        DiscardExpectedIncomeCommand command,
        CancellationToken cancellationToken)
    {
        // Get income
        ExpectedIncome? income = await dbContext
            .ExpectedIncomes
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (income is null)
        {
            return Result.Fail(ExpectedIncomeErrors.NotFound);
        }

        // Discard income
        Result result = income.Discard(dateTimeService.Today);

        if (!result.IsSuccessful)
        {
            return result;
        }

        // Really deleted: it never counted in a past month
        dbContext.ExpectedIncomes.Remove(income);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.Discard;

internal sealed class DiscardExpectedIncomeValidator : AbstractValidator<DiscardExpectedIncomeCommand>
{
    public DiscardExpectedIncomeValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
```

`src/Aurora.Coinly.Application/ExpectedIncomes/GetList/ExpectedIncomeSummaryResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.GetList;

public sealed record ExpectedIncomeSummaryResponse(
    Guid ExpectedIncomeId,
    string Currency,
    decimal Amount,
    DateOnly StartMonth,
    DateOnly? LastMonth,
    IReadOnlyCollection<ExpectedIncomeAmountResponse> Amounts);

public sealed record ExpectedIncomeAmountResponse(
    DateOnly FromMonth,
    decimal Amount);
```

`src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.GetList;

internal sealed class GetExpectedIncomeListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetExpectedIncomeListQuery, IReadOnlyCollection<ExpectedIncomeSummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<ExpectedIncomeSummaryResponse>>> Handle(
        GetExpectedIncomeListQuery query,
        CancellationToken cancellationToken)
    {
        var month = DateRange.OfMonth(query.Month);

        // Get the incomes in force that month
        List<ExpectedIncome> incomes = await dbContext
            .ExpectedIncomes
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        List<ExpectedIncomeSummaryResponse> response =
            [.. incomes
                .Select(x => MapIncome(x, month.Start))
                .OrderBy(x => x.Currency)];

        return response;
    }

    private static ExpectedIncomeSummaryResponse MapIncome(ExpectedIncome income, DateOnly month) => new(
        income.Id,
        income.Currency.Code,
        income.GetAmount(month)!.Amount,
        income.StartMonth,
        income.LastMonth,
        [.. income.Amounts
            .OrderBy(x => x.FromMonth)
            .Select(x => new ExpectedIncomeAmountResponse(x.FromMonth, x.Amount.Amount))]);
}
```

`src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListQuery.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.GetList;

public sealed record GetExpectedIncomeListQuery(DateOnly Month) : IQuery<IReadOnlyCollection<ExpectedIncomeSummaryResponse>>;
```

`src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.GetList;

internal sealed class GetExpectedIncomeListValidator : AbstractValidator<GetExpectedIncomeListQuery>
{
    public GetExpectedIncomeListValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Month).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthCommand.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

public sealed record SetExpectedIncomeLastMonthCommand(
    Guid Id,
    DateOnly? LastMonth) : ICommand;
```

`src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthHandler.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

internal sealed class SetExpectedIncomeLastMonthHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<SetExpectedIncomeLastMonthCommand>
{
    public async Task<Result> Handle(
        SetExpectedIncomeLastMonthCommand command,
        CancellationToken cancellationToken)
    {
        // Get income
        ExpectedIncome? income = await dbContext
            .ExpectedIncomes
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (income is null)
        {
            return Result.Fail(ExpectedIncomeErrors.NotFound);
        }

        // Making it longer can't reach the months of another income in the same currency
        List<ExpectedIncome> otherIncomes = await dbContext
            .ExpectedIncomes
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId && x.Id != income.Id)
            .ToListAsync(cancellationToken);

        if (otherIncomes.Exists(x => x.Currency == income.Currency && x.Overlaps(income.StartMonth, command.LastMonth)))
        {
            return Result.Fail(ExpectedIncomeErrors.AlreadyExists);
        }

        // Set last month
        Result result = income.SetLastMonth(command.LastMonth, dateTimeService.Today, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

`src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

internal sealed class SetExpectedIncomeLastMonthValidator : AbstractValidator<SetExpectedIncomeLastMonthCommand>
{
    public SetExpectedIncomeLastMonthValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/GlobalUsings.cs` (cambios):

```diff
@@ -8,6 +8,7 @@
 global using Aurora.Coinly.Domain.AnnualGoals;
 global using Aurora.Coinly.Domain.Budgets;
 global using Aurora.Coinly.Domain.Categories;
+global using Aurora.Coinly.Domain.ExpectedIncomes;
 global using Aurora.Coinly.Domain.Methods;
 global using Aurora.Coinly.Domain.SavingsContributions;
 global using Aurora.Coinly.Domain.Shared;
```

`src/Aurora.Coinly.Infrastructure/Configurations/ExpectedIncomeConfiguration.cs` (nuevo):

```csharp
using Aurora.Coinly.Domain.ExpectedIncomes;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class ExpectedIncomeConfiguration : IEntityTypeConfiguration<ExpectedIncome>
{
    public void Configure(EntityTypeBuilder<ExpectedIncome> builder) =>
        builder.ConfigureRecurringAmount("expected_incomes", "expected_income_amounts", "ExpectedIncomeId");
}
```

`src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs` (cambios):

```diff
@@ -2,6 +2,7 @@
 using Aurora.Coinly.Domain.AnnualGoals;
 using Aurora.Coinly.Domain.Budgets;
 using Aurora.Coinly.Domain.Categories;
+using Aurora.Coinly.Domain.ExpectedIncomes;
 using Aurora.Coinly.Domain.Methods;
 using Aurora.Coinly.Domain.SavingsContributions;
 using Aurora.Coinly.Domain.Summary;
@@ -21,6 +22,7 @@
     public DbSet<Budget> Budgets { get; set; } = null!;
     public DbSet<Category> Categories { get; set; } = null!;
     public DbSet<Subcategory> Subcategories { get; set; } = null!;
+    public DbSet<ExpectedIncome> ExpectedIncomes { get; set; } = null!;
     public DbSet<MonthlySummary> MonthlySummaries { get; set; } = null!;
     public DbSet<PaymentMethod> PaymentMethods { get; set; } = null!;
     public DbSet<SavingsContribution> SavingsContributions { get; set; } = null!;
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 813 tests, 0 fallos

- [x] Commit: `Create, change, end, discard and list the expected income` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountCommand.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountHandler.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountValidator.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeCommand.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeHandler.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/Create/CreateExpectedIncomeValidator.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeCommand.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeHandler.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/Discard/DiscardExpectedIncomeValidator.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/GetList/ExpectedIncomeSummaryResponse.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListHandler.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListQuery.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/GetList/GetExpectedIncomeListValidator.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthCommand.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthHandler.cs
git add src/Aurora.Coinly.Application/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthValidator.cs
git add src/Aurora.Coinly.Application/GlobalUsings.cs
git add src/Aurora.Coinly.Infrastructure/Configurations/ExpectedIncomeConfiguration.cs
git add src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs
git add test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ChangeAmount/ChangeExpectedIncomeAmountValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Create/CreateExpectedIncomeHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Create/CreateExpectedIncomeValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/Discard/DiscardExpectedIncomeHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/ExpectedIncomeCommandData.cs
git add test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/GetList/GetExpectedIncomeListHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/GetList/GetExpectedIncomeListValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/ExpectedIncomes/SetLastMonth/SetExpectedIncomeLastMonthValidatorTests.cs
git add test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Create, change, end, discard and list the expected income"
```

### Tarea 26: ver el plan del mes

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanHandler.cs`
- Crear: `src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanQuery.cs`
- Crear: `src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanValidator.cs`
- Crear: `src/Aurora.Coinly.Application/MonthlyPlan/Get/MonthlyPlanResponse.cs`
- Crear: `src/Aurora.Coinly.Application/MonthlyPlan/Get/PlanEntry.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/MonthlyPlan/Get/GetMonthlyPlanHandlerTests.cs`
- Test (crear): `test/Aurora.Coinly.Application.UnitTests/MonthlyPlan/Get/GetMonthlyPlanValidatorTests.cs`

COI-24.2, COI-24.3 y COI-24.4. Reutiliza `GetSpendingAsync`, `MonthlySpending` y `GetSavingsMovementsAsync`, así que no puede dar cifras distintas de las listas.

- [x] Escribir los tests

`test/Aurora.Coinly.Application.UnitTests/MonthlyPlan/Get/GetMonthlyPlanHandlerTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.MonthlyPlan.Get;
using Aurora.Coinly.Application.UnitTests.AnnualGoals;
using Aurora.Coinly.Application.UnitTests.Budgets;
using Aurora.Coinly.Application.UnitTests.ExpectedIncomes;
using Aurora.Coinly.Application.UnitTests.SavingsContributions;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.MonthlyPlan.Get;

public sealed class GetMonthlyPlanHandlerTests
{
    private static readonly Guid UserId = BudgetCommandData.UserId;
    private static readonly DateOnly March = new(2026, 3, 10);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly Subcategory _internet = BudgetCommandData.GetSubcategory(UserId, BudgetType.Fixed, "Internet");
    private readonly Subcategory _groceries = BudgetCommandData.GetSubcategory(UserId);
    private readonly Subcategory _travel = AnnualGoalCommandData.GetSubcategory(UserId);
    private readonly Wallet _bank = SavingsContributionCommandData.GetWallet(UserId, null, "Banco", 9000m);
    private readonly Wallet _emergency = SavingsContributionCommandData.GetWallet(UserId);
    private readonly Wallet _occasional = SavingsContributionCommandData.GetWallet(UserId, SavingsPurpose.OccasionalExpenses, "Ocasionales");
    private readonly GetMonthlyPlanHandler _handler;

    public GetMonthlyPlanHandlerTests()
    {
        _userContext.UserId.Returns(UserId);
        _dbContext.Seed(c => c.AnnualGoals);
        _dbContext.Seed(c => c.Budgets);
        _dbContext.Seed(c => c.ExpectedIncomes);
        _dbContext.Seed(c => c.SavingsContributions);
        _dbContext.Seed(c => c.Transactions);
        _dbContext.Seed(c => c.Wallets, _bank, _emergency, _occasional);
        _handler = new GetMonthlyPlanHandler(_dbContext, _userContext);
    }

    [Theory]
    [InlineData(2500, 200)]
    [InlineData(2000, -300)]
    public async Task Should_ReturnWhatIsLeft_When_ThereIsAnExpectedIncome(int income, int available)
    {
        // Arrange: 800 fixed, 900 variable, 200 for occasional expenses and 400 of savings
        SeedPlan(income);

        // Act
        CurrencyPlanResponse plan = (await GetMonth(3)).Currencies.Should().ContainSingle().Which;

        // Assert
        plan.Should().Be(new CurrencyPlanResponse(
            "USD",
            new PlannedIncomeResponse(income, 0m),
            new PlannedPartResponse(800m, 0m),
            new PlannedPartResponse(900m, 0m),
            new PlannedPartResponse(200m, 0m),
            new PlannedPartResponse(400m, 0m),
            0m,
            0m,
            available));
    }

    [Fact]
    public async Task Should_ReturnWhatHappenedNextToEachPart()
    {
        // Arrange
        SeedPlan(2500m);
        Transfer(_bank, _occasional, 150m);
        Transfer(_bank, _emergency, 300m);
        Transfer(_emergency, _bank, 50m);
        Subcategory unbudgeted = BudgetCommandData.GetSubcategory(UserId, name: "Tiendas");
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPaidTransaction(
                TransactionCommandData.GetSubcategory(UserId, TransactionType.Income),
                March,
                2400m),
            TransactionCommandData.GetPendingExpense(_internet, March, 45m),
            TransactionCommandData.GetPaidTransaction(_groceries, March, 120m),
            TransactionCommandData.GetPendingExpense(_travel, March, 700m),
            TransactionCommandData.GetPendingExpense(unbudgeted, March, 15m),
            TransactionCommandData.GetPlannedTransaction(_groceries, new DateOnly(2026, 3, 20)));

        // Act
        CurrencyPlanResponse plan = (await GetMonth(3)).Currencies.Single();

        // Assert
        plan.Should().Be(new CurrencyPlanResponse(
            "USD",
            new PlannedIncomeResponse(2500m, 2400m),
            new PlannedPartResponse(800m, 45m),
            new PlannedPartResponse(900m, 120m),
            new PlannedPartResponse(200m, 150m),
            new PlannedPartResponse(400m, 300m),
            15m,
            700m,
            200m));
    }

    [Fact]
    public async Task Should_CountAsSavings_When_WalletHadAContributionBeforeChangingItsPurpose()
    {
        // Arrange
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(_emergency);
        Transfer(_bank, _emergency, 300m);
        _emergency.Update(
            _emergency.Name,
            SavingsPurpose.OccasionalExpenses,
            false,
            _emergency.Icon,
            _emergency.Color,
            null,
            BudgetCommandData.UtcNow);
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        // Act
        CurrencyPlanResponse plan = (await GetMonth(3)).Currencies.Single();

        // Assert
        plan.Savings.Should().Be(new PlannedPartResponse(400m, 300m));
        plan.OccasionalContributions.Should().Be(new PlannedPartResponse(0m, 0m));
    }

    [Fact]
    public async Task Should_ReturnOnePlanPerCurrency_When_ThereAreSeveral()
    {
        // Arrange: no income is expected in euros
        SeedPlan(2500m);
        _dbContext.Seed(
            c => c.Budgets,
            BudgetCommandData.GetBudget(_internet, 800m),
            BudgetCommandData.GetBudget(_groceries, 30m, currencyCode: "EUR"));

        // Act
        MonthlyPlanResponse response = await GetMonth(3);

        // Assert
        response.Month.Should().Be(BudgetCommandData.Month(3));
        response.Currencies.Select(x => (x.Currency, x.VariableExpenses.Planned, x.Available)).Should().Equal(
            ("EUR", 30m, null),
            ("USD", 0m, 1100m));
    }

    [Fact]
    public async Task Should_UseTheAmountsInForceThatMonth()
    {
        // Arrange
        SeedPlan(2500m);

        // Act & Assert: only the annual goal existed before March
        (await GetMonth(2)).Currencies.Single().OccasionalContributions.Planned.Should().Be(200m);
        (await GetMonth(2)).Currencies.Single().Available.Should().BeNull();
        (await GetMonth(3, 2028)).Currencies.Single().Available.Should().Be(200m);
        (await GetMonth(3, 2025)).Currencies.Should().BeEmpty();
    }

    private void SeedPlan(decimal income)
    {
        _dbContext.Seed(c => c.ExpectedIncomes, ExpectedIncomeCommandData.GetIncome(UserId, income));
        _dbContext.Seed(
            c => c.Budgets,
            BudgetCommandData.GetBudget(_internet, 800m),
            BudgetCommandData.GetBudget(_groceries, 900m));
        _dbContext.Seed(c => c.AnnualGoals, AnnualGoalCommandData.GetAnnualGoal(_travel, 2400m));
        _dbContext.Seed(c => c.SavingsContributions, SavingsContributionCommandData.GetContribution(_emergency));
    }

    private static void Transfer(Wallet from, Wallet to, decimal amount) =>
        from.TransferTo(to, new Money(amount, Currency.Usd), March, BudgetCommandData.UtcNow);

    private async Task<MonthlyPlanResponse> GetMonth(int month, int year = 2026) =>
        (await _handler.Handle(new GetMonthlyPlanQuery(new DateOnly(year, month, 15)), CancellationToken.None)).Value;
}
```

`test/Aurora.Coinly.Application.UnitTests/MonthlyPlan/Get/GetMonthlyPlanValidatorTests.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.MonthlyPlan.Get;
using Aurora.Coinly.Application.UnitTests.Budgets;

namespace Aurora.Coinly.Application.UnitTests.MonthlyPlan.Get;

public sealed class GetMonthlyPlanValidatorTests
{
    private readonly GetMonthlyPlanValidator _validator;

    public GetMonthlyPlanValidatorTests()
    {
        IDateTimeService dateTimeService = Substitute.For<IDateTimeService>();
        dateTimeService.Today.Returns(BudgetCommandData.Today);
        _validator = new GetMonthlyPlanValidator(dateTimeService);
    }

    [Theory]
    [InlineData(2020, false)]
    [InlineData(2021, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void Should_AcceptOnlyNearbyYears(int year, bool isValid) =>
        _validator.Validate(new GetMonthlyPlanQuery(BudgetCommandData.Month(6, year))).IsValid.Should().Be(isValid);
}
```

- [x] Verlos fallar: `dotnet test --project test/Aurora.Coinly.Application.UnitTests` → no compila: `CS0234`, `CS0246`

- [x] Implementar

`src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanHandler.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.Budgets;
using Aurora.Coinly.Application.SavingsContributions;

namespace Aurora.Coinly.Application.MonthlyPlan.Get;

internal sealed class GetMonthlyPlanHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetMonthlyPlanQuery, MonthlyPlanResponse>
{
    public async Task<Result<MonthlyPlanResponse>> Handle(
        GetMonthlyPlanQuery query,
        CancellationToken cancellationToken)
    {
        var month = DateRange.OfMonth(query.Month);

        List<PlanEntry> entries =
        [
            .. await GetIncomeAsync(month, cancellationToken),
            .. await GetExpensesAsync(month, cancellationToken),
            .. await GetSavingsAsync(month, cancellationToken)
        ];

        return new MonthlyPlanResponse(
            month.Start,
            [.. entries
                .GroupBy(x => x.Currency.Code)
                .OrderBy(x => x.Key)
                .Select(x => MapCurrency(x.Key, x.ToLookup(entry => entry.Part)))]);
    }

    private async Task<IEnumerable<PlanEntry>> GetIncomeAsync(DateRange month, CancellationToken cancellationToken)
    {
        List<ExpectedIncome> expectedIncomes = await dbContext
            .ExpectedIncomes
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        // Every income recorded in the month, whatever wallet it went to
        List<PlanEntry> received = await dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId &&
                x.Status == TransactionStatus.Paid &&
                x.TransactionDate >= month.Start &&
                x.TransactionDate <= month.End &&
                x.Subcategory.Category.Type == TransactionType.Income)
            .GroupBy(x => x.Amount.Currency)
            .Select(g => new PlanEntry(PlanPart.Income, g.Key, null, g.Sum(x => x.Amount.Amount)))
            .ToListAsync(cancellationToken);

        return expectedIncomes
            .Select(x => new PlanEntry(PlanPart.Income, x.Currency, x.GetAmount(month.Start)!.Amount, 0m))
            .Concat(received);
    }

    private async Task<IEnumerable<PlanEntry>> GetExpensesAsync(DateRange month, CancellationToken cancellationToken)
    {
        List<Budget> budgets = await dbContext
            .Budgets
            .AsNoTracking()
            .Include(x => x.Subcategory)
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        List<AnnualGoal> goals = await dbContext
            .AnnualGoals
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        List<SubcategorySpending> spending = await dbContext.GetSpendingAsync(
            userContext.UserId,
            month,
            cancellationToken);

        var monthlySpending = MonthlySpending.Allocate(budgets, [.. goals.Select(x => x.SubcategoryId)], spending);

        return
        [
            .. budgets.Select(x => new PlanEntry(
                x.Type is BudgetType.Fixed ? PlanPart.FixedExpenses : PlanPart.VariableExpenses,
                x.Currency,
                x.GetAmount(month.Start)!.Amount,
                monthlySpending.GetSpent(x))),
            .. goals.Select(x => new PlanEntry(
                PlanPart.OccasionalContributions,
                x.Currency,
                x.GetContribution(month.Start)!.Amount,
                0m)),
            .. monthlySpending.Unbudgeted.Select(x => new PlanEntry(PlanPart.UnbudgetedSpending, x.Currency, null, x.Amount)),
            .. monthlySpending.Occasional.Select(x => new PlanEntry(PlanPart.OccasionalSpending, x.Currency, null, x.Amount))
        ];
    }

    private async Task<IEnumerable<PlanEntry>> GetSavingsAsync(DateRange month, CancellationToken cancellationToken)
    {
        List<SavingsContribution> contributions = await dbContext
            .SavingsContributions
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .InForceIn(month)
            .ToListAsync(cancellationToken);

        List<SavingsMovement> movements = await dbContext.GetSavingsMovementsAsync(
            userContext.UserId,
            month,
            cancellationToken);

        // A wallet with a contribution that month was for savings, even if it is for occasional expenses now
        var walletsWithContribution = contributions.Select(x => x.WalletId).ToHashSet();

        return contributions
            .Select(x => new PlanEntry(PlanPart.Savings, x.Currency, x.GetAmount(month.Start)!.Amount, 0m))
            .Concat(movements
                .Where(x => x.Contributed > 0)
                .Select(x => new PlanEntry(
                    x.Purpose is SavingsPurpose.OccasionalExpenses && !walletsWithContribution.Contains(x.WalletId)
                        ? PlanPart.OccasionalContributions
                        : PlanPart.Savings,
                    x.Currency,
                    null,
                    x.Contributed)));
    }

    private static CurrencyPlanResponse MapCurrency(string currency, ILookup<PlanPart, PlanEntry> entries)
    {
        decimal? expectedIncome = entries[PlanPart.Income]
            .Select(x => x.Planned)
            .FirstOrDefault(x => x is not null);

        PlannedPartResponse fixedExpenses = MapPart([.. entries[PlanPart.FixedExpenses]]);
        PlannedPartResponse variableExpenses = MapPart([.. entries[PlanPart.VariableExpenses]]);
        PlannedPartResponse occasionalContributions = MapPart([.. entries[PlanPart.OccasionalContributions]]);
        PlannedPartResponse savings = MapPart([.. entries[PlanPart.Savings]]);

        return new CurrencyPlanResponse(
            currency,
            new PlannedIncomeResponse(expectedIncome, entries[PlanPart.Income].Sum(x => x.Actual)),
            fixedExpenses,
            variableExpenses,
            occasionalContributions,
            savings,
            entries[PlanPart.UnbudgetedSpending].Sum(x => x.Actual),
            entries[PlanPart.OccasionalSpending].Sum(x => x.Actual),
            expectedIncome -
                fixedExpenses.Planned -
                variableExpenses.Planned -
                occasionalContributions.Planned -
                savings.Planned);
    }

    private static PlannedPartResponse MapPart(List<PlanEntry> entries) =>
        new(entries.Sum(x => x.Planned ?? 0m), entries.Sum(x => x.Actual));
}
```

`src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanQuery.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.MonthlyPlan.Get;

public sealed record GetMonthlyPlanQuery(DateOnly Month) : IQuery<MonthlyPlanResponse>;
```

`src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanValidator.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.MonthlyPlan.Get;

internal sealed class GetMonthlyPlanValidator : AbstractValidator<GetMonthlyPlanQuery>
{
    public GetMonthlyPlanValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Month).MustBeNearbyMonth(dateTimeService);
    }
}
```

`src/Aurora.Coinly.Application/MonthlyPlan/Get/MonthlyPlanResponse.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.MonthlyPlan.Get;

public sealed record MonthlyPlanResponse(
    DateOnly Month,
    IReadOnlyCollection<CurrencyPlanResponse> Currencies);

// Available is the expected income minus the four planned parts: negative when money is missing, and empty
// without an expected income. Unbudgeted and occasional spending are shown, but they don't reduce it
public sealed record CurrencyPlanResponse(
    string Currency,
    PlannedIncomeResponse Income,
    PlannedPartResponse FixedExpenses,
    PlannedPartResponse VariableExpenses,
    PlannedPartResponse OccasionalContributions,
    PlannedPartResponse Savings,
    decimal UnbudgetedSpending,
    decimal OccasionalSpending,
    decimal? Available);

public sealed record PlannedIncomeResponse(
    decimal? Planned,
    decimal Actual);

public sealed record PlannedPartResponse(
    decimal Planned,
    decimal Actual);
```

`src/Aurora.Coinly.Application/MonthlyPlan/Get/PlanEntry.cs` (nuevo):

```csharp
namespace Aurora.Coinly.Application.MonthlyPlan.Get;

// One amount of the plan: what was planned, what happened, or both. The response adds them up by currency and part
internal sealed record PlanEntry(
    PlanPart Part,
    Currency Currency,
    decimal? Planned,
    decimal Actual);

internal enum PlanPart
{
    Income,
    FixedExpenses,
    VariableExpenses,
    OccasionalContributions,
    Savings,
    UnbudgetedSpending,
    OccasionalSpending
}
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 823 tests, 0 fallos

- [x] Commit: `Show the plan of a month by currency with what is left` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanHandler.cs
git add src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanQuery.cs
git add src/Aurora.Coinly.Application/MonthlyPlan/Get/GetMonthlyPlanValidator.cs
git add src/Aurora.Coinly.Application/MonthlyPlan/Get/MonthlyPlanResponse.cs
git add src/Aurora.Coinly.Application/MonthlyPlan/Get/PlanEntry.cs
git add test/Aurora.Coinly.Application.UnitTests/MonthlyPlan/Get/GetMonthlyPlanHandlerTests.cs
git add test/Aurora.Coinly.Application.UnitTests/MonthlyPlan/Get/GetMonthlyPlanValidatorTests.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Show the plan of a month by currency with what is left"
```

### Tarea 27: endpoints del ingreso esperado y del plan

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/EndpointTags.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/ChangeExpectedIncomeAmount.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/CreateExpectedIncome.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/DiscardExpectedIncome.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/GetExpectedIncomes.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/SetExpectedIncomeLastMonth.cs`
- Crear: `src/Aurora.Coinly.Api/Endpoints/MonthlyPlan/GetMonthlyPlan.cs`

COI-24. Sin tests propios, como en la tarea 13.

- [x] Implementar

`src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (cambios):

```diff
@@ -11,6 +11,7 @@
 @budgetId = <id de un presupuesto>
 @annualGoalId = <id de una meta anual>
 @contributionId = <id de un aporte de ahorro>
+@expectedIncomeId = <id de un ingreso esperado>
 @occasionalSubcategoryId = <id de una subcategoría ocasional>
 
 ### Login
@@ -547,6 +548,49 @@
 DELETE {{host}}/contributions/{{contributionId}}
 Authorization: Bearer {{token}}
 
+### Set the expected monthly income in a currency
+POST {{host}}/expectedincomes
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "currencyCode": "USD",
+  "amount": 2500.00,
+  "startMonth": "2026-12-01",
+  "lastMonth": null
+}
+
+### Expected income of a month, by currency
+GET {{host}}/expectedincomes?month=2026-12-01
+Authorization: Bearer {{token}}
+
+### Change the expected income from a month on
+PUT {{host}}/expectedincomes/{{expectedIncomeId}}/amount
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "amount": 2700.00,
+  "fromMonth": "2027-02-01"
+}
+
+### Set the last month of an expected income (null: no end)
+PUT {{host}}/expectedincomes/{{expectedIncomeId}}/lastmonth
+Authorization: Bearer {{token}}
+Content-Type: application/json
+
+{
+  "lastMonth": "2027-06-01"
+}
+
+### Delete an expected income (only if it didn't count in a past month)
+DELETE {{host}}/expectedincomes/{{expectedIncomeId}}
+Authorization: Bearer {{token}}
+
+### Plan of a month, by currency
+GET {{host}}/plan?month=2026-12-01
+Authorization: Bearer {{token}}
+
 ### Dashboard
 GET {{host}}/dashboard
 Authorization: Bearer {{token}}
```

`src/Aurora.Coinly.Api/Endpoints/EndpointTags.cs` (cambios):

```diff
@@ -7,6 +7,8 @@
     internal const string Budgets = "Budgets";
     internal const string Categories = "Categories";
     internal const string Dashboard = "Dashboard";
+    internal const string ExpectedIncomes = "ExpectedIncomes";
+    internal const string MonthlyPlan = "MonthlyPlan";
     internal const string PaymentMethods = "PaymentMethods";
     internal const string SavingsContributions = "SavingsContributions";
     internal const string Users = "Users";
```

`src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/ChangeExpectedIncomeAmount.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

namespace Aurora.Coinly.Api.Endpoints.ExpectedIncomes;

public sealed class ChangeExpectedIncomeAmount : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "expectedincomes/{id}/amount",
            async (
                Guid id,
                [FromBody] ChangeExpectedIncomeAmountRequest request,
                ICommandHandler<ChangeExpectedIncomeAmountCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ChangeExpectedIncomeAmountCommand(id, request.Amount, request.FromMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ChangeExpectedIncomeAmount")
            .WithTags(EndpointTags.ExpectedIncomes)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record ChangeExpectedIncomeAmountRequest(
        decimal Amount,
        DateOnly FromMonth);
}
```

`src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/CreateExpectedIncome.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.Create;

namespace Aurora.Coinly.Api.Endpoints.ExpectedIncomes;

public sealed class CreateExpectedIncome : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "expectedincomes",
            async (
                [FromBody] CreateExpectedIncomeRequest request,
                ICommandHandler<CreateExpectedIncomeCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateExpectedIncomeCommand(
                    request.CurrencyCode,
                    request.Amount,
                    request.StartMonth,
                    request.LastMonth);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateExpectedIncome")
            .WithTags(EndpointTags.ExpectedIncomes)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateExpectedIncomeRequest(
        string CurrencyCode,
        decimal Amount,
        DateOnly StartMonth,
        DateOnly? LastMonth);
}
```

`src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/DiscardExpectedIncome.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.Discard;

namespace Aurora.Coinly.Api.Endpoints.ExpectedIncomes;

public sealed class DiscardExpectedIncome : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "expectedincomes/{id}",
            async (
                Guid id,
                ICommandHandler<DiscardExpectedIncomeCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new DiscardExpectedIncomeCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("DiscardExpectedIncome")
            .WithTags(EndpointTags.ExpectedIncomes)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/GetExpectedIncomes.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.GetList;

namespace Aurora.Coinly.Api.Endpoints.ExpectedIncomes;

public sealed class GetExpectedIncomes : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "expectedincomes",
            async (
                [FromQuery(Name = "month")] DateOnly month,
                IQueryHandler<GetExpectedIncomeListQuery, IReadOnlyCollection<ExpectedIncomeSummaryResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetExpectedIncomeListQuery(month);

                Result<IReadOnlyCollection<ExpectedIncomeSummaryResponse>> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetExpectedIncomes")
            .WithTags(EndpointTags.ExpectedIncomes)
            .Produces<IReadOnlyCollection<ExpectedIncomeSummaryResponse>>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

`src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/SetExpectedIncomeLastMonth.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

namespace Aurora.Coinly.Api.Endpoints.ExpectedIncomes;

public sealed class SetExpectedIncomeLastMonth : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "expectedincomes/{id}/lastmonth",
            async (
                Guid id,
                [FromBody] SetExpectedIncomeLastMonthRequest request,
                ICommandHandler<SetExpectedIncomeLastMonthCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new SetExpectedIncomeLastMonthCommand(id, request.LastMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("SetExpectedIncomeLastMonth")
            .WithTags(EndpointTags.ExpectedIncomes)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record SetExpectedIncomeLastMonthRequest(DateOnly? LastMonth);
}
```

`src/Aurora.Coinly.Api/Endpoints/MonthlyPlan/GetMonthlyPlan.cs` (nuevo):

```csharp
using Aurora.Coinly.Application.MonthlyPlan.Get;

namespace Aurora.Coinly.Api.Endpoints.MonthlyPlan;

public sealed class GetMonthlyPlan : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "plan",
            async (
                [FromQuery(Name = "month")] DateOnly month,
                IQueryHandler<GetMonthlyPlanQuery, MonthlyPlanResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetMonthlyPlanQuery(month);

                Result<MonthlyPlanResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetMonthlyPlan")
            .WithTags(EndpointTags.MonthlyPlan)
            .Produces<MonthlyPlanResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 823 tests, 0 fallos

- [x] Commit: `Expose the expected income and monthly plan endpoints` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Api/Aurora.Coinly.Api.http
git add src/Aurora.Coinly.Api/Endpoints/EndpointTags.cs
git add src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/ChangeExpectedIncomeAmount.cs
git add src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/CreateExpectedIncome.cs
git add src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/DiscardExpectedIncome.cs
git add src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/GetExpectedIncomes.cs
git add src/Aurora.Coinly.Api/Endpoints/ExpectedIncomes/SetExpectedIncomeLastMonth.cs
git add src/Aurora.Coinly.Api/Endpoints/MonthlyPlan/GetMonthlyPlan.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Expose the expected income and monthly plan endpoints"
```

### Tarea 28: migración `RedesignBudgets`

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignBudgets.Designer.cs`
- Crear: `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_RedesignBudgets.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs`

La genera `dotnet ef`, sin SQL a mano, y se confirma tal como sale. Espera una base sin categorías ni presupuestos y no lo comprueba (supuestos 2 y 24 del spec).

- [x] Generarla:

```bash
dotnet ef migrations add RedesignBudgets --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --output-dir Database/Migrations
```

- [x] Revisar el `Up` generado. EF avisa de una posible pérdida de datos, y es lo esperado:
  - elimina `budget_transactions`, `budget_periods` y las columnas `frequency` y `year` de `budgets`;
  - renombra `budgets.category_id` a `subcategory_id`, con su índice, y añade `start_month` y `last_month`;
  - añade `subcategories.budget_type`, opcional;
  - crea `annual_goals`, `savings_contributions`, `expected_incomes`, `budget_amounts`, `annual_goal_amounts`, `savings_contribution_amounts` y `expected_income_amounts`;
  - cada tabla de montos tiene un índice único por dueño y `from_month`, y las cuatro principales, un índice por `user_id`;
  - las relaciones con `subcategories` y `wallets` son `Restrict`;
  - ningún nombre lleva mayúsculas (`grep -n 'PK_' src/Aurora.Coinly.Infrastructure/Database/Migrations/*_RedesignBudgets.cs` → sin resultados).
- [x] Probarla en una base desechable, sin tocar los contenedores `Aurora.Coinly.*`. Los cuatro comandos `database update` terminan con `Done.`:

```bash
docker run -d --rm --name coinly-plan-check -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=coinlycheck -p 55432:5432 postgres:17
sleep 6
export ConnectionStrings__AuroraCoinlyConnection="Host=localhost;Port=55432;Database=coinlycheck;Username=postgres;Password=postgres"
for m in 20261225185109_RedesignTransactions RedesignBudgets 20261225185109_RedesignTransactions RedesignBudgets; do
  dotnet ef database update "$m" --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api
done
```

- [x] `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` → `No changes have been made to the model since the last migration.`
- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 823 tests, 0 fallos
- [x] Commit: `Add the migration of the budget redesign` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add src/Aurora.Coinly.Infrastructure/Database/Migrations/*_RedesignBudgets.cs
git add src/Aurora.Coinly.Infrastructure/Database/Migrations/*_RedesignBudgets.Designer.cs
git add src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Add the migration of the budget redesign"
```

### Tarea 29: documentación, rules y skills

**Skill:** —

**Ficheros:**
- Modificar: `.claude/rules/architecture-tests.md`
- Modificar: `.claude/rules/concurrency.md`
- Modificar: `.claude/rules/domain-events-outbox.md`
- Modificar: `.claude/rules/domain-model.md`
- Modificar: `.claude/rules/ef-core-queries.md`
- Modificar: `.claude/rules/startup-and-migrations.md`
- Modificar: `.claude/rules/unit-tests.md`
- Modificar: `.claude/skills/create-feature/SKILL.md`
- Modificar: `.claude/skills/create-feature/references/command-slice.md`
- Modificar: `.claude/skills/create-feature/references/query-slice.md`
- Modificar: `.claude/skills/domain-entity/SKILL.md`
- Modificar: `.claude/skills/domain-entity/references/aggregate-root.md`
- Modificar: `.claude/skills/domain-entity/references/ef-configuration.md`
- Modificar: `.claude/skills/domain-entity/references/value-objects.md`
- Modificar: `.claude/skills/unit-testing/SKILL.md`
- Modificar: `CLAUDE.md`
- Modificar: `README.md`

Quita lo que describía los presupuestos anteriores y recoge las decisiones que sirven para lo siguiente: `RecurringAmount`, el gasto calculado al consultar y el fin en el mismo guardado. El README también corrige la sección de categorías, que seguía hablando de grupos que ya no existen.

- [x] Actualizar la documentación

`.claude/rules/architecture-tests.md` (cambios):

```diff
@@ -26,12 +26,12 @@
 
 ## Scope
 
-The selectors see `BaseEntity` subclasses, `IDomainEvent` implementations, public static `*Errors` classes, `IValueObject` implementations, `ICommand*`/`IQuery*` implementations, `AbstractValidator<>` subclasses, `IDomainEventHandler<>` implementations and `IBaseEndpoint` implementations. Child entities (`WalletHistory`, `BudgetPeriod`, `BudgetTransaction`) and models are not checked.
+The selectors see `BaseEntity` subclasses, `IDomainEvent` implementations, public static `*Errors` classes, `IValueObject` implementations, `ICommand*`/`IQuery*` implementations, `AbstractValidator<>` subclasses, `IDomainEventHandler<>` implementations and `IBaseEndpoint` implementations. `BaseEntity` subclasses include the ones that inherit it through the abstract `RecurringAmount`, which is not selected itself. Child entities (`WalletHistory`, `AmountVersion`) and models are not checked.
 
 Value objects are selected by the marker they declare, not by inference, and `Records_Should_ImplementValueObject` is the completeness net that catches a record missing it. These tests use plain reflection with Shouldly instead of NetArchTest rules. When a new kind of record legitimately belongs in Domain without being a value object, exclude it in that test with a comment.
 
 Value objects need a private constructor and a `public static Create` returning `Result<T>`, with two exceptions listed at the top of `DomainLayerTests`: `Money` (`PositionalValueObjects`) is a positional record built with `new`, so it skips both checks, and `Currency` (`CatalogValueObjects`) is a closed catalog resolved through `FromCode`, so it skips the `Create` check. A new exception goes in one of those arrays with its reason.
 
-Domain events go in the `Events/` folder and namespace of their aggregate, as in `Users`; `Transactions` and `Budgets` still keep the namespace of the aggregate, and no test enforces either. Moving an event to another namespace changes the `$type` stored in `outbox_messages`, so pending rows of that event can no longer be deserialized.
+Domain events go in the `Events/` folder and namespace of their aggregate, as in `Users` and `Transactions`; no test enforces it. Moving an event to another namespace changes the `$type` stored in `outbox_messages`, so pending rows of that event can no longer be deserialized.
 
 `*Errors` classes expose `static readonly BaseError` fields whose code starts with `{Aggregate}.` (`WalletErrors.NotFound` → `Wallet.NotFound`). A parameterized error is a `public static` method returning `BaseError` (`TransactionErrors.InvalidPaymentDate(DateOnly)`); its code isn't checked, because the method would have to be invoked.
```

`.claude/rules/concurrency.md` (cambios):

```diff
@@ -33,6 +33,6 @@
 
 ## Known gap: the rest of the aggregates
 
-`Wallet`, `Transaction`, `Budget`, `MonthlySummary`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. It matters most in `Wallet`, whose balance is read, changed in memory and written back. Two simultaneous operations on the same wallet (two transfers, two payments) can lose one update, leaving a balance its `WalletHistory` doesn't explain. In `Transaction`, voiding or undoing the same payment twice at once can put the money back twice. Keep it in mind when adding an operation that moves money, and don't describe the balance as safe under concurrency.
+`Wallet`, `Transaction`, `Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`, `MonthlySummary`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. It matters most in `Wallet`, whose balance is read, changed in memory and written back. Two simultaneous operations on the same wallet (two transfers, two payments) can lose one update, leaving a balance its `WalletHistory` doesn't explain. In `Transaction`, voiding or undoing the same payment twice at once can put the money back twice. Keep it in mind when adding an operation that moves money, and don't describe the balance as safe under concurrency. Creating two budgets for the same subcategory at once can leave both in the same months, because the overlap is only checked in memory: queries show both, and the spending goes to one of them. The person fixes it by deleting the other.
 
 `ICoinlyDbContext` exposes no transactions: a handler's unit of work is its single `SaveChangesAsync`, which is atomic. Don't split one operation over two saves.
```

`.claude/rules/domain-events-outbox.md` (cambios):

```diff
@@ -21,11 +21,12 @@
 
 | Event | Raised when | Recalculates |
 |---|---|---|
-| `TransactionPaidEvent` | A transaction is registered as paid, confirmed or paid | The summary and the budget |
-| `TransactionUnpaidEvent` | A paid transaction is voided or its payment undone. Carries the payment date it had | The summary of that month and the budget |
-| `TransactionRecategorizedEvent` | A paid transaction moves to another category | The budget |
+| `TransactionPaidEvent` | A transaction is registered as paid, confirmed or paid | The summary |
+| `TransactionUnpaidEvent` | A paid transaction is voided or its payment undone. Carries the payment date it had | The summary of that month |
 
-Planning, discarding and voiding a pending transaction raise no event, because it counted nowhere. Neither do wallet transfers and balance adjustments, so they never reach the summary or the budgets. These effects are **eventually consistent**: the monthly summary and the budget lag the transaction by up to one job interval (60 s in `appsettings.Development.json`).
+Planning, discarding and voiding a pending transaction raise no event, because it counted nowhere. Neither do wallet transfers and balance adjustments, so they never reach the summary. This effect is **eventually consistent**: the monthly summary lags the transaction by up to one job interval (60 s in `appsettings.Development.json`).
+
+Budgets, goals, contributions and the plan of a month use no events: what was spent or set aside is added up on every query, so it is never late or wrong because of a failed message. Prefer this for a figure that can be calculated with one grouped query over a month or a year. Ending a budget when its subcategory is archived isn't an event either: it goes in the same save, because the next request may already depend on it.
 
 The `Users` events (`UserCreatedDomainEvent`, `UserPasswordChangedDomainEvent`, `UserTokenIssuedDomainEvent`, `UserTokenRevokedDomainEvent`) have no handlers yet: every refresh and password change writes outbox rows that the job marks processed without dispatching anything. Login loads the user with `AsNoTracking()` and adds the token directly, so its `UserTokenIssuedDomainEvent` never reaches the outbox; track the user there before adding a handler for that event.
 
@@ -34,7 +35,7 @@
 - An event handler builds a command and calls that command's handler (`ICommandHandler<TCommand>` injected); it holds no logic of its own. If the result fails it throws `AuroraCoinlyException`, so the job records the error.
 - A handler writes through its own scope's `DbContext`, outside the job's transaction, and commits on its own. Its writes stay even if a later message in the batch fails.
 - There is no `IUserContext` in the job: the `UserId` comes from the event, or from the transaction it points to.
-- **Recalculate, don't add or subtract.** `RecalculateMonthlySummaryCommand` adds up the paid transactions of the month again, for every currency, and `ReassignTransactionBudgetCommand` takes the transaction out of wherever it was and puts it in the budget it belongs to now, or in none. Both read the current state, so running one twice, late or out of order (paid and voided within the same minute) gives the same result, and the next event of a month repairs it if one failed. A new effect follows the same shape.
+- **Recalculate, don't add or subtract.** `RecalculateMonthlySummaryCommand` adds up the paid transactions of the month again, for every currency. It reads the current state, so running it twice, late or out of order (paid and voided within the same minute) gives the same result, and the next event of a month repairs it if one failed. A new effect follows the same shape.
 
 ## Delivery: one attempt, failures are recorded, not retried
 
```

`.claude/rules/domain-model.md` (cambios):

```diff
@@ -8,14 +8,14 @@
 
 ## Enums live in their owning aggregate folder
 
-Place enum types in `src/Aurora.Coinly.Domain/{Aggregate}/` next to the entity that owns them (`WalletType`, `SavingsPurpose`, `WalletHistoryType`, `TransactionStatus`, `BudgetFrequency`, `PaymentMethodType`), never in `Shared/`. `Shared/` is only for cross-aggregate value objects (`Money`, `Currency`, `Color`, `Icon`, `DateRange`).
+Place enum types in `src/Aurora.Coinly.Domain/{Aggregate}/` next to the entity that owns them (`WalletType`, `SavingsPurpose`, `WalletHistoryType`, `TransactionStatus`, `BudgetType`, `PaymentMethodType`), never in `Shared/`. `Shared/` is only for what several aggregates use: value objects (`Money`, `Currency`, `Color`, `Icon`, `DateRange`) and `RecurringAmount` with its `AmountVersion`.
 
 Enums are persisted as strings (`HasConversion<string>().HasMaxLength(40)`), so renaming a member is a data migration, and reordering is free. Adding a member needs no migration.
 
 ## Value objects
 
 - A value object is a `sealed record` that implements the marker `IValueObject`, with a private constructor (or a positional record, like `Money`) and a static factory. The architecture tests enforce all three, and fail for any public record in Domain (outside `Abstractions`, other than events) that lacks the marker.
-- A factory that validates returns `Result<T>` and never throws: `Color.Create`, `DateRange.Create`, `Email.Create` and `Password.Create` fail with errors from `ColorErrors`, `DateRangeErrors`, `EmailErrors` and `PasswordErrors`. Handlers check `IsSuccessful` and return the error, even when a validator already covers the input: the factory is the invariant, and not every command or query has a validator. Domain code that builds a value from input it controls (`BudgetPeriodService`, `MonthlySummary`) reads `.Value` directly. Validation lives in the factory, not the private constructor, because EF Core materializes owned types through that constructor. `Login` maps a malformed email, an unknown user, an inactive user and a wrong password all to `AuthenticationErrors.InvalidCredentials` (401), and runs `IPasswordHasher.VerifyDummy` when there's no hash to check, so neither the response nor its timing reveals which one failed.
+- A factory that validates returns `Result<T>` and never throws: `Color.Create`, `DateRange.Create`, `Email.Create` and `Password.Create` fail with errors from `ColorErrors`, `DateRangeErrors`, `EmailErrors` and `PasswordErrors`. Handlers check `IsSuccessful` and return the error, even when a validator already covers the input: the factory is the invariant, and not every command or query has a validator. Domain code that builds a value from input it controls (`DateRange.OfMonth`, `MonthlySummary`) reads `.Value` directly. Validation lives in the factory, not the private constructor, because EF Core materializes owned types through that constructor. `Login` maps a malformed email, an unknown user, an inactive user and a wrong password all to `AuthenticationErrors.InvalidCredentials` (401), and runs `IPasswordHasher.VerifyDummy` when there's no hash to check, so neither the response nor its timing reveals which one failed.
 - `IValueObject` is an empty marker, read by the architecture tests and by the outbox's `ValueObjectContractResolver`. Domain references no NuGet package (no Json.NET), so value objects carry no serializer attributes: the resolver lets Json.NET rebuild a value object that travels inside an outbox event (such as `Money` and its `Currency`) through its private constructor. No event raised today carries one. Keep that constructor's parameter names matching the properties (`code` → `Code`), since Json.NET binds them by name. See `domain-events-outbox.md`.
 - `Color` is free text up to `Color.MaxLength` (20): no hex check, no case change. The frontend decides what it means. It converts implicitly to `string`, which the in-memory mappings (a handler building its response, the older `ToModel()` extensions) use; `IQueryable` projections keep `x.Color.Value`, because EF Core translates the property access but not a user-defined conversion operator: in a `Where` it throws "could not be translated", and in a tracked `Select` it fails for projecting the owned entity without its owner. The same applies to `Email`.
 - `Email` (`Domain/Users/`) is stored trimmed and lowercased, up to `Email.MaxLength` (255), so the unique index on `users.email` is case-insensitive in practice. Look a user up with the value `Email.Create` returns (`x.Email.Value == email.Value`), never with the raw request string. `Value` is get-only (no `init`), so a `with` expression can't produce an unnormalized copy; EF Core and Json.NET set it through the private constructor. Like `Color`, it converts implicitly to `string` for in-memory mappings and claims.
@@ -29,7 +29,7 @@
 
 ## Archiving
 
-Nothing is deleted, except a planned transaction, which is discarded because it never happened (`DiscardTransactionHandler`). Categories, payment methods and wallets are archived (`IsArchived`, `ArchivedOnUtc`, `Archive`/`Reactivate`): `Archive` and every other mutator fail with `{Entity}Errors.IsArchived` on an archived entity, and `Reactivate` fails with `{Entity}Errors.IsNotArchived` on an active one. Lists hide archived rows unless the query asks for them (`ShowArchived`). A transaction registered by mistake is voided (`TransactionStatus.Voided`), and that can't be undone.
+Nothing is deleted, with two exceptions: a planned transaction, which is discarded because it never happened (`DiscardTransactionHandler`), and a recurring amount that didn't count in any past month (see below). Categories, payment methods and wallets are archived (`IsArchived`, `ArchivedOnUtc`, `Archive`/`Reactivate`): `Archive` and every other mutator fail with `{Entity}Errors.IsArchived` on an archived entity, and `Reactivate` fails with `{Entity}Errors.IsNotArchived` on an active one. Lists hide archived rows unless the query asks for them (`ShowArchived`). A transaction registered by mistake is voided (`TransactionStatus.Voided`), and that can't be undone.
 
 Subcategories are archived too (`ArchiveSubcategory`/`ReactivateSubcategory`). A subcategory is unavailable when it or its category is archived (`Subcategory.IsAvailable`): archiving a category writes nothing to its subcategories, so reactivating it brings back exactly the ones not archived on their own. Transactions keep pointing to archived subcategories, and editing one can keep the subcategory it had; choosing an archived one is refused.
 
@@ -37,6 +37,25 @@
 
 A wallet can only be archived with a zero balance and while no active method uses it, so `ArchiveWalletHandler`, and any query that calls `Wallet.CanBeArchived()`, must load `Wallet.Methods`. Reactivating a wallet doesn't reactivate its methods.
 
+## Budget types
+
+- `BudgetType` (`Fixed`, `Variable`, `Occasional`) belongs to the subcategory. It is required in an expense category (`CategoryErrors.BudgetTypeRequired`) and refused in an income one (`BudgetTypeNotAllowed`). It is edited with the name, in `Category.UpdateSubcategory`; moving, archiving and reactivating keep it.
+- A fixed or variable subcategory has a `Budget`, and an occasional one an `AnnualGoal`. No history of types is kept: in a past month, `Budget.Type` shows the current one, or `Variable` if it is occasional now.
+
+## Recurring amounts
+
+`Budget`, `AnnualGoal`, `SavingsContribution` and `ExpectedIncome` inherit `RecurringAmount`: an amount set once that repeats every month, from `StartMonth` until `LastMonth` if there is one. What they share is written and tested there, once.
+
+- Each change adds an `AmountVersion` with the month it is in force from. `GetAmount(month)` returns the latest one that isn't after that month, so past months never change. Later changes already scheduled are kept.
+- Months are stored as their first day, and every method accepts any day of the month.
+- A month in the past is refused (`RecurringAmountErrors.MonthInPast`). The current month for what a person enters is yesterday's, in UTC, because the last evening of a month in America is already the next one in UTC.
+- Each aggregate says what it can be tied to in `ValidateTarget()`, which runs in `Create` and in every change: load the subcategory with its category, or the wallet, before calling them.
+- Two of them can't share a month (`Overlaps`): the handler loads the others of the same subcategory or wallet, or in the same currency for the income, and returns `{Entity}Errors.AlreadyExists` (409).
+- Archiving a subcategory, a category or a wallet ends them this month; changing a subcategory to or from occasional, or a wallet to occasional expenses, in the previous one. It is the same save, through `RecurringAmountExtensions.EndAsync`, which removes the ones left with no month.
+- `Discard` only allows deleting what starts this month or later. The rest is ended.
+- `_amounts` is `private protected`, not `private`: `RecurringAmount` isn't mapped, and EF doesn't find a private field of an unmapped base class.
+- `AnnualGoal.GetContribution` divides what is left of the goal between the months left in the year, rounded down to the cent; December takes the difference. `SpentBefore` is stored on creation and only counts in the starting year, so later purchases don't change the contributions.
+
 ## Payment method types
 
 - `PaymentMethodType` says when the money leaves, and it can't change after creation. An `Immediate` method requires a `Daily`, non-archived wallet and has no billing cycle; a `Credit` one requires a `BillingCycle` and has no wallet. `PaymentMethod` checks these combinations; the validators only check formats and ranges.
```

`.claude/rules/ef-core-queries.md` (cambios):

```diff
@@ -10,7 +10,7 @@
 
 ## Every query is scoped to the current user
 
-Coinly is single-tenant per user: wallets, categories, methods, transactions, budgets and summaries all carry `UserId`.
+Coinly is single-tenant per user: wallets, categories, methods, transactions, budgets, goals, contributions, expected incomes and summaries all carry `UserId`.
 
 - Every handler that reads or mutates user data filters by `x.UserId == userContext.UserId` in the same predicate that selects the row: `SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, ...)`.
 - No match → `{Entity}Errors.NotFound` (404). A row that exists but belongs to someone else is indistinguishable from one that doesn't exist; never return a "forbidden" error that would confirm it.
@@ -29,6 +29,15 @@
 - **Query handlers use `AsNoTracking()`.** Some older get-by-id handlers load tracked; that's wasted work but harmless. New ones don't.
 - **Expression trees cannot contain `switch` expressions (CS8514)** or collection expressions (CS9175). Inside an `IQueryable` projection, use a ternary chain and `Array.Empty<T>()`.
 
+## Spending and savings of a month
+
+What was spent and what was set aside is never stored. Use the shared queries, so that two endpoints can't show different figures:
+
+- `GetSpendingAsync` (`Budgets/SpendingExtensions.cs`): paid and pending expenses by **purchase date**, grouped by subcategory and currency. The monthly summary still counts by payment date.
+- `MonthlySpending.Allocate`: puts each sum in one place only: its budget, occasional spending, or unbudgeted. What was in force that month goes before the current type of the subcategory.
+- `GetSavingsMovementsAsync` (`SavingsContributions/SavingsMovementExtensions.cs`): what came into each savings wallet from daily wallets and incomes, and what went back to daily wallets.
+- `InForceIn(dateRange)` (`Abstractions/Data/RecurringAmountExtensions.cs`): the recurring amounts in force in a month or a year. Their `Amounts` are owned, so they load without `Include`.
+
 ## Raw SQL
 
 Raw SQL is used in Infrastructure (`ProcessOutboxJob`) and is acceptable in handlers when LINQ can't express the query. Always schema-qualify (`coinly.`, via `ApplicationDbContext.DEFAULT_SCHEMA` in Infrastructure) and pass values as parameters (`NpgsqlParameter`, or the interpolated overloads `FromSql`/`ExecuteSql`, which parameterize). Never interpolate a value into a string passed to `FromSqlRaw`/`SqlQueryRaw`/`ExecuteSqlRaw`. Column names in raw SQL are snake_case.
@@ -37,7 +46,7 @@
 
 - **Command handlers load the aggregate they mutate without `AsNoTracking()`**, mutate it through its domain methods and call `SaveChangesAsync`.
 - **Don't call `dbContext.X.Update(entity)` on an entity loaded from the context.** It is already tracked, so `Update()` is redundant, and it marks every entity in the graph whose key is set as `Modified`. No handler calls it.
-- **Guid keys are assigned by the domain, never by EF.** `ApplicationDbContext.OnModelCreating` sets every Guid primary key to `ValueGenerated.Never`, so a new child appended to a tracked aggregate (`user.IssueToken`, `wallet` history entries, budget periods and transactions) is tracked as `Added` and inserted on save, with no explicit `Add`. The flip side: every entity must assign its own key (`Guid.NewGuid()` in the constructor or factory, as `BaseEntity` subclasses, `WalletHistory`, `BudgetPeriod`, `BudgetTransaction` and `UserToken` do). A new entity that leaves its key unset is inserted with `Guid.Empty`, and the second one fails with a primary key violation.
+- **Guid keys are assigned by the domain, never by EF.** `ApplicationDbContext.OnModelCreating` sets every Guid primary key to `ValueGenerated.Never`, so a new child appended to a tracked aggregate (`user.IssueToken`, `wallet` history entries, the amounts of a budget) is tracked as `Added` and inserted on save, with no explicit `Add`. The flip side: every entity must assign its own key (`Guid.NewGuid()` in the constructor or factory, as `BaseEntity` subclasses, `WalletHistory`, `AmountVersion` and `UserToken` do). A new entity that leaves its key unset is inserted with `Guid.Empty`, and the second one fails with a primary key violation.
 - **Optimistic concurrency uses PostgreSQL's `xmin`**, and a handler that saves an entity with that token catches `DbUpdateConcurrencyException`. See `concurrency.md`.
 - **Any entity assigned to a navigation property on a tracked aggregate must itself be tracked.** Loading it with `AsNoTracking()` makes EF treat it as `Added` and try to insert it again (duplicate key). Entities read only for their `Id` can stay `AsNoTracking()`.
 
```

`.claude/rules/startup-and-migrations.md` (cambios):

```diff
@@ -16,7 +16,7 @@
 - `Program.cs` calls `ApplyMigrationsAsync` (`Api/Extensions/MigrationServiceExtensions.cs`) only when the environment is Development or Staging. **Production does not migrate on startup**: a release with a migration needs it applied by hand (`dotnet ef database update`, or a generated script) before or with the deploy.
 - Because Staging migrates on startup, a broken migration takes the staging deploy down on its first request. Review migrations with the `code-reviewer` agent before merging into `staging`.
 - Migrations live in `Infrastructure/Database/Migrations/` (pass `--output-dir Database/Migrations`). The history table is `coinly.__EFMigrationsHistory`.
-- Migrations so far: `InitialMigration`, `IncreaseColorMaxLength`, `IncreaseEmailMaxLength`, `ReworkUsersAggregate`, `RedesignCategories`, `RedesignPaymentMethods`, `RedesignWallets` and `RedesignTransactions`. `ReworkUsersAggregate` deletes every row of `user_tokens` (their raw tokens can't become hashes), so everyone logs in again after it runs. `RedesignCategories` is hand-edited with SQL: it creates a "General" subcategory per existing category and points every transaction to it, so staging keeps its data. `RedesignPaymentMethods` only changes the schema: existing payment methods become `Immediate`, through a hand-set default value, and its `Down` fails if there is any credit method, because `wallet_id` becomes required again. `RedesignWallets` is hand-edited with SQL: it adds savings to the balance, makes every wallet `Daily`, archives the deleted ones, turns the history into signed amounts and deletes the pending outbox messages of the wallet events that no longer exist; its `Down` doesn't bring back the split between available and savings. `RedesignTransactions` only changes the schema and expects no transactions, budget transactions, summaries or pending outbox messages: a `Removed` transaction can't be read anymore, and the events moved to another namespace. Don't edit an applied migration; add a new one.
+- Migrations so far: `InitialMigration`, `IncreaseColorMaxLength`, `IncreaseEmailMaxLength`, `ReworkUsersAggregate`, `RedesignCategories`, `RedesignPaymentMethods`, `RedesignWallets`, `RedesignTransactions` and `RedesignBudgets`. `ReworkUsersAggregate` deletes every row of `user_tokens` (their raw tokens can't become hashes), so everyone logs in again after it runs. `RedesignCategories` is hand-edited with SQL: it creates a "General" subcategory per existing category and points every transaction to it, so staging keeps its data. `RedesignPaymentMethods` only changes the schema: existing payment methods become `Immediate`, through a hand-set default value, and its `Down` fails if there is any credit method, because `wallet_id` becomes required again. `RedesignWallets` is hand-edited with SQL: it adds savings to the balance, makes every wallet `Daily`, archives the deleted ones, turns the history into signed amounts and deletes the pending outbox messages of the wallet events that no longer exist; its `Down` doesn't bring back the split between available and savings. `RedesignTransactions` only changes the schema and expects no transactions, budget transactions, summaries or pending outbox messages: a `Removed` transaction can't be read anymore, and the events moved to another namespace. `RedesignBudgets` only changes the schema and expects a database with nothing but users: with rows in `budgets` it fails, so the API doesn't start, and expense subcategories created before it are left without a budget type. Don't edit an applied migration; add a new one.
 - Generated migrations are committed as scaffolded. The `[**/Migrations/*.cs]` section at the end of `.editorconfig` turns off IDE0161 (block-scoped namespace) and CA1861 (constant arrays in `InsertData` and composite indexes) for them, so don't hand-edit a new migration to satisfy the analyzers.
 
 ## Configuration
```

`.claude/rules/unit-tests.md` (cambios):

```diff
@@ -19,7 +19,7 @@
 
 ## Dates
 
-Domain methods take timestamps as parameters, so tests never need a clock. Existing builders pass `DateTime.UtcNow`/`DateTime.Now`; new fixtures and any test that asserts a date, a period or a month boundary (budgets, summaries) use fixed constants on the data class. A test that depends on today's date passes or fails depending on when it runs.
+Domain methods take timestamps as parameters, so tests never need a clock. Existing builders pass `DateTime.UtcNow`/`DateTime.Now`; new fixtures and any test that asserts a date, a month or its boundaries (budgets, goals, summaries) use fixed constants on the data class. A test that depends on today's date passes or fails depending on when it runs.
 
 In Application tests, substitute `IDateTimeService` and return a fixed `UtcNow`/`Today`; data classes expose fixed constants (`UserCommandData.UtcNow`).
 
```

`.claude/skills/create-feature/SKILL.md` (cambios):

```diff
@@ -58,7 +58,7 @@
 
 ## Domain event handlers
 
-A side effect of another aggregate (monthly summary, budget totals) is a domain event handler, not a second write in the command handler: `{Effect}On{Event}EventHandler : IDomainEventHandler<TEvent>` in the folder of the use case that raises the event (`Transactions/Process/UpdateSummaryOnTransactionPaidEventHandler.cs`). It builds a command and calls that command's handler; on failure it throws `AuroraCoinlyException` so the outbox records the error. See `.claude/rules/domain-events-outbox.md`.
+A side effect that recalculates another aggregate (the monthly summary) is a domain event handler, not a second write in the command handler. The exception is ending a budget, a goal or a contribution when its subcategory or wallet is archived, which goes in the same save (`RecurringAmountExtensions.EndAsync`). An event handler is named `{Effect}On{Event}EventHandler : IDomainEventHandler<TEvent>` in the folder of the use case that raises the event (`Transactions/Process/UpdateSummaryOnTransactionPaidEventHandler.cs`). It builds a command and calls that command's handler; on failure it throws `AuroraCoinlyException` so the outbox records the error. See `.claude/rules/domain-events-outbox.md`.
 
 ## Naming
 
```

`.claude/skills/create-feature/references/command-slice.md` (cambios):

```diff
@@ -200,7 +200,10 @@
 
 // Money amounts — MoneyRuleExtensions matches the numeric(9, 2) column
 RuleFor(x => x.Amount).MustBePositiveAmount();      // > 0: transactions, transfers, assignments
-RuleFor(x => x.AmountLimit).MustBeNonNegativeAmount(); // >= 0: opening balances, budget limits
+RuleFor(x => x.Balance).MustBeNonNegativeAmount();   // >= 0: opening balances
+
+// Months and years: from 5 years ago to 5 years from now (PeriodRuleExtensions)
+RuleFor(x => x.StartMonth).MustBeNearbyMonth(dateTimeService);
 
 // Guids
 RuleFor(x => x.WalletId)
```

`.claude/skills/create-feature/references/query-slice.md` (cambios):

````diff
@@ -14,7 +14,7 @@
     └── {Entity}SummaryResponse.cs       ← one item of the list, with its nested records
 ```
 
-`Users/GetUserById` (`UserProfileResponse`), and `GetById` and `GetList` of Categories, Methods, Wallets and Transactions (`CategoryResponse`, `CategorySummaryResponse`) follow this shape. Budgets, Summary and Dashboard still return a `{Entity}Model` shared one level up, with a `ToModel()` extension: move a feature to per-use-case responses when you change its queries, not in an unrelated change. A record nested in an older model keeps the `Model` suffix of its folder (`BudgetCategoryModel`).
+`Users/GetUserById` (`UserProfileResponse`), and `GetById` and `GetList` of Categories, Methods, Wallets, Transactions, Budgets and AnnualGoals (`CategoryResponse`, `CategorySummaryResponse`) follow this shape. Summary and Dashboard still return a `{Entity}Model` shared one level up, with a `ToModel()` extension: move a feature to per-use-case responses when you change its queries, not in an unrelated change.
 
 **Queries are validated like commands.** `ValidationBehavior.QueryHandler<,>` decorates `IQueryHandler<,>` (`Application/DependencyInjection.cs`), so a `{UseCase}Validator` runs before the handler and a failure returns a `ValidationError` (400). Write one only when the query has input rules beyond route constraints and model binding (`GetWalletHistoryValidator`: `DateTo >= DateFrom`). A handler that builds a value object still checks the factory's `Result` (`DateRange.Create`).
 
@@ -155,7 +155,7 @@
 
 ## Another feature's entity inside a response
 
-When a response includes an entity of another feature (the category of a budget or a transaction), it declares its own nested record with only the fields it shows (`BudgetCategoryModel`, `TransactionCategoryResponse`), never the other feature's response. Each query then loads only what its record needs: `GetBudgetByIdHandler` includes the category, not its subcategories.
+When a response includes an entity of another feature (the category of a budget or a transaction), it declares its own nested record with only the fields it shows (`BudgetCategoryResponse`, `TransactionCategoryResponse`), never the other feature's response. Each query then loads only what its record needs: `GetBudgetByIdHandler` includes the subcategory and its category, not the other subcategories.
 
 ## Materialize-then-map vs. projection
 
````

`.claude/skills/domain-entity/SKILL.md` (cambios):

```diff
@@ -38,7 +38,7 @@
 | Concept | Purpose | Base type | Example |
 |---------|---------|-----------|---------|
 | Aggregate root | Entry point for the aggregate | `BaseEntity` | `Wallet`, `Budget`, `Transaction` |
-| Child entity | Part of an aggregate, changed only through the root | none | `WalletHistory`, `BudgetPeriod`, `BudgetTransaction` |
+| Child entity | Part of an aggregate, changed only through the root | none | `WalletHistory`, `Subcategory`, `AmountVersion` |
 | Value object | Immutable, no identity | `IValueObject` (`sealed record`) | `Money`, `Currency`, `Color`, `Icon`, `DateRange`, `Email`, `Password` |
 | Domain event | Signals a state change other aggregates react to | `DomainEvent` | `TransactionPaidEvent` |
 
```

`.claude/skills/domain-entity/references/aggregate-root.md` (cambios):

````diff
@@ -194,13 +194,13 @@
 
 ### Existing entities
 
-`User`, `UserToken`, `Category`, `Subcategory`, `PaymentMethod`, `Wallet`, `WalletHistory` and `Transaction` follow this shape. `Budget`, `MonthlySummary` and their children still build through the parameterless constructor with an object initializer. Move one to this shape when you change its factory, not in an unrelated change.
+`User`, `UserToken`, `Category`, `Subcategory`, `PaymentMethod`, `Wallet`, `WalletHistory`, `Transaction` and the aggregates that inherit `RecurringAmount` (`Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`) follow this shape. `MonthlySummary` still builds through the parameterless constructor with an object initializer. Move one to this shape when you change its factory, not in an unrelated change.
 
 ## Child entity
 
 A child entity does **not** inherit `BaseEntity` — it raises no domain events of its own and is never loaded independently of its root. Its factory is `internal`, so only the aggregate root can create it.
 
-It declares its own `Id` and **assigns it with `Guid.NewGuid()`** in its constructor or factory, as `WalletHistory`, `BudgetPeriod`, `BudgetTransaction` and `UserToken` do. EF never generates keys here (`ValueGenerated.Never` on every Guid key, in `ApplicationDbContext.OnModelCreating`), so a child left with `Guid.Empty` breaks the second insert. In exchange, a child appended to a tracked root is tracked as `Added` and inserted without an explicit `dbContext.X.Add(child)`.
+It declares its own `Id` and **assigns it with `Guid.NewGuid()`** in its constructor or factory, as `WalletHistory`, `AmountVersion` and `UserToken` do. EF never generates keys here (`ValueGenerated.Never` on every Guid key, in `ApplicationDbContext.OnModelCreating`), so a child left with `Guid.Empty` breaks the second insert. In exchange, a child appended to a tracked root is tracked as `Added` and inserted without an explicit `dbContext.X.Add(child)`.
 
 ```csharp
 // src/Aurora.Coinly.Domain/{Aggregate}/{ChildEntity}.cs
````

`.claude/skills/domain-entity/references/ef-configuration.md` (cambios):

```diff
@@ -30,7 +30,7 @@
 | Element | Convention | Example |
 |--------|------------|--------|
 | Configuration class | `{Entity}Configuration` | `WalletConfiguration` |
-| Table name | snake_case plural, set with `ToTable` | `wallets`, `budget_periods` (`wallet_history` is a historical exception) |
+| Table name | snake_case plural, set with `ToTable` | `wallets`, `budget_amounts` (`wallet_history` is a historical exception) |
 | Column names | snake_case (automatic) | `created_on_utc` |
 
 ## Properties
```

`.claude/skills/domain-entity/references/value-objects.md` (cambios):

````diff
@@ -34,7 +34,7 @@
 }
 ```
 
-Domain code that builds a value from input it controls (`BudgetPeriodService`, `MonthlySummary.GetSummaryPeriod`) reads `.Value` directly. Tests do the same with literal input: `Color.Create("#000000").Value`.
+Domain code that builds a value from input it controls (`DateRange.OfMonth`, `MonthlySummary.GetSummaryPeriod`) reads `.Value` directly. Tests do the same with literal input: `Color.Create("#000000").Value`.
 
 ## Template
 
````

`.claude/skills/unit-testing/SKILL.md` (cambios):

````diff
@@ -1,7 +1,7 @@
 ---
 name: unit-testing
 description: Generates unit tests for the Domain layer with xUnit and AwesomeAssertions — entity invariants, state transitions, domain events, value objects and domain services. Use when the user asks to write, fix, or extend tests, wants coverage for a new entity or domain method, reports a failing test, or after adding domain logic that needs regression coverage.
-argument-hint: <what to test, e.g. "Wallet.TransferTo" or "the Budget period rules">
+argument-hint: <what to test, e.g. "Wallet.TransferTo" or "the AnnualGoal contributions">
 ---
 
 # Unit Testing Skill – Domain Layer
@@ -12,7 +12,7 @@
 
 - Entities (aggregate roots and their children, through the root)
 - Value objects (`Money`, `Color`, `DateRange`...)
-- Domain services (`BudgetPeriodService`)
+- Domain services, when there is one
 
 There is **no Application test project**: handlers and validators have no unit tests yet. Creating one means adding NSubstitute (or another mocking library) and an async `DbSet` helper — a new project and a new dependency, so it goes through `spec` → `write-plan`, not into an ad-hoc test. Until then, keep business rules in the domain, where these tests reach them.
 
@@ -29,8 +29,7 @@
 │   └── BaseTest.cs                  → AssertDomainEventWasPublished<T>
 ├── {Aggregate}/
 │   ├── {Entity}Data.cs              → WalletData, UserData, CategoryData
-│   ├── {Entity}Tests.cs             → WalletTests
-│   └── {DomainService}Tests.cs      → BudgetPeriodServiceTests
+│   └── {Entity}Tests.cs             → WalletTests
 ├── GlobalUsings.cs
 └── Aurora.Coinly.Domain.UnitTests.csproj
 ```
````

`CLAUDE.md` (cambios):

```diff
@@ -60,7 +60,7 @@
 - Entities inherit `BaseEntity` (Guid `Id`, domain event list), are `sealed`, have a private parameterless ctor (for EF), and are constructed only through a `public static Create(...)` factory. Behavior lives on the entity and returns `Result`.
 - Value objects are `sealed record`s that implement the marker `IValueObject`: `Money`, `Currency`, `Color`, `Icon`, `DateRange` in `Domain/Shared`, `BillingCycle` in `Domain/Methods`, and `Email` and `Password` in `Domain/Users`.
 - Domain events derive from `DomainEvent`, are `sealed`, and end with `Event` (e.g. `TransactionPaidEvent`). They go in the `Events/` folder of their aggregate, one file per event, as in `Transactions/Events/`.
-- `BudgetPeriodService` is a domain service registered in Application DI.
+- `Budget`, `AnnualGoal`, `SavingsContribution` and `ExpectedIncome` inherit `RecurringAmount` (`Domain/Shared`), the only base class between `BaseEntity` and an aggregate: a monthly amount that repeats until it changes or ends.
 
 ### Domain events via Outbox
 
@@ -69,7 +69,7 @@
 2. `InsertOutboxMessagesInterceptor` (EF `SaveChangesInterceptor`) serializes events (Newtonsoft + `SerializerSettings.Instance`, type-name handling) into the `outbox_messages` table in the same transaction.
 3. Quartz `ProcessOutboxJob` polls (`Outbox:IntervalInSeconds`, `Outbox:BatchSize`), deserializes, and dispatches through `DomainEventsDispatcher` to all `IDomainEventHandler<T>` implementations, each in its own scope.
 
-Event handlers typically delegate to another command handler (e.g. `UpdateSummaryOnTransactionPaidEventHandler` → `RecalculateMonthlySummaryCommand`), which is how side effects like `MonthlySummary` and budget updates happen. They recalculate from the transactions instead of adding and subtracting, so they can run twice or out of order. Changing an event's shape affects already-persisted outbox rows.
+Event handlers typically delegate to another command handler (e.g. `UpdateSummaryOnTransactionPaidEventHandler` → `RecalculateMonthlySummaryCommand`), which is how side effects like `MonthlySummary` happen. Budgets use no events: what was spent is added up on every query. They recalculate from the transactions instead of adding and subtracting, so they can run twice or out of order. Changing an event's shape affects already-persisted outbox rows.
 
 ### Persistence
 
```

`README.md` (cambios):

```diff
@@ -69,7 +69,7 @@
 ### Transactions
 
 - **Record** (`POST /aurora/coinly/transactions`): Record an income or an expense that already happened. An income goes into a wallet at once. An expense takes a payment method, whose type decides the rest: an immediate method pays it at once from its wallet, and a credit method leaves it pending with its max payment date.
-- **Plan** (`POST /aurora/coinly/transactions/planned`): Write down an income or an expense that is expected to happen. It doesn't change any balance, summary, or budget.
+- **Plan** (`POST /aurora/coinly/transactions/planned`): Write down an income or an expense that is expected to happen. It doesn't change any balance or summary, and doesn't count as spent in a budget.
 - **Confirm** (`PUT /aurora/coinly/transactions/{id}/confirm`): Turn a planned transaction into a real one, with its actual date and amount.
 - **Discard** (`DELETE /aurora/coinly/transactions/{id}`): Delete a planned transaction that won't happen.
 - **Statuses**: Planned, Pending, Paid, Voided.
@@ -82,17 +82,23 @@
 
 ### Budgets
 
-- **Budget CRUD**: Create, list by year, get by ID, and update.
-- **Frequencies**: Weekly, Biweekly, Monthly, Quarterly, SemiAnnual, Annual.
-- **Budget periods**: Period management and association with transactions. A paid expense counts in the budget of its category, in its currency and payment date, and moves when its category changes.
-- Query budgets by year: `GET /aurora/coinly/budgets/year/{year}`.
+Everything here is a monthly amount that repeats until it changes or ends: it is set once, not every year. Changing it from a month on keeps the previous months as they were.
+
+- **Monthly budgets** (`/aurora/coinly/budgets`): An amount for each fixed or variable subcategory. The list of a month (`GET /aurora/coinly/budgets?month=2026-12-01`) shows what was spent and what is left, added up by category and currency, and what was spent without a budget.
+- **Spending by purchase date**: An expense counts in the month it was bought, whether it is paid or pending. It is added up on every query, so it also includes expenses recorded before the budget and any later correction.
+- **Annual goals** (`/aurora/coinly/annualgoals`): A yearly amount for each occasional subcategory, split into what to set aside each month for the rest of the year.
+- **Savings contributions** (`/aurora/coinly/contributions`): What to move every month to each savings wallet, compared with what was contributed and withdrawn.
+- **Expected income** (`/aurora/coinly/expectedincomes`): What is expected every month, in each currency.
+- **Plan of a month** (`GET /aurora/coinly/plan?month=2026-12-01`): Expected income, fixed and variable expenses, occasional contributions, and savings, next to what happened, and what is left. One plan per currency.
+- Archiving a subcategory, a category, or a wallet ends its budget, goal, or contribution. Past months don't change.
 
 ### Categories
 
-- **Category CRUD**: Create, list, get by ID, update, and delete.
-- **Predefined groups**: Clothing, Education, Entertainment, Finances, FoodAndDining, Groceries, Health, Housing, Income, Insurance, Miscellaneous, Other, PersonalCare, Pets, Savings, Subscriptions, Transportation, Travel, Utilities, Vehicle.
-- **Category type**: Income or Expense.
-- **Color**: Per-category customization for UI.
+- **Category management**: Create, list, get by ID, update, archive, and reactivate. A category is for income or for expenses.
+- **Subcategories**: Transactions point to a subcategory, which can move to another category of the same type.
+- **Budget type**: Each expense subcategory is fixed, variable, or occasional, which decides how it is budgeted.
+- **Starter catalog** (`POST /aurora/coinly/categories/catalog`): Suggested categories and subcategories for a new user, with their budget type.
+- **Icon and color**: Per-category customization for UI.
 
 ### Payment Methods
 
@@ -121,13 +127,13 @@
 ### Operations
 
 - **Health check** (`GET /health`): Outside the `aurora/coinly/` prefix. It tells whether the API is running, but does not check the database.
-- **Outbox**: A background job delivers domain events every `Outbox:IntervalInSeconds`, so their effects (monthly summary, budgets) are not immediate. Each event is tried once; a failure is recorded in the `error` column of `coinly.outbox_messages`.
+- **Outbox**: A background job delivers domain events every `Outbox:IntervalInSeconds`, so their effects (the monthly summary) are not immediate. Each event is tried once; a failure is recorded in the `error` column of `coinly.outbox_messages`.
 
 ### Architecture and Quality
 
 - **Business validations**: Rules in domain and application layers.
 - **Error handling**: `Result<T>`, problem details, and global exception handlers.
-- **Domain events**: For side effects (e.g. summary and budget updates when a transaction is paid).
+- **Domain events**: For side effects (e.g. updating the monthly summary when a transaction is paid).
 - **RESTful API** documented with Swagger and easy to consume.
 - **Observability**: OpenTelemetry (traces, metrics, logs) with OTLP (Seq in Docker).
 - **Architecture tests**: The test suite fails when a layer dependency or a naming convention is broken.
@@ -236,7 +242,7 @@
 
 | Layer | Project | Contents |
 |-------|---------|----------|
-| **Domain** | `Aurora.Coinly.Domain` | Entities, value objects, business rules, domain events, enums (TransactionType, TransactionStatus, BudgetFrequency, CategoryGroup, WalletType, etc.). |
+| **Domain** | `Aurora.Coinly.Domain` | Entities, value objects, business rules, domain events, enums (TransactionType, TransactionStatus, BudgetType, SavingsPurpose, WalletType, etc.). |
 | **Application** | `Aurora.Coinly.Application` | Use cases, DTOs, FluentValidation validators, infrastructure interfaces. |
 | **Infrastructure** | `Aurora.Coinly.Infrastructure` | DbContext, EF configurations, migrations, JWT, password hashing, Outbox implementation, time services. |
 | **API** | `Aurora.Coinly.Api` | Minimal endpoints, middlewares, Swagger, observability, global exception handling. |
```

- [x] Comprobar que no quedan nombres antiguos: `grep -rnE 'BudgetPeriod|BudgetTransaction|BudgetFrequency|Recategorized|ReassignTransaction|BudgetCategoryModel|CategoryGroup' README.md CLAUDE.md .claude` → sin resultados

- [x] Ver pasar todos los tests: `dotnet test "Aurora Coinly.slnx"` → 823 tests, 0 fallos

- [x] Commit: `Document the budget redesign` con los ficheros de la tarea y este plan (autorizado por la aprobación del plan)

```bash
git add .claude/rules/architecture-tests.md
git add .claude/rules/concurrency.md
git add .claude/rules/domain-events-outbox.md
git add .claude/rules/domain-model.md
git add .claude/rules/ef-core-queries.md
git add .claude/rules/startup-and-migrations.md
git add .claude/rules/unit-tests.md
git add .claude/skills/create-feature/SKILL.md
git add .claude/skills/create-feature/references/command-slice.md
git add .claude/skills/create-feature/references/query-slice.md
git add .claude/skills/domain-entity/SKILL.md
git add .claude/skills/domain-entity/references/aggregate-root.md
git add .claude/skills/domain-entity/references/ef-configuration.md
git add .claude/skills/domain-entity/references/value-objects.md
git add .claude/skills/unit-testing/SKILL.md
git add CLAUDE.md
git add README.md
git add docs/features/2026-005-budget-redesign/budget-redesign.plan.md
git commit -m "Document the budget redesign"
```

## Verificación final

- [x] `dotnet test "Aurora Coinly.slnx"` sale con 0.
- [x] `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` no informa cambios.
- [x] Agente `code-reviewer` con la lista de ficheros de este plan, el spec y lo que queda fuera de alcance (operaciones simultáneas, meta y progreso de un fondo, alertas, transacciones recurrentes, dashboard, conversión de monedas y el resumen mensual por fecha de compra).
- [x] Arrancar la API contra la base desechable de la tarea 28, en un puerto propio. En una terminal de Git Bash, desde la raíz del repo, después de `dotnet build "Aurora Coinly.slnx"`:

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

- [x] Recorrer los criterios con las peticiones de `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (con `@host = http://localhost:5099/aurora/coinly` y ese token; no commitees ese cambio). "Este mes" es el actual en UTC. La API no deja empezar nada en un mes pasado, así que para probar meses anteriores se retrasa el inicio a mano en la base desechable:

  ```sql
  -- Same for annual_goals, savings_contributions and expected_incomes, with their own amounts table
  UPDATE coinly.budgets SET start_month = '2026-11-01' WHERE id = '<id>';
  UPDATE coinly.budget_amounts SET from_month = '2026-11-01'
  WHERE budget_id = '<id>' AND from_month = (SELECT min(from_month) FROM coinly.budget_amounts WHERE budget_id = '<id>');
  ```

  - **COI-19.1:** crear una categoría de gasto con subcategorías `Variable` y `Occasional`, y añadir otra → se ven con su tipo. Sin tipo o con `"Weekly"` → 400 y no se crea nada.
  - **COI-19.2:** cambiar una a `Occasional` → 202, y sus transacciones no cambian. Archivada, o con la categoría archivada → 400 `Category.SubcategoryIsArchived` o `Category.IsArchived`.
  - **COI-19.3:** en una categoría de ingreso, crear o editar una subcategoría con tipo → 400 `Category.BudgetTypeNotAllowed`; sin tipo → 201.
  - **COI-19.4:** cargar el catálogo sin categorías → todas las de gasto con tipo (19 fijas, 27 variables y 23 ocasionales) y las de ingreso sin él. Cambiar una → 202.
  - **COI-20.1 y COI-20.2:** presupuestar 45 en una fija y 400 en una variable → este mes, el siguiente y dentro de dos años suman 445; el mes pasado, nada. Cambiar a 450 desde dentro de dos meses → los anteriores siguen en 400. Un cambio intermedio conserva el posterior.
  - **COI-20.3:** poner, mover y quitar el último mes → 202 cada vez. Archivar la subcategoría o la categoría → último mes, el actual; uno que empezaba el mes siguiente desaparece.
  - **COI-20.4:** subcategoría de ingreso u ocasional → 400 `Budget.TypeNotAllowed`; archivada, monto 0, mes pasado, último mes anterior al inicio o año fuera del rango → 400. Otro en los mismos meses, aunque sea en otra moneda → 409.
  - **COI-21.1:** gastar 120 al contado y 80 a crédito sin pagar → 200 gastados y 200 restantes, en la lista, en el detalle y en la suma de la categoría. Una compra registrada antes de crear el presupuesto cuenta. Gastar de más → restante negativo.
  - **COI-21.2:** anular una compra, o cambiarle el monto, la fecha, la subcategoría y la moneda → lo gastado cambia al momento en cada mes y subcategoría. Pagarla en otro mes y deshacer el pago → no cambia nada.
  - **COI-21.3:** mover a otra categoría una subcategoría con gastos en dos meses → su presupuesto y lo gastado en los dos aparecen en la nueva.
  - **COI-21.4 y COI-21.5:** gastar sin presupuesto, o en otra moneda → sale en `unbudgeted`; una planificada y un ingreso, no. El detalle muestra las compras con su estado; en un mes no vigente → 404.
  - **COI-22.1 a COI-22.3:** meta de 1200 desde enero → 100 al mes. Meta de 600 desde julio con 120 ya gastados → 80 al mes, y 50 el año siguiente. Una compra de 900 → 300 restantes y los mismos aportes. Subir a 1800 desde julio → 100 hasta junio y 200 después. Terminarla → ya no sale el año siguiente.
  - **COI-22.4:** pasar una subcategoría con presupuesto a `Occasional` y crear su meta en la llamada siguiente → 201. El mes pasado conserva su presupuesto y lo gastado. Volver a `Variable` y crear un presupuesto → 201.
  - **COI-22.5:** subcategoría que no es ocasional → 400 `AnnualGoal.TypeNotAllowed`; con una meta vigente → 409; terminar una que no empieza → 400 `AnnualGoal.NotStarted`.
  - **COI-23.1 a COI-23.3:** aportes de 400 y 250 → suman 650. Transferir 300 desde "Banco" y sacar 50 → 300 aportados, 100 por aportar y 50 retirados; 150 más → `remaining` -50. Un ingreso directo cuenta; uno anulado, el saldo inicial, un ajuste y una transferencia entre wallets de ahorro, no.
  - **COI-23.4 y COI-23.5:** archivar el wallet → último mes, el actual. Pasarlo a `OccasionalExpenses` → el anterior; a otro propósito → sigue. Wallet de uso diario o para gastos ocasionales → 400 `SavingsContribution.WalletNotAllowed`.
  - **COI-24.1 y COI-24.5:** ingreso de 2500 → se repite; cambiarlo desde un mes y ponerle fin → los anteriores no cambian. Moneda desconocida → 400; otro en la misma moneda → 409; en otra moneda → 201.
  - **COI-24.2 a COI-24.4:** el plan muestra previsto y ocurrido de cada parte, y `available` es el ingreso menos las otras cuatro, negativo si falta dinero. Cada moneda va por separado, y sin ingreso esperado `available` es `null`.
  - **COI-19.5, 20.5, 21.5, 22.5, 23.5 y 24.5:** con el token de otra persona, cada operación → 404, igual que usar una subcategoría o un wallet ajenos.
  - **Resto:** `month` ausente, `abc` o fuera del rango de años → 400. Sin token → 401. `GET dashboard` → 200.
- [x] Comprobar los datos → las dos primeras consultas devuelven 0 y la tercera no tiene filas. La última tiene que dar lo mismo que la suma de `fixedExpenses.actual`, `variableExpenses.actual`, `unbudgetedSpending` y `occasionalSpending` de `GET plan` en ese mes y esa moneda:

  ```sql
  -- The history adds up to the balance
  SELECT count(*) FROM coinly.wallets w
  WHERE w.balance <> (SELECT sum(h.amount) FROM coinly.wallet_history h WHERE h.wallet_id = w.id);

  -- Only expense subcategories have a budget type, and all of them do
  SELECT count(*) FROM coinly.subcategories s JOIN coinly.categories c ON c.id = s.category_id
  WHERE (c.type = 'Expense') <> (s.budget_type IS NOT NULL);

  SELECT type, error FROM coinly.outbox_messages WHERE NOT is_processed OR error <> '';

  -- What was spent in a month, added up directly
  SELECT t.amount_currency, sum(t.amount) FROM coinly.transactions t
  JOIN coinly.subcategories s ON s.id = t.subcategory_id JOIN coinly.categories c ON c.id = s.category_id
  WHERE t.user_id = '11111111-1111-1111-1111-111111111111' AND c.type = 'Expense' AND t.status IN ('Paid', 'Pending')
    AND t.transaction_date BETWEEN '2026-12-01' AND '2026-12-31'
  GROUP BY 1;
  ```

- [x] Detener la API que arrancaste y borrar la base desechable: `docker stop coinly-plan-check`.
- [x] Avisar al usuario, antes de fusionar, de dos cosas:
  - **hay que vaciar staging y la base local, todo menos `users`, `user_roles` y `user_tokens`.** La migración corre al arrancar: con filas en `budgets` falla y la API no arranca, y las subcategorías de gasto anteriores se quedarían sin tipo;
  - el front tiene que adaptarse a la vez: cambian por completo los presupuestos, y crear categorías y subcategorías de gasto exige `budgetType`.
