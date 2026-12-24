# Métodos de pago de contado y de crédito — Diseño

**Fecha:** 2026-12-23
**Estado:** Implementado
**Tickets:** COI-5, COI-6, COI-7, COI-8
**Rama:** `feature/payment-method-redesign` · **PR:** #14
**Plan:** `docs/features/2026-002-payment-method-redesign/payment-method-redesign.plan.md`

## 1. Contexto y problema

Un `PaymentMethod` siempre exige un wallet y lleva tres atributos que aportan poco: `AllowRecurring`, `AutoMarkAsPaid` y `MaxDaysToReverse` (`src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs:13-16`). No dice si lo que se paga con él ya salió del bolsillo o se debe: al registrar un gasto, la persona lo indica con `MakePayment` y elige el wallet (`src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionHandler.cs:67`).

Al revisar el código aparecieron además tres problemas en lo que toca este cambio, vistos al leerlo y sin reproducir:

- **Meses cortos:** la fecha máxima de pago se construye con el día de pago tal cual (`CreateExpenseTransactionHandler.cs:110`), así que con día 31 falla en los meses de menos días.
- **Monedas distintas:** `Transaction.Pay` compara el saldo sin comprobar antes la moneda (`src/Aurora.Coinly.Domain/Transactions/Transaction.cs:90`), y los operadores de `Money` lanzan una excepción si difieren: un 500 en lugar de un 400.
- **Eliminar un wallet en uso:** la regla existe (`src/Aurora.Coinly.Domain/Wallets/Wallet.cs:255`), pero `DeleteWalletHandler` no carga los métodos (`src/Aurora.Coinly.Application/Wallets/Delete/DeleteWalletHandler.cs:14`), así que nunca encuentra ninguno.

Este spec cubre las cuatro historias del feature `docs/features/2026-002-payment-method-redesign/feature.md`:

- `docs/features/2026-002-payment-method-redesign/COI-5-cash-and-credit-methods.story.md`
- `docs/features/2026-002-payment-method-redesign/COI-6-method-archiving.story.md`
- `docs/features/2026-002-payment-method-redesign/COI-7-cash-expense.story.md`
- `docs/features/2026-002-payment-method-redesign/COI-8-credit-expense.story.md`

## 2. Objetivo y criterios de éxito

El método de pago dice cuándo sale el dinero, y registrar un gasto depende de eso y no de lo que marque la persona. Criterios de aceptación de las historias, tal como se aprobaron:

**COI-5 — Definir métodos de pago de contado y de crédito**

1. **Dado** que tengo el wallet "Banco", **cuando** creo el método de contado "Débito" con ese wallet, **entonces** lo veo en mi lista como de contado y con su wallet. Si no indico wallet, está eliminado, o envío día de corte o de pago, recibo un 400.
2. **Dado** que tengo una tarjeta que corta el 20 y se paga el 5, **cuando** creo el método de crédito "Visa" con esos días, **entonces** lo veo como de crédito, con sus dos días y sin wallet. Si falta un día, no está entre 1 y 31, o envío un wallet, recibo un 400.
3. **Dado** que ya tengo "Débito" y "Visa", **cuando** los edito, **entonces** puedo cambiar el nombre y las notas de ambos, el wallet de "Débito" y los días de "Visa", con las mismas reglas que al crearlos. El tipo no se puede cambiar.
4. **Dado** que "Débito" está activo y usa "Banco", **cuando** intento eliminar "Banco", **entonces** recibo un 400 y el wallet sigue activo. Si antes asigno otro wallet a "Débito" y ningún otro método activo usa "Banco", puedo eliminarlo.
5. **Dado** que otra persona tiene sus propios wallets y métodos de pago, **cuando** intento usar uno de sus wallets en mi método, o ver o editar uno de sus métodos, **entonces** recibo un 404, igual que si no existiera.

**COI-6 — Archivar y reactivar métodos de pago**

1. **Dado** que tengo el método activo "Visa", **cuando** lo archivo, **entonces** deja de aparecer en mi lista y lo veo si pido también los archivados. Si intento registrar un gasto con él, editarlo o marcarlo como método por defecto, recibo un 400.
2. **Dado** que tengo gastos registrados con "Visa", unos pagados y otros pendientes, **cuando** la archivo, **entonces** todos siguen mostrando "Visa" y puedo pagar los pendientes con normalidad.
3. **Dado** que "Visa" es mi método por defecto, **cuando** la archivo, **entonces** me quedo sin método por defecto hasta que elija otro. Al reactivarla, no recupera esa marca.
4. **Dado** que archivé un método, **cuando** lo reactivo, **entonces** vuelve a mi lista y puedo usarlo en gastos nuevos. Si es de contado y su wallet ya se eliminó, recibo un 400, salvo que indique otro wallet activo mío al reactivarlo.
5. **Dado** que otra persona tiene sus propios métodos de pago y wallets, **cuando** intento archivar o reactivar uno de sus métodos, o reactivar el mío con uno de sus wallets, **entonces** recibo un 404, igual que si no existiera.

**COI-7 — Registrar un gasto de contado**

1. **Dado** que "Débito" es de contado y usa el wallet "Banco", con 100 USD disponibles, **cuando** registro un gasto de 30 USD con "Débito", **entonces** el gasto queda pagado con la fecha del gasto, "Banco" baja a 70 USD disponibles y su historial muestra el retiro. Si intento deshacer ese pago, recibo un 400 y el gasto sigue pagado.
2. **Dado** que "Banco" tiene 100 USD disponibles y no permite saldo negativo, **cuando** registro un gasto de 150 USD con "Débito", **entonces** recibo un 400, el gasto no se registra y el saldo no cambia. Si el wallet permite saldo negativo, el gasto se registra y el saldo queda en -50 USD.
3. **Dado** que "Banco" está en USD, **cuando** registro con "Débito" un gasto en otra moneda, **entonces** recibo un 400 y no se registra nada.
4. **Dado** que registré un gasto de contado, **cuando** pasan unos segundos, **entonces** cuenta en el resumen de su mes y, si su categoría tiene presupuesto en esa fecha, también en él.
5. **Dado** que otra persona tiene sus propios métodos de pago, **cuando** intento registrar un gasto con uno de ellos, **entonces** recibo un 404, igual que si no existiera.

**COI-8 — Registrar un gasto a crédito**

1. **Dado** que "Visa" es de crédito, corta el 20 y se paga el 5, **cuando** registro con ella un gasto del 10 de marzo, **entonces** queda pendiente, sin wallet, con fecha máxima de pago el 5 de abril y sin mover ningún saldo. Si el gasto es del 20 de marzo o de después, hasta fin de mes, la fecha es el 5 de mayo.
2. **Dado** que otra tarjeta corta el 15 y se paga el 31, **cuando** registro un gasto del 10 de abril, **entonces** la fecha máxima es el 30 de abril; si es del 20 de enero, es el último día de febrero. El día de corte se ajusta igual en los meses cortos.
3. **Dado** que tengo un gasto pendiente de "Visa", **cuando** lo pago desde un wallet mío, **entonces** queda pagado y el saldo del wallet baja. Si el wallet está en otra moneda, o no tiene saldo y no permite saldo negativo, recibo un 400 y el gasto sigue pendiente.
4. **Dado** que tengo un gasto a crédito, **cuando** aún está pendiente, **entonces** no cuenta en mi resumen mensual ni en mi presupuesto. Unos segundos después de pagarlo, cuenta en la fecha en que lo pagué.
5. **Dado** que otra persona tiene sus propios métodos, gastos y wallets, **cuando** intento registrar un gasto con uno de sus métodos, pagar uno de sus gastos o pagar el mío desde uno de sus wallets, **entonces** recibo un 404, igual que si no existiera.

## 3. Alcance

**Dentro:**
- Tipo del método de pago (contado o crédito), con wallet o días según el tipo.
- Archivado y reactivación, en lugar del borrado.
- Registro de gastos según el tipo del método, y cálculo de la fecha máxima de pago.
- Comprobación de moneda al pagar, y rechazo de deshacer el pago de un gasto de contado.
- Corrección de la eliminación de un wallet con métodos activos.
- Actualización de `README.md` y de las rules afectadas.

**Fuera de alcance:**
- Anular un gasto de contado y corregir "deshacer pago" en crédito e ingresos: feature de reingeniería de transacciones, antes de lanzar Coinly 2.0.
- Decidir si el presupuesto cuenta un gasto a crédito en la fecha de compra: feature de presupuestos.
- Convertir o clasificar los métodos de pago existentes: no se hará.
- Cuotas, límite de crédito, intereses, pago mínimo y pagos parciales: otro feature, si se decide hacerlo.
- Archivar wallets: se siguen eliminando como hoy.
- Token de concurrencia en `Wallet`: sigue como hueco conocido en `.claude/rules/concurrency.md`.

## 4. Supuestos y decisiones

| # | Supuesto o decisión | Motivo |
|---|---|---|
| 1 | El tipo se llama `Immediate` (contado) o `Credit` (crédito). | `WalletType.Cash` ya significa efectivo, y un débito también es contado. |
| 2 | El tipo es obligatorio al crear (si falta, 400), no cambia después y no se envía al editar. | COI-5.3. Sin esta regla, un tipo ausente se leería como el primer valor del enum. |
| 3 | Al reactivar, indicar un wallet es opcional. En contado reemplaza al anterior aunque siguiera activo; en crédito → 400. | COI-6.4. Un método archivado no se puede editar. |
| 4 | Archivar algo archivado o reactivar algo activo → 400. | Igual que en categorías. |
| 5 | Los nombres de métodos pueden repetirse. | Como hoy. |
| 6 | El primer método que crea una persona es el predeterminado. Si después archiva todos, el siguiente no lo es salvo que lo pida. | COI-6.3: se queda sin predeterminado hasta que elija otro. |
| 7 | El día de corte y el de pago se ajustan al último día del mes. Con corte 31, una compra del 30 de abril ya pasa al siguiente periodo. | COI-8.2. |
| 8 | Los ingresos también ganan la comprobación de moneda. | Comparten `Transaction.Pay`; pasan de un error interno a un 400. |
| 9 | Deshacer un pago a crédito o un ingreso sigue igual, con su error conocido; solo pierde el límite de días. | El feature lo deja para la reingeniería de transacciones. |
| 10 | Las reglas de cada tipo viven en `PaymentMethod` y fallan con errores propios. Los validators solo revisan formato y rangos. | La entidad es la invariante. |
| 11 | El cálculo de la fecha máxima sale del handler y vive en `BillingCycle`; `PaymentMethod` lo usa. | Es la parte con más casos límite y así se prueba sola. |
| 12 | `IsDeleted` pasa a `IsArchived` y el filtro `deleted` del listado a `archived`. `DELETE methods/{id}` se sustituye por `PUT` de archivar y reactivar. | Archivar reemplaza a eliminar. |
| 13 | Las respuestas de transacciones incluyen el tipo del método. | El front sabe cuándo no ofrecer "deshacer pago". |
| 14 | La API cambia sin versionado. | Como en la reingeniería de categorías; el front se adapta a la vez. |
| 15 | La migración solo cambia el esquema, sin SQL de conversión. Las filas existentes quedan como `Immediate` por el valor inicial de la columna. | Coinly 2.0 empieza de cero. El valor es válido porque todas tienen wallet, y evita que staging falle al leerlas. |
| 16 | Se acepta el riesgo de dos operaciones simultáneas sobre un mismo wallet. | Ya está documentado; protegerlo cambia todos los handlers que mueven dinero. |
| 17 | Un solo spec, una rama y un PR para las cuatro historias. | Comparten la entidad y el registro del gasto. |
| 18 | El `README.md` se actualiza en el mismo PR. | Cambian funciones públicas. |
| 19 | Las respuestas de métodos de pago resumen el wallet y dejan de incluir sus saldos. | Los saldos se consultan en wallets. |

## 5. Enfoques considerados

| Enfoque | Ventajas | Inconvenientes |
|---|---|---|
| **A (elegido): un `PaymentMethod` con tipo y un value object `BillingCycle`** | Los dos días van siempre juntos. El cálculo de fechas queda aislado y fácil de probar. Sigue el patrón de `Color` e `Icon`. | Un value object más, con su catálogo de errores. |
| B: un `PaymentMethod` con tipo y campos opcionales sueltos | Lo mínimo que hay que escribir. | La entidad acumula combinaciones que comprobar y el cálculo de fechas. |
| C: una clase por tipo, con herencia | Un método de contado no puede tener días ni por error. | Choca con la convención de entidades `sealed` con un único `Create`, complica las consultas y sería la primera herencia del dominio, para dos tipos. |

Se eligió A: cuesta poco más que B y saca de la entidad la parte con más casos límite.

## 6. Diseño

### Domain

**`PaymentMethodType`** (`Domain/Methods/PaymentMethodType.cs`): enum `Immediate`, `Credit`.

**`BillingCycle`** (value object, `Domain/Methods/BillingCycle.cs`, `sealed record : IValueObject`, con `BillingCycleErrors`):
- `StatementCutoffDay` y `SuggestedPaymentDay`; constantes `MinDay = 1` y `MaxDay = 31`.
- `static Result<BillingCycle> Create(int statementCutoffDay, int suggestedPaymentDay)`: cada día fuera de rango falla con su error.
- `DateOnly GetMaxPaymentDate(DateOnly transactionDate)`: parte del mes de la compra y suma un mes si la compra es del día de corte o posterior, y otro si `StatementCutoffDay > SuggestedPaymentDay`. El resultado es el día de pago en el mes obtenido.
  - El día de corte se ajusta al último día del mes de la compra, y el de pago al último día del mes de destino. La comparación entre ambos usa los valores sin ajustar.

**`PaymentMethod`** (agregado raíz; pasa a la forma de dos constructores de `domain-entity`):
- Gana `Type`, `BillingCycle?`, `IsArchived` y `ArchivedOnUtc`. `WalletId` y `Wallet` pasan a ser opcionales.
- Pierde `AllowRecurring`, `AutoMarkAsPaid`, `MaxDaysToReverse`, `SuggestedPaymentDay`, `StatementCutoffDay`, `IsDeleted`, `DeletedOnUtc`, `Delete` e `IsAvailableToReverse`.
- `static Result<PaymentMethod> Create(userId, name, isDefault, type, Wallet? wallet, BillingCycle? billingCycle, notes, createdOnUtc)`.
- `Update(name, Wallet? wallet, BillingCycle? billingCycle, notes, updatedOnUtc)`: no recibe el tipo; reemplaza wallet y `BillingCycle` por los recibidos.
- `Create` y `Update` comprueban el nombre (obligatorio, hasta `MaxNameLength`, sin espacios en los extremos) y los datos del tipo:

| Tipo | Wallet | `BillingCycle` |
|---|---|---|
| `Immediate` | obligatorio (`WalletRequired`) y no eliminado (`WalletErrors.IsDeleted`) | no permitido (`BillingCycleNotAllowed`) |
| `Credit` | no permitido (`WalletNotAllowed`) | obligatorio (`BillingCycleRequired`) |

- `Archive(archivedOnUtc)`: archiva y pone `IsDefault = false`.
- `Reactivate(Wallet? wallet, updatedOnUtc)`: en `Immediate` usa el wallet indicado o, si no hay, el actual, y comprueba solo la columna del wallet; en `Credit`, un wallet indicado → `WalletNotAllowed`. No devuelve la marca de predeterminado. Necesita `Wallet` cargado.
- `GetMaxPaymentDate(transactionDate)`: en `Immediate` devuelve la fecha del gasto; en `Credit` la calcula `BillingCycle`.
- `Update`, `Archive`, `SetAsDefault` y `SetAsNotDefault` fallan con `IsArchived` en un método archivado; `Reactivate` falla con `IsNotArchived` en uno activo.

**`Transaction`**:
- `Create` falla con `PaymentMethodErrors.IsArchived` si el método está archivado.
- `Pay` comprueba la moneda del wallet antes que el saldo → `WalletErrors.CurrenciesNotMatch`.
- `UndoPayment(unpaidOnUtc)` pierde el parámetro `today`. Tras comprobar que está pagada, falla con `TransactionErrors.ImmediatePaymentNotReversible` si el método es `Immediate`. Crédito e ingresos siguen como hoy.

**`Wallet`**: `Delete` falla si tiene métodos no archivados (`!x.IsArchived`).

**Eventos de dominio:** ninguno nuevo. `Pay` ya lanza `TransactionPaidEvent`, que actualiza el resumen mensual y el presupuesto por el outbox.

### Application

Handlers y validators `internal sealed`. En los handlers que se tocan, el parámetro pasa de `request` a `command` o `query`.

**`Methods/`**

| Carpeta | Comando o consulta | Handler |
|---|---|---|
| `Create/` | `CreatePaymentMethodCommand(Name, IsDefault, PaymentMethodType? Type, WalletId?, StatementCutoffDay?, SuggestedPaymentDay?, Notes)` → `Guid` | Carga el wallet si se indica, construye el `BillingCycle` si llegan los días y llama a `Create`. |
| `Update/` | `UpdatePaymentMethodCommand(Id, Name, WalletId?, StatementCutoffDay?, SuggestedPaymentDay?, Notes)` | Igual, sobre el método cargado. |
| `Archive/` | `ArchivePaymentMethodCommand(Id)` | `Archive`. Sustituye a `Delete/`, que se elimina. |
| `Reactivate/` | `ReactivatePaymentMethodCommand(Id, WalletId?)` | Carga el método con `Include(x => x.Wallet)` y el wallet nuevo si se indica. |
| `SetDefault/` | `SetDefaultPaymentMethodCommand(Id)` | El filtro del predeterminado actual pasa de `!IsDeleted` a `!IsArchived`. |
| `GetList/` | `GetPaymentMethodListQuery(ShowArchived)` | Métodos por nombre; sin `ShowArchived` oculta los archivados. |
| `GetById/` | `GetPaymentMethodByIdQuery(Id)` | El método, esté o no archivado. |

- Métodos y wallets se cargan con `x.UserId == userContext.UserId`. Sin resultado → `PaymentMethodErrors.NotFound` o `WalletErrors.NotFound`.
- En `Create`, el método es predeterminado si la persona no tiene ninguno, archivados incluidos, o si lo pide. Al pedirlo, se quita la marca solo al predeterminado **activo**: una fila antigua eliminada puede conservarla.
- Validators: `Type` presente y dentro del enum; nombre con `MustBeValidName(PaymentMethod.MaxNameLength)`; días entre 1 y 31, y los dos o ninguno; `WalletId` no vacío si se indica; `Notes` hasta `PaymentMethod.MaxNotesLength`.
- `PaymentMethodModel` se divide en `PaymentMethodResponse` (`GetById/`) y `PaymentMethodSummaryResponse` (`GetList/`): id, nombre, tipo, predeterminado, wallet, los dos días, archivado y notas. El wallet es un registro anidado, `PaymentMethodWalletResponse` y `PaymentMethodWalletSummaryResponse`, con id, nombre, tipo, color y moneda.

**`Transactions/`**
- `CreateExpenseTransactionCommand` pierde `MakePayment` y `WalletId`. El handler carga la subcategoría como hoy y el método con `Include(x => x.Wallet)`, pide `GetMaxPaymentDate`, crea la transacción y, si el método es `Immediate`, llama a `Pay` con su wallet y la fecha del gasto. Guarda una sola vez: si algo falla, no se registra nada.
- `Process/`: el handler no cambia. La comprobación de moneda llega desde `Transaction.Pay`.
- `UndoPayment/`: deja de pasar `dateTimeService.Today`. Sigue cargando el método de pago.
- `TransactionPaymentMethodModel` gana `Type`, en `GetById` y `GetList`.

**`Wallets/`**
- `DeleteWalletHandler` carga el wallet con `Include(x => x.Methods)`.

### Infrastructure

`PaymentMethodConfiguration`:
- `Type` con `HasConversion<string>().HasMaxLength(40)`.
- `OwnsOne(x => x.BillingCycle)` opcional, sobre las columnas `statement_cutoff_day` y `suggested_payment_day`.
- Relación con `Wallet` opcional (`IsRequired(false)`).
- `HasIndex(x => x.UserId)`.

### API

En `Endpoints/Methods/`, salvo el último:

| Endpoint | Ruta | Éxito | Errores |
|---|---|---|---|
| `CreatePaymentMethod` | `POST methods` | 201 + `Guid` | 400, 404 |
| `UpdatePaymentMethod` | `PUT methods/{id}` | 202 | 400, 404 |
| `ArchivePaymentMethod` | `PUT methods/{id}/archive` | 202 | 400, 404 |
| `ReactivatePaymentMethod` | `PUT methods/{id}/reactivate` (cuerpo opcional `{ walletId }`) | 202 | 400, 404 |
| `SetDefaultPaymentMethod` | `PUT methods/{id}/default` | 202 | 400, 404 |
| `GetPaymentMethods` | `GET methods?archived=` | 200 | — |
| `GetPaymentMethodById` | `GET methods/{id}` | 200 | 404 |
| `CreateExpenseTransaction` | `POST transactions/expense`, sin `makePayment` ni `walletId` | 201 + `Guid` | 400, 404 |

- Se elimina `DeletePaymentMethod`.
- El wallet del método se envía como `walletId`; hoy se llama `relatedWalletId`.
- Todos declaran además el 500, como el resto de endpoints.
- `Aurora.Coinly.Api.http` gana las rutas de métodos de pago y el registro de gastos.

### Cómo se cumple cada criterio

| Criterio | Dónde |
|---|---|
| COI-5.1 | `PaymentMethod.Create` con `Immediate`: `WalletRequired`, `Wallet.IsDeleted`, `BillingCycleNotAllowed`. |
| COI-5.2 | `PaymentMethod.Create` con `Credit` y `BillingCycle.Create`: `BillingCycleRequired`, rangos y `WalletNotAllowed`. |
| COI-5.3 | `PaymentMethod.Update`, con las mismas reglas y sin recibir el tipo. |
| COI-5.4 | `Wallet.Delete` con los métodos cargados por `DeleteWalletHandler`. |
| COI-5.5 | Filtro por `UserId` al cargar métodos y wallets → 404. |
| COI-6.1 | `GetPaymentMethodListQuery(ShowArchived)`; `Transaction.Create`, `Update` y `SetAsDefault` fallan con `IsArchived`. |
| COI-6.2 | Las transacciones conservan `PaymentMethodId`; `Pay` no mira si el método está archivado. |
| COI-6.3 | `Archive` quita `IsDefault` y `Reactivate` no lo repone. |
| COI-6.4 | `Reactivate(wallet?, ...)`. |
| COI-6.5 | Filtro por `UserId` en `ArchivePaymentMethodHandler` y `ReactivatePaymentMethodHandler`. |
| COI-7.1 | `CreateExpenseTransactionHandler` paga con el wallet del método; `UndoPayment` → `ImmediatePaymentNotReversible`. |
| COI-7.2 | `Transaction.Pay` → `InsufficientFunds`, salvo `Wallet.AllowNegative`; un solo guardado. |
| COI-7.3 | `Transaction.Pay` → `CurrenciesNotMatch`. |
| COI-7.4 | `TransactionPaidEvent` y sus handlers actuales. |
| COI-7.5 | Filtro por `UserId` al cargar el método → 404. |
| COI-8.1 | Gasto pendiente y sin wallet; `BillingCycle.GetMaxPaymentDate`. |
| COI-8.2 | Ajuste al último día del mes en `BillingCycle`. |
| COI-8.3 | `Transaction.Pay` desde `ProcessTransactionPaymentHandler`. |
| COI-8.4 | El resumen y el presupuesto solo reciben transacciones pagadas, por su fecha de pago. |
| COI-8.5 | Filtro por `UserId` al registrar y al pagar → 404. |

## 7. Errores y códigos HTTP

| Caso | Error | HTTP |
|---|---|---|
| El método no existe o es de otro usuario | `PaymentMethod.NotFound` | 404 |
| El wallet no existe o es de otro usuario | `Wallet.NotFound` | 404 |
| La transacción que se paga no existe o es de otro usuario | `Transaction.Found` (código actual) | 404 |
| Contado sin wallet | `PaymentMethod.WalletRequired` | 400 |
| Crédito con wallet | `PaymentMethod.WalletNotAllowed` | 400 |
| Crédito sin días | `PaymentMethod.BillingCycleRequired` | 400 |
| Contado con días | `PaymentMethod.BillingCycleNotAllowed` | 400 |
| Día fuera de 1 a 31 | `BillingCycle.InvalidStatementCutoffDay`, `BillingCycle.InvalidSuggestedPaymentDay` | 400 |
| Nombre vacío o demasiado largo | `PaymentMethod.NameRequired`, `PaymentMethod.NameTooLong` | 400 |
| Usar en un gasto, editar, archivar o marcar como predeterminado un método archivado | `PaymentMethod.IsArchived` | 400 |
| Reactivar un método activo | `PaymentMethod.IsNotArchived` | 400 |
| Deshacer el pago de un gasto de contado | `Transaction.ImmediatePaymentNotReversible` | 400 |
| Pagar desde un wallet de otra moneda | `Wallet.CurrenciesNotMatch` | 400 |
| Pagar sin saldo desde un wallet que no permite saldo negativo | `Wallet.InsufficientFunds` | 400 |
| Usar un wallet eliminado | `Wallet.IsDeleted` | 400 |
| Eliminar un wallet con métodos activos | `Wallet.HasActivePaymentMethods` | 400 |
| Entrada inválida (tipo ausente, un solo día, nombre corto) | `ValidationError` | 400 |

- Se eliminan `PaymentMethod.IsDeleted` y `PaymentMethod.IsUnavailableToReverse`.
- Se corrige el código de `PaymentMethodErrors.NotFound`: hoy es `"PaymentMethod.Found"`.
- El mensaje de `Wallet.CurrenciesNotMatch` habla de "las monedas de los wallets"; se generaliza para que sirva también al pagar.

## 8. Datos y migraciones

Una migración, `RedesignPaymentMethods`, generada con `dotnet ef`, solo de esquema y sin `migrationBuilder.Sql`.

**`Up`:**
1. Añade `payment_methods.type` `NOT NULL` con valor inicial `'Immediate'` para las filas existentes. Se pone a mano: EF genera un texto vacío, y leer esas filas fallaría.
2. Renombra `is_deleted` → `is_archived` y `deleted_on_utc` → `archived_on_utc`. Si EF genera borrar y crear, se cambia a mano por `RenameColumn`; si no, los métodos eliminados volverían a aparecer activos.
3. Pasa `wallet_id` a opcional.
4. Borra `allow_recurring`, `auto_mark_as_paid` y `max_days_to_reverse`.
5. Crea el índice de `user_id`.

**`Down`:** deshace lo anterior. Solo funciona mientras no haya métodos de crédito, porque vuelve a exigir `wallet_id`. Los valores de las columnas borradas no se recuperan.

- Las columnas `statement_cutoff_day` y `suggested_payment_day` no cambian: ya existen y son opcionales.
- **Filas existentes:** quedan como `Immediate` con su wallet. Las que tenían los dos días los conservan hasta que se editen; no afectan a nada, porque el contado no los usa. En staging, los métodos de crédito se crean de nuevo.
- Staging aplica la migración al arrancar; producción, a mano.
- **Outbox:** sin cambios. Los eventos de transacción llevan solo ids.
- **Rules:** `startup-and-migrations.md` suma la migración; `domain-model.md` y `domain-entity` dejan de poner los métodos de pago como ejemplo de borrado o de la forma antigua, y `domain-model.md` añade `BillingCycle`.

## 9. Tests

- **Domain:**
  - `BillingCycleTests` (nuevo): días 0 y 32 en cada campo (COI-5.2) y esta tabla de fechas:

    | Corte / pago | Compra | Fecha máxima | Comprueba |
    |---|---|---|---|
    | 20 / 5 | 10 mar | 5 abr | caso normal (COI-8.1) |
    | 20 / 5 | 20 mar y 31 mar | 5 may | desde el día del corte (COI-8.1) |
    | 20 / 5 | 25 dic | 5 feb | cambio de año |
    | 15 / 31 | 10 abr | 30 abr | pago en mes corto (COI-8.2) |
    | 15 / 31 | 20 ene de 2027 y de 2028 | 28 feb y 29 feb | febrero normal y bisiesto (COI-8.2) |
    | 31 / 10 | 29 abr | 10 may | un día antes del corte ajustado |
    | 31 / 10 | 30 abr | 10 jun | corte ajustado (COI-8.2) |

  - `PaymentMethodTests`: datos de cada tipo al crear y al editar (COI-5.1 a COI-5.3); archivar y reactivar, con la marca de predeterminado (COI-6.1, COI-6.3) y con wallet activo, eliminado y reemplazado (COI-6.4).
  - `TransactionTests`: método archivado (COI-6.1); pagar con el método ya archivado (COI-6.2); otra moneda (COI-7.3, COI-8.3); saldo insuficiente con y sin saldo negativo permitido (COI-7.2); deshacer el pago en contado (COI-7.1), en crédito y en ingresos.
  - `WalletTests`: eliminar con un método activo falla y con uno archivado no (COI-5.4).
  - Builders `PaymentMethodData` y `TransactionData` actualizados.
- **Application:**
  - `CreateExpenseTransactionHandler`: contado pagado y con el saldo descontado (COI-7.1), crédito pendiente y sin wallet (COI-8.1), pago fallido sin guardar nada (COI-7.2, COI-7.3) y método ajeno → `NotFound` (COI-7.5, COI-8.5).
  - `CreatePaymentMethodHandler`, `UpdatePaymentMethodHandler`, `ArchivePaymentMethodHandler` y `ReactivatePaymentMethodHandler`: método o wallet ajeno → `NotFound` (COI-5.5, COI-6.5). En `Create`, además, la elección del predeterminado.
  - `GetPaymentMethodListHandler`: oculta lo archivado salvo que se pida (COI-6.1) y no devuelve datos de otro usuario. `GetPaymentMethodByIdHandler`: método ajeno → `NotFound` (COI-5.5).
  - `ProcessTransactionPaymentHandler`: gasto o wallet ajeno → `NotFound` (COI-8.5), y con otra moneda no guarda (COI-8.3).
- **Arquitectura:** sin cambios en los tests. Cubren `BillingCycle`, `BillingCycleErrors`, y los comandos, handlers, validators y endpoints nuevos.
- **Verificación manual** (en `docker compose`):
  - Aplicar la migración sobre una base con métodos existentes, uno eliminado: se leen como `Immediate` y el eliminado queda archivado. Probar `Down` sin métodos de crédito.
  - Eliminar un wallet con un método activo → 400 (COI-5.4). Los tests con dobles no detectan que falte cargar los métodos.
  - Registrar un gasto de contado y otro a crédito, pagar el de crédito y, unos segundos después, comprobar el resumen mensual y el presupuesto (COI-7.4, COI-8.4).
  - Archivar un método con gastos: siguen mostrándolo y los pendientes se pueden pagar (COI-6.2).
  - Reactivar sin cuerpo en la petición y con `{ walletId }` (COI-6.4).

## 10. Riesgos y preguntas abiertas

- **Contrato de la API:** cambian rutas y campos de métodos de pago y del registro de gastos sin versionado. El front tiene que adaptarse a la vez.
- **Gastos de contado mal registrados:** hasta la reingeniería de transacciones no se pueden corregir. Por eso debe estar lista antes de lanzar Coinly 2.0.
- **Concurrencia en `Wallet`:** cada gasto de contado mueve saldo, así que hay más ocasiones de que dos operaciones simultáneas pierdan una actualización. Se acepta por ahora (supuesto 16).
- **Migración ajustada a mano:** el valor inicial del tipo y los renombres no los cubren los tests. Hay que probarla antes de fusionar en `staging`, donde un fallo tumbaría el despliegue.
- **Preguntas abiertas:** ninguna.
