# Categorías en dos niveles, archivado y desglose en el dashboard — Diseño

**Fecha:** 2026-12-21
**Estado:** Implementado
**Tickets:** COI-1, COI-2, COI-4
**Rama:** `feature/category-redesign` · **PR:** #12
**Plan:** `docs/features/2026-001-category-redesign/category-redesign.plan.md`

## 1. Contexto y problema

Hoy `Category` es una lista plana atada a un grupo fijo (`CategoryGroup`, `src/Aurora.Coinly.Domain/Categories/Category.cs:12`) y a un plazo para revertir pagos (`MaxDaysToReverse`, `Category.cs:14`), que `Transaction.Remove` y `Transaction.UndoPayment` consultan (`src/Aurora.Coinly.Domain/Transactions/Transaction.cs:127`, `:150`). Una transacción apunta directamente a la categoría (`Transaction.cs:14`) y toma de ella su tipo (`Transaction.cs:18`). Las categorías se eliminan con borrado lógico (`IsDeleted`).

El dashboard desglosa el gasto del mes por categoría y por grupo fijo (`src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs:156`, `:187`) sin filtrar el estado, así que también suma los gastos eliminados.

Coinly 2.0 necesita que cada persona ordene sus ingresos y gastos en categorías con subcategorías dentro, archive lo que ya no usa sin perder historial, y lea el dashboard con su propia clasificación. Este spec cubre tres historias del feature `docs/features/2026-001-category-redesign/feature.md`:

- `docs/features/2026-001-category-redesign/COI-1-category-hierarchy.story.md`
- `docs/features/2026-001-category-redesign/COI-2-category-archiving.story.md`
- `docs/features/2026-001-category-redesign/COI-4-dashboard-category-breakdown.story.md`

## 2. Objetivo y criterios de éxito

Criterios de aceptación de las historias, tal como se aprobaron:

**COI-1 — Organizar categorías en categoría y subcategoría**

1. **Dado** que no tengo categorías, **cuando** creo la categoría de gasto "Transporte" con icono y color, y dentro las subcategorías "Combustible" y "Peajes", **entonces** veo "Transporte" con sus dos subcategorías, ambas de gasto, y ninguna me pide grupo ni días para revertir.
2. **Dado** que tengo la categoría "Transporte" con la subcategoría "Peajes", **cuando** cambio el nombre, el icono, el color o las notas de la categoría, o el nombre de la subcategoría, **entonces** veo los nuevos datos, también en las transacciones que ya las usan.
3. **Dado** que tengo "Peajes" dentro de "Transporte" y una categoría de gasto "Vehículo", **cuando** muevo "Peajes" a "Vehículo", **entonces** aparece dentro de "Vehículo" y sus transacciones la acompañan; si intento moverla a una categoría de ingreso, recibo un 400.
4. **Dado** que tengo subcategorías de gasto y de ingreso, **cuando** registro un gasto, **entonces** solo se acepta una subcategoría de gasto; si indico una categoría (no una subcategoría) o una subcategoría de ingreso, recibo un 400.
5. **Dado** que otra persona tiene sus propias categorías, **cuando** intento ver, editar o crear una subcategoría dentro de una de ellas, o mover una subcategoría mía a una de ellas, **entonces** recibo un 404, igual que si no existiera.

**COI-2 — Archivar categorías y subcategorías sin perder el historial**

1. **Dado** que tengo "Transporte" con "Combustible" y "Peajes", **cuando** archivo "Transporte", **entonces** la categoría y sus dos subcategorías dejan de aparecer entre mis categorías activas y las veo si pido también las archivadas; si archivo solo "Peajes", "Transporte" y "Combustible" siguen activas.
2. **Dado** que "Peajes" está archivada, **cuando** registro un gasto en ella, **entonces** recibo un 400; lo mismo si creo o muevo una subcategoría dentro de una categoría archivada.
3. **Dado** que tengo gastos registrados en "Peajes", **cuando** la archivo, **entonces** esos gastos siguen mostrando "Transporte › Peajes" y siguen contando en mis resúmenes y en el dashboard.
4. **Dado** que archivé "Transporte" con sus subcategorías, **cuando** la reactivo, **entonces** vuelven a estar activas ella y las subcategorías que se archivaron con ella; una subcategoría que había archivado antes por separado sigue archivada, y reactivar una subcategoría dentro de una categoría archivada devuelve un 400.
5. **Dado** que otra persona tiene sus propias categorías, **cuando** intento archivar o reactivar una de ellas o de sus subcategorías, **entonces** recibo un 404, igual que si no existiera.

**COI-4 — Ver el gasto del mes por categoría y subcategoría en el dashboard**

1. **Dado** que tengo gastos este mes en varias subcategorías, **cuando** consulto el dashboard, **entonces** veo el gasto del mes por categoría, con su icono y su color, de mayor a menor, y dentro de cada una el desglose por subcategoría. Ya no aparece el desglose por grupo fijo.
2. **Dado** que tengo gasto este mes en más de 10 categorías, **cuando** consulto el dashboard, **entonces** veo las 9 categorías con más gasto y el resto sumado en "Otras".
3. **Dado** que moví "Peajes" de "Transporte" a "Vehículo", **cuando** consulto el dashboard, **entonces** los gastos de "Peajes" cuentan dentro de "Vehículo".
4. **Dado** que archivé "Peajes" después de registrar gastos en ella este mes, **cuando** consulto el dashboard, **entonces** esos gastos siguen contando dentro de su categoría.
5. **Dado** que este mes tengo un gasto eliminado y un ingreso, **cuando** consulto el dashboard, **entonces** ninguno de los dos suma en el desglose del gasto.

Además: `dotnet test "Aurora Coinly.slnx"` termina con 0 y la migración se aplica sobre una copia de los datos de staging sin errores.

## 3. Alcance

**Dentro:**
- Agregado `Category` con la entidad hija `Subcategory`, el value object `Icon`, y archivado y reactivación de los dos niveles.
- Transacciones registradas siempre en una subcategoría.
- Casos de uso y endpoints de categorías y subcategorías; ajustes en transacciones, presupuestos, resumen mensual y dashboard.
- Eliminación de `CategoryGroup`, `MaxDaysToReverse` y el borrado de categorías.
- Migración `RedesignCategories` con conversión mecánica de los datos existentes.

**Fuera de alcance:**
- Catálogo sugerido de categorías: COI-3, en su propio spec.
- Clasificación de presupuesto por categoría y evolución del gasto recurrente: feature de presupuestos.
- Reclasificar o migrar las categorías reales: no se hará; Coinly 2.0 arranca con la base vacía en producción, en su lanzamiento.
- Error de "deshacer pago" (no repone saldo, resumen ni presupuesto): feature posterior del rediseño.
- Multimoneda en el dashboard: roadmap.
- Token de concurrencia en `Category`: no se añade (ver riesgos).

## 4. Supuestos y decisiones

| # | Supuesto o decisión | Motivo |
|---|---|---|
| 1 | El spec cubre COI-1, COI-2 y COI-4; COI-3 va aparte. | Quitar `CategoryGroup` rompe el desglose por grupo del dashboard, así que COI-4 se toca igual; COI-3 decide sobre todo contenido. |
| 2 | `Subcategory` es entidad hija del agregado `Category`, en su propia tabla. Mover es una operación entre dos agregados `Category` guardados en un solo `SaveChanges`. | El agregado protege lo que cruza niveles (tipo, archivado, nombres). Se descartó una sola entidad con `ParentId` y dos agregados independientes. |
| 3 | El archivado de una subcategoría es efectivo: está archivada si lo está ella o su categoría. Archivar la categoría no escribe en sus subcategorías. | Reactivar la categoría devuelve solas las subcategorías que no se archivaron por separado (COI-2, criterio 4), sin registrar qué se archivó con ella. |
| 4 | El tipo de una categoría no cambia después de crearla. | Las subcategorías y sus transacciones heredan el tipo; cambiarlo convertiría gastos en ingresos. |
| 5 | Una categoría puede no tener subcategorías; al crearla se pueden enviar los nombres de las iniciales. | Crear "Transporte" con "Combustible" y "Peajes" en una sola llamada (COI-1, criterio 1). |
| 6 | Nombre de categoría único por usuario y tipo; nombre de subcategoría único dentro de su categoría. Sin distinguir mayúsculas y contando lo archivado. Repetido → 409. | Evita duplicados confusos y permite "Otros" en categorías distintas. Un archivado con el mismo nombre se reactiva en vez de duplicarse. |
| 7 | El icono es un identificador de texto que elige el front: minúsculas, dígitos y guiones, de 1 a 50 caracteres. No hay catálogo cerrado. | El conjunto de iconos es decisión del front y puede cambiar sin migraciones. |
| 8 | Desaparece `MaxDaysToReverse`: eliminar una transacción pendiente ya no tiene límite de días y deshacer un pago solo conserva el límite del método de pago. | Lo pide el feature; el plazo por categoría no aportaba. |
| 9 | `IsDeleted`/`DeletedOnUtc` de `Category` pasan a `IsArchived`/`ArchivedOnUtc`. Archivar lo archivado o reactivar lo activo → 400. | Archivar reemplaza a eliminar (COI-2). |
| 10 | Indicar el id de una categoría al registrar una transacción → 400 `Category.SubcategoryRequired`; un id inexistente o ajeno → 404. | COI-1, criterio 4, sin revelar datos de otros usuarios. |
| 11 | Hasta el feature de presupuestos, un presupuesto se ata a una categoría y recibe los pagos de todas sus subcategorías. Tras mover una subcategoría, sus pagos siguientes van al presupuesto de la nueva categoría; lo asignado no se recalcula. | Es el nivel natural para presupuestar y el cambio mínimo en `Budget`. |
| 12 | La lista de transacciones filtra por `categoryId` (todas sus subcategorías) o por `subcategoryId`. | Mantiene el filtro actual y añade el detalle. |
| 13 | Rutas bajo `categories`, con los cambios de estado por `PUT` en su propio segmento y 202, como manda `create-feature`. Desaparece `DELETE categories/{id}`. | Convención del repo. |
| 14 | Las respuestas de transacciones devuelven categoría (id, nombre, icono, color), subcategoría (id, nombre) y tipo. `Group` desaparece de todos los modelos. | COI-1, criterio 2: los cambios se ven en las transacciones. |
| 15 | La migración convierte los datos existentes: una subcategoría "General" por categoría, y cada transacción apunta a la de su categoría. | Staging migra al arrancar y tiene datos; no se reclasifica nada. |
| 16 | Dashboard: solo gastos no eliminados del mes, por fecha de transacción y con los pendientes; 9 categorías con sus subcategorías más el resto. `ExpensesByGroup` desaparece. | COI-4. Los pendientes y la fecha de transacción se mantienen como hoy. |
| 17 | Sin token de concurrencia (`xmin`) en `Category`. | Riesgo bajo; queda como hoy (última escritura gana). |
| 18 | Catálogo (COI-3), clasificación de presupuesto y error de "deshacer pago" fuera. | Ver alcance. |

## 5. Enfoques considerados

| Enfoque | Ventajas | Inconvenientes |
|---|---|---|
| **A (elegido): reemplazo en el sitio; la transacción guarda solo `SubcategoryId`** | Una sola fuente de verdad: al mover una subcategoría sus transacciones la acompañan sin escribir nada. Cambia lo justo y no deja modelo viejo. | Las lecturas de transacciones necesitan `Include(Subcategory).ThenInclude(Category)`. |
| B: reemplazo en el sitio; la transacción guarda `CategoryId` y `SubcategoryId` | El dashboard y los filtros por categoría no necesitan join. | Mover obliga a actualizar todas las transacciones, con una ventana de inconsistencia y dos campos que pueden contradecirse. |
| C: modelo nuevo en paralelo hasta el lanzamiento de 2.0 | No toca los datos actuales hasta 2.0. | Duplica categorías, transacciones, presupuestos y dashboard, y contradice el "de cero" de 2.0. |

Se eligió A: es el más simple, cumple mover y archivar sin efectos diferidos, y la conversión de la migración evita romper staging.

## 6. Diseño

### Domain

**`Category`** (agregado raíz, `Domain/Categories/Category.cs`):
- Propiedades: `UserId`, `Name`, `Type`, `Icon`, `Color`, `Notes`, `IsArchived`, `ArchivedOnUtc`, `CreatedOnUtc`, `UpdatedOnUtc` y `Subcategories` (`IReadOnlyCollection<Subcategory>` sobre `_subcategories`).
- Se eliminan `Group`, `MaxDaysToReverse`, `IsDeleted`, `DeletedOnUtc`, `Delete`, `IsAvailableToReverse` y el fichero `CategoryGroup.cs`.
- Métodos (todos devuelven `Result`; todos menos `Reactivate` fallan con `CategoryErrors.IsArchived` si la categoría está archivada):
  - `static Result<Category> Create(userId, name, type, icon, color, notes, IReadOnlyCollection<string> subcategoryNames, createdOnUtc)`: crea la categoría y sus subcategorías; nombres repetidos en la lista → `SubcategoryNameAlreadyExists`.
  - `Update(name, icon, color, notes, updatedOnUtc)`: el tipo no cambia.
  - `Result<Subcategory> AddSubcategory(name, createdOnUtc)`: nombre repetido → `SubcategoryNameAlreadyExists`.
  - `RenameSubcategory(subcategoryId, name, updatedOnUtc)`: inexistente → `SubcategoryNotFound`; archivada → `SubcategoryIsArchived`; repetido → `SubcategoryNameAlreadyExists`.
  - `MoveSubcategory(subcategoryId, Category target, movedOnUtc)`: `target.Id == Id` → `SameCategory`; otro tipo → `TypeMismatch`; origen o destino archivado → `IsArchived`; subcategoría archivada → `SubcategoryIsArchived`; nombre repetido en el destino → `SubcategoryNameAlreadyExists`. Quita la subcategoría de `_subcategories`, la reasigna a `target.Id` (método `internal` de `Subcategory`), la añade a la colección del destino y actualiza `UpdatedOnUtc` en las dos categorías.
  - `Archive(archivedOnUtc)` y `Reactivate(updatedOnUtc)`: solo cambian la categoría (los dos ponen `UpdatedOnUtc`). Reactivar una activa → `IsNotArchived`.
  - `ArchiveSubcategory(subcategoryId, archivedOnUtc)` y `ReactivateSubcategory(subcategoryId, updatedOnUtc)`: archivar una archivada → `SubcategoryIsArchived`; reactivar una activa → `SubcategoryIsNotArchived`; reactivar dentro de una categoría archivada → `IsArchived`.
- La unicidad del nombre de categoría cruza agregados: la comprueba el handler.

**`Subcategory`** (entidad hija, `Domain/Categories/Subcategory.cs`, sin `BaseEntity`):
- `Id` (asignado con `Guid.NewGuid()`), `CategoryId`, `Name`, `IsArchived`, `ArchivedOnUtc`, `CreatedOnUtc`, `UpdatedOnUtc` y la navegación `Category`.
- Calculadas: `Type => Category.Type` e `IsAvailable => !IsArchived && !Category.IsArchived`.
- `const int MaxNameLength = 100`. Factory y mutadores `internal`: solo `Category` la cambia.

**`Icon`** (value object, `Domain/Categories/Icon.cs`, `sealed record : IValueObject`):
- `const int MaxLength = 50`; `static Result<Icon> Create(string value)` con `IconErrors.Required`, `TooLong` e `InvalidFormat` (patrón `^[a-z0-9]+(-[a-z0-9]+)*$`). Mismo diseño que `Color`.

**`Transaction`:**
- `CategoryId`/`Category` pasan a `SubcategoryId`/`Subcategory`; `Type => Subcategory.Type`.
- `Create(..., Subcategory subcategory, ...)` falla con `IsArchived` si la categoría de la subcategoría está archivada, y con `SubcategoryIsArchived` si lo está la subcategoría (sustituye a la comprobación de `category.IsDeleted`).
- `Remove` y `UndoPayment` dejan de llamar a `CategoryIsAvailableToReverse`, que se elimina. `UndoPayment` conserva la comprobación del método de pago.

**`Budget`:**
- Sigue con `CategoryId`. `AssignTransaction` compara `transaction.Subcategory.CategoryId` con `CategoryId` (`Budget.cs:77`).

### Application

**`Categories/`** (una carpeta por caso de uso; handlers y validators `internal sealed`):

| Carpeta | Comando o consulta | Handler |
|---|---|---|
| `Create/` | `CreateCategoryCommand(Name, Type, Icon, Color, Notes, Subcategories)` → `Guid` | Nombre repetido (mismo usuario y tipo, sin distinguir mayúsculas, archivadas incluidas) → `NameAlreadyExists`. Construye `Icon` y `Color` y llama a `Category.Create`. |
| `Update/` | `UpdateCategoryCommand(Id, Name, Icon, Color, Notes)` | Misma comprobación de nombre, excluyendo la propia categoría. |
| `Archive/` | `ArchiveCategoryCommand(Id)` | `Archive`. |
| `Reactivate/` | `ReactivateCategoryCommand(Id)` | `Reactivate`. |
| `CreateSubcategory/` | `CreateSubcategoryCommand(CategoryId, Name)` → `Guid` | `AddSubcategory`. |
| `UpdateSubcategory/` | `UpdateSubcategoryCommand(CategoryId, SubcategoryId, Name)` | `RenameSubcategory`. |
| `MoveSubcategory/` | `MoveSubcategoryCommand(CategoryId, SubcategoryId, TargetCategoryId)` | Carga las dos categorías del usuario (si falta alguna → `NotFound`), llama a `MoveSubcategory` y guarda una vez. |
| `ArchiveSubcategory/` | `ArchiveSubcategoryCommand(CategoryId, SubcategoryId)` | `ArchiveSubcategory`. |
| `ReactivateSubcategory/` | `ReactivateSubcategoryCommand(CategoryId, SubcategoryId)` | `ReactivateSubcategory`. |
| `GetList/` | `GetCategoryListQuery(TransactionType? Type, bool ShowArchived)` | Categorías con sus subcategorías, por nombre. Sin `ShowArchived` oculta las categorías archivadas y las subcategorías archivadas. |
| `GetById/` | `GetCategoryByIdQuery(Id)` | La categoría con todas sus subcategorías y su estado. |
| `Delete/` | — | Se elimina. |

- Los comandos cargan con `.Include(x => x.Subcategories)` y filtran por `x.UserId == userContext.UserId`; una categoría ajena o inexistente → `CategoryErrors.NotFound`.
- Modelos: `CategoryModel(CategoryId, Name, Type, Icon, Color, Notes, IsArchived, Subcategories)` y `SubcategoryModel(SubcategoryId, Name, IsArchived)`, donde `IsArchived` es el efectivo.
- Validators: nombres de 3 a 100 caracteres (categoría y subcategoría); `Type` dentro del enum; `Icon` con una nueva extensión `MustBeValidIcon()` en `Abstractions/Validations/IconRuleExtensions.cs`, junto a `MustBeValidColor()`; `Notes` hasta `Category.MaxNotesLength`; nombres iniciales de subcategorías no vacíos y sin repetir.

**`Transactions/`:**
- `CreateExpenseTransactionCommand` y `CreateIncomeTransactionCommand`: `CategoryId` pasa a `SubcategoryId`. El handler busca en `dbContext.Subcategories` con `Include(x => x.Category)` y `x.Category.UserId == userContext.UserId`:
  - no existe, pero el id es de una categoría del usuario → `SubcategoryRequired` (400);
  - no existe → `SubcategoryNotFound` (404);
  - tipo distinto del de la transacción → `InvalidType` (400);
  - categoría archivada → `IsArchived` (400) y subcategoría archivada → `SubcategoryIsArchived` (400), desde `Transaction.Create`.
- `GetTransactionListQuery`: `CategoryId?` (filtra por `x.Subcategory.CategoryId`) y `SubcategoryId?`.
- `TransactionCategoryModel(CategoryId, CategoryName, SubcategoryId, SubcategoryName, Type, Icon, Color)`, sin `Group`.
- Los `Include(x => x.Category)` de `GetById`, `GetList`, `Process` y `UndoPayment` pasan a `Include(x => x.Subcategory).ThenInclude(x => x.Category)`. `Remove` deja de necesitarlo.

**`Budgets/` y `Summary/`:**
- `AddTransactionToBudgetHandler` y `RemoveTransactionFromBudgetHandler` cargan la transacción con su subcategoría y buscan el presupuesto por `transaction.Subcategory.CategoryId`.
- `AddSummaryTransactionHandler` carga `Subcategory.Category` para conocer el tipo.
- `BudgetModel` y los handlers de consulta de presupuestos dejan de leer `Group` si lo exponen.

**`Dashboard/` (COI-4):**
- `GetExpensesByCategory`: gastos del usuario con `TransactionDate` en el mes y `Status != Removed`. Suma en la base de datos agrupando por subcategoría (proyección con id y nombre de categoría y subcategoría, icono, color e importe) y arma en memoria las categorías ordenadas de mayor a menor, cada una con sus subcategorías también ordenadas. Si hay más de 10, quedan 9 y el resto se suma en una entrada con `CategoryId = null` y nombre `Others`, sin desglose; el front la muestra como "Otras".
- Modelos: `CategoryExpense(Guid? CategoryId, string Name, string? Icon, string? Color, decimal Amount, IReadOnlyCollection<SubcategoryExpense> Subcategories)` y `SubcategoryExpense(Guid SubcategoryId, string Name, decimal Amount)`.
- Desaparecen `GetExpensesByGroup`, `CategoryGroupExpense` y `ExpensesByGroup`. `DashboardTransactionCategoryModel` pierde `Group` y gana la subcategoría; las demás consultas del handler que leen `x.Category.Type` pasan a `x.Subcategory.Category.Type`.

### Infrastructure

- `CategoryConfiguration`: sin `Group`; `IsArchived`/`ArchivedOnUtc`; `OwnsOne(x => x.Icon, y => y.Property(i => i.Value).HasColumnName("icon").HasMaxLength(Icon.MaxLength))`; `HasIndex(x => x.UserId)`.
- `SubcategoryConfiguration` (nueva): tabla `subcategories`, `HasKey(x => x.Id)`, `Name` con `HasMaxLength(Subcategory.MaxNameLength)` y `HasOne(x => x.Category).WithMany(x => x.Subcategories).HasForeignKey(x => x.CategoryId).IsRequired()`.
- `TransactionConfiguration`: `HasOne(x => x.Subcategory).WithMany().HasForeignKey(x => x.SubcategoryId).IsRequired()` en lugar de la relación con `Category`.
- Sin índices únicos de nombre: la unicidad la garantizan el handler y el agregado, y un índice sobre los datos actuales de staging podría fallar.
- `DbSet<Subcategory> Subcategories` en `ICoinlyDbContext` y `ApplicationDbContext`.

### API

En `Endpoints/Categories/`, un endpoint por fichero:

| Endpoint | Ruta | Éxito | Errores |
|---|---|---|---|
| `CreateCategory` | `POST categories` | 201 + `Guid` | 400, 409 |
| `UpdateCategory` | `PUT categories/{id}` | 202 | 400, 404, 409 |
| `ArchiveCategory` | `PUT categories/{id}/archive` | 202 | 400, 404 |
| `ReactivateCategory` | `PUT categories/{id}/reactivate` | 202 | 400, 404 |
| `CreateSubcategory` | `POST categories/{id}/subcategories` | 201 + `Guid` | 400, 404, 409 |
| `UpdateSubcategory` | `PUT categories/{id}/subcategories/{subcategoryId}` | 202 | 400, 404, 409 |
| `MoveSubcategory` | `PUT categories/{id}/subcategories/{subcategoryId}/move` (cuerpo `{ targetCategoryId }`) | 202 | 400, 404, 409 |
| `ArchiveSubcategory` | `PUT categories/{id}/subcategories/{subcategoryId}/archive` | 202 | 400, 404 |
| `ReactivateSubcategory` | `PUT categories/{id}/subcategories/{subcategoryId}/reactivate` | 202 | 400, 404 |
| `GetCategories` | `GET categories?type=&archived=` | 200 | — |
| `GetCategoryById` | `GET categories/{id}` | 200 | 404 |

- Se elimina `DeleteCategory`. El parámetro `deleted` del listado pasa a `archived`.
- `CreateExpenseTransaction` y `CreateIncomeTransaction` reciben `subcategoryId`; `GetTransactions` acepta `categoryId` y `subcategoryId`.
- `Aurora.Coinly.Api.http` se actualiza con las rutas nuevas.

### Cómo se cumple cada criterio

| Criterio | Dónde |
|---|---|
| COI-1.1 | `Category.Create` con `subcategoryNames`; `CreateCategoryCommand` sin grupo ni días; `Subcategory.Type` heredado. |
| COI-1.2 | `Update` y `RenameSubcategory`; las transacciones leen nombre, icono y color a través de `Subcategory.Category`. |
| COI-1.3 | `MoveSubcategory`; la transacción solo guarda `SubcategoryId`, así que la acompaña; otro tipo → `TypeMismatch` (400). |
| COI-1.4 | `CreateExpenseTransactionHandler`: categoría → `SubcategoryRequired`, ingreso → `InvalidType`. |
| COI-1.5 | Filtro por `UserId` en todas las cargas, incluido el destino de `MoveSubcategory` → `NotFound` (404). |
| COI-2.1 | Archivado efectivo; `GetCategoryListQuery(ShowArchived)`. |
| COI-2.2 | `Transaction.Create` con `IsAvailable`; `AddSubcategory` y `MoveSubcategory` rechazan categorías archivadas. |
| COI-2.3 | Las transacciones conservan `SubcategoryId`; resumen y dashboard no filtran por archivado. |
| COI-2.4 | `Reactivate` solo cambia la categoría; `ReactivateSubcategory` dentro de una archivada → `IsArchived` (400). |
| COI-2.5 | Filtro por `UserId` en archivar y reactivar → `NotFound` (404). |
| COI-4.1 | `CategoryExpense` con icono, color y `Subcategories`; sin `ExpensesByGroup`. |
| COI-4.2 | Top 9 más `Others`. |
| COI-4.3 | Agrupación por la categoría actual de la subcategoría. |
| COI-4.4 | La consulta no filtra por archivado. |
| COI-4.5 | `Status != Removed` y tipo `Expense`. |

## 7. Errores y códigos HTTP

| Caso | Error | HTTP |
|---|---|---|
| La categoría no existe o es de otro usuario | `Category.NotFound` | 404 |
| La subcategoría no existe o es de otro usuario | `Category.SubcategoryNotFound` | 404 |
| Ya hay una categoría del mismo tipo con ese nombre | `Category.NameAlreadyExists` | 409 |
| Ya hay una subcategoría con ese nombre en la categoría (crear, renombrar, mover) | `Category.SubcategoryNameAlreadyExists` | 409 |
| Operar sobre una categoría archivada, registrar una transacción en una de sus subcategorías, o archivarla dos veces | `Category.IsArchived` | 400 |
| Reactivar una categoría activa | `Category.IsNotArchived` | 400 |
| Operar sobre una subcategoría archivada, o registrar una transacción en ella | `Category.SubcategoryIsArchived` | 400 |
| Reactivar una subcategoría activa | `Category.SubcategoryIsNotArchived` | 400 |
| Se indicó una categoría al registrar una transacción | `Category.SubcategoryRequired` | 400 |
| La subcategoría no es del tipo de la transacción | `Category.InvalidType` | 400 |
| Mover a una categoría de otro tipo | `Category.TypeMismatch` | 400 |
| Mover a la misma categoría | `Category.SameCategory` | 400 |
| Icono vacío, demasiado largo o con formato inválido | `Icon.Required`, `Icon.TooLong`, `Icon.InvalidFormat` | 400 |
| Entrada inválida (nombres, tipo, nombres iniciales repetidos) | `ValidationError` | 400 |

- Se eliminan `Category.IsDeleted` y `Category.IsUnavailableToReverse`.
- Se corrige el código de `CategoryErrors.NotFound`: hoy es `"Category.Found"` (`CategoryErrors.cs:6`) y pasa a `"Category.NotFound"`.

## 8. Datos y migraciones

Una migración, `RedesignCategories`. Se genera con `dotnet ef` y se completa a mano con `migrationBuilder.Sql` para convertir los datos: es una excepción deliberada a "migraciones tal como salen del scaffold", porque staging tiene datos.

**`Up`, en este orden:**
1. Crea `subcategories` (`id`, `category_id` con FK a `categories`, `name`, `is_archived`, `archived_on_utc`, `created_on_utc`, `updated_on_utc`) y su índice por `category_id`.
2. Añade `categories.icon` `NOT NULL` con valor por defecto `'tag'` para las filas existentes.
3. Renombra `categories.is_deleted` → `is_archived` y `deleted_on_utc` → `archived_on_utc`: lo eliminado hoy queda archivado.
4. Inserta una subcategoría "General" por cada categoría (`gen_random_uuid()`, `is_archived = false`, `created_on_utc` de la categoría).
5. Añade `transactions.subcategory_id` nullable, lo rellena con la "General" de la categoría de cada transacción, lo pasa a `NOT NULL`, crea su FK y su índice, y borra la FK, el índice y la columna `category_id`.
6. Borra `categories.group` y `categories.max_days_to_reverse`, y crea el índice de `categories.user_id`.

**`Down`:** recrea `transactions.category_id` a partir de `subcategories.category_id`, repone `group = 'Other'` y `max_days_to_reverse = 0`, deshace los renombres, borra `icon` y la tabla `subcategories`. Las subcategorías creadas después de la migración se pierden al bajar: sus transacciones pasan a su categoría.

- Staging aplica la migración al arrancar; producción la aplica a mano. Como 2.0 arranca vacía en producción, en la práctica solo importa en staging.
- `budgets.category_id` no cambia.
- Outbox: los eventos de transacción llevan solo ids. `BudgetUpdatedEvent` serializa `Budget` con su `Category`; Newtonsoft ignora el `Group` que sobre en las filas pendientes, así que siguen deserializando.
- La rule `startup-and-migrations.md` se actualiza con `RedesignCategories` y su conversión.
- La rule `domain-model.md` se actualiza: las categorías se archivan (no se eliminan) y `CategoryGroup` desaparece de la lista de enums.

## 9. Tests

- **Domain (`Aurora.Coinly.Domain.UnitTests`):**
  - `CategoryTests`, reescritos: creación con subcategorías y tipo heredado (COI-1.1); nombres iniciales repetidos; `Update` (COI-1.2); `AddSubcategory`, `RenameSubcategory` y `MoveSubcategory` en sus casos válido, misma categoría, otro tipo (COI-1.3), origen o destino archivado (COI-2.2) y nombre repetido; `Archive`/`Reactivate` con archivado efectivo (COI-2.1), subcategoría archivada por separado que sigue archivada y reactivación dentro de una categoría archivada (COI-2.4), y archivar o reactivar dos veces.
  - `IconTests`, nuevos: válido, vacío, demasiado largo y formato inválido.
  - `TransactionTests`: crear en una subcategoría archivada o dentro de una categoría archivada falla (COI-2.2); `Remove` y `UndoPayment` ya no dependen de la categoría.
  - `BudgetTests`: `AssignTransaction` asigna por la categoría de la subcategoría.
  - Builders `CategoryData`, `TransactionData` y `BudgetData` actualizados.
- **Application (`Aurora.Coinly.Application.UnitTests`):**
  - `CreateCategoryHandler`: nombre repetido → `NameAlreadyExists`.
  - `MoveSubcategoryHandler`: destino de otro usuario → `NotFound` (COI-1.5).
  - `ArchiveCategoryHandler`: categoría de otro usuario → `NotFound` (COI-2.5).
  - `CreateExpenseTransactionHandler`: id de categoría → `SubcategoryRequired`, subcategoría ajena → `SubcategoryNotFound`, subcategoría de ingreso → `InvalidType` (COI-1.4, COI-1.5).
  - `GetCategoryListHandler`: oculta lo archivado salvo que se pida (COI-2.1) y no devuelve datos de otro usuario.
  - `GetDashboardSummaryHandler`: excluye eliminados e ingresos (COI-4.5), 9 más `Others` (COI-4.2), cuenta lo archivado (COI-4.4) y la subcategoría movida bajo su categoría nueva (COI-4.3), con icono, color y subcategorías (COI-4.1). Si `MockDbSetHelper` no soporta la agrupación, estos casos pasan a la verificación manual.
- **Arquitectura:** sin cambios en los tests. Cubren los comandos, consultas, handlers, validators y endpoints nuevos, el value object `Icon` y `IconErrors`.
- **Verificación manual:**
  - Aplicar la migración sobre una copia de los datos de staging en `docker compose` y comprobar que cada transacción apunta a la "General" de su categoría y que `Down` vuelve atrás.
  - Recorrer las rutas nuevas con `Aurora.Coinly.Api.http`: crear, editar, mover, archivar y reactivar (COI-1, COI-2), y ver que una transacción muestra los datos nuevos tras renombrar (COI-1.2) y conserva "Transporte › Peajes" tras archivar (COI-2.3).
  - Mover una subcategoría con transacciones y comprobar que EF actualiza su `category_id` y no la borra como huérfana.

## 10. Riesgos y preguntas abiertas

- **Re-parentado en EF:** sacar una subcategoría de una colección y añadirla a otra en el mismo `SaveChanges` debe producir un `UPDATE` de `category_id`, no un `DELETE` por huérfana. Si EF la marca como borrada, `MoveSubcategory` cambiará solo la FK y el handler no tocará las colecciones; se comprueba en la verificación manual.
- **Nombres repetidos por concurrencia:** sin índice único, dos peticiones simultáneas pueden crear el mismo nombre. Es improbable con un solo usuario por cuenta y no rompe datos; se acepta.
- **Migración editada a mano:** el SQL de conversión no lo cubren los tests. Hay que probarla sobre una copia de staging antes de fusionar en `staging`, donde un fallo tumbaría el despliegue.
- **Contrato de la API:** cambian rutas y campos de categorías, transacciones y dashboard sin versionado. El front de Coinly tiene que adaptarse a la vez.
- **Presupuestos atados a categorías:** es provisional hasta el feature de presupuestos, que puede cambiar el nivel de asignación.
