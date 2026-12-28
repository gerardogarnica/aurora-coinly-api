# Reingeniería de transacciones (Coinly 2.0) — Diseño

**Fecha:** 2026-12-25
**Estado:** Implementado
**Tickets:** COI-13, COI-14, COI-15, COI-16, COI-17, COI-18
**Rama:** `feature/transaction-redesign` · **PR:** #16
**Plan:** `docs/features/2026-004-transaction-redesign/transaction-redesign.plan.md`

## 1. Contexto y problema

Una `Transaction` está pendiente, pagada o eliminada (`src/Aurora.Coinly.Domain/Transactions/TransactionStatus.cs`). Solo se puede eliminar una pendiente, no se puede editar ninguna y no hay dónde anotar lo que aún no ocurre.

Problemas que se corrigen, vistos al leer el código:

- **Deshacer un pago descuadra las cuentas:** `Transaction.UndoPayment` (`src/Aurora.Coinly.Domain/Transactions/Transaction.cs:142`) devuelve la transacción a pendiente sin tocar el wallet. Lanza `TransactionUnpaidEvent`, que no tiene handler, así que el resumen y el presupuesto tampoco cambian. También permite deshacer el cobro de un ingreso.
- **Segunda moneda perdida:** `AddSummaryTransactionHandler` (`src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionHandler.cs:28`) decide si existe el resumen del año sin mirar la moneda. Con el año ya creado en USD, un pago en EUR falla con `Summary.NotFound` y no se suma nunca.
- **Presupuestos con otra moneda:** `BudgetPeriod.GetSpentAmount` (`src/Aurora.Coinly.Domain/Budgets/BudgetPeriod.cs:53`) suma desde cero USD, y `Money` lanza una excepción al mezclar monedas. Un gasto o un límite en EUR haría fallar la consulta con un 500.
- **Efectos que dependen del orden:** el resumen es un contador al que se suma al procesar cada pago, hasta 60 s después y en un solo intento. Si además hubiera que restar, pagar y anular en ese intervalo descontaría un monto que nunca se sumó.
- **Vistas poco fiables:** las transacciones recientes del dashboard incluyen las eliminadas, y la lista también si no se filtra por estado.

Historias que cubre, todas del feature `docs/features/2026-004-transaction-redesign/feature.md`:

- `docs/features/2026-004-transaction-redesign/COI-13-transaction-voiding.story.md`
- `docs/features/2026-004-transaction-redesign/COI-14-payment-undo.story.md`
- `docs/features/2026-004-transaction-redesign/COI-15-transaction-editing.story.md`
- `docs/features/2026-004-transaction-redesign/COI-16-transaction-planning.story.md`
- `docs/features/2026-004-transaction-redesign/COI-17-planned-confirmation.story.md`
- `docs/features/2026-004-transaction-redesign/COI-18-transaction-filters.story.md`

## 2. Objetivo y criterios de éxito

Una transacción se puede planificar, confirmar, corregir, anular o deshacer, y después de cualquiera de esas operaciones el saldo del wallet, el resumen mensual y los presupuestos coinciden con las transacciones pagadas.

**COI-13 — Anular una transacción registrada por error**

1. **Dado** que "Banco" tenía 100 USD y registré por error un gasto de contado de 30 USD, **cuando** lo anulo, **entonces** queda anulado, "Banco" vuelve a 100 USD y su historial muestra el gasto original de -30 USD y una anulación de +30 USD con fecha de hoy. Funciona igual con un gasto a crédito ya pagado.
2. **Dado** que ese gasto se pagó en marzo y contó en el presupuesto de su categoría, **cuando** lo anulo en mayo, **entonces**, unos segundos después, deja de contar en el resumen de marzo y en ese presupuesto, y los de mayo no cambian. Se cumple también si su subcategoría se movió después a otra categoría, o si el gasto está en una moneda distinta de la primera que usé ese año.
3. **Dado** que registré por error un ingreso de 200 USD en "Banco", **cuando** lo anulo, **entonces** su saldo baja 200 USD. Si "Banco" tiene menos de 200 USD y no permite saldo negativo, recibo un 400 y nada cambia. También recibo un 400 al anular cualquier transacción pagada cuyo wallet está archivado.
4. **Dado** que tengo un gasto a crédito pendiente, **cuando** lo anulo, **entonces** queda anulado y ningún saldo cambia. Si después intento pagarlo o anularlo otra vez, recibo un 400.
5. **Dado** que otra persona tiene sus propias transacciones, **cuando** intento anular una de ellas, **entonces** recibo un 404, igual que si no existiera.

**COI-14 — Deshacer el pago de un gasto a crédito**

1. **Dado** que pagué desde "Banco", que tenía 100 USD, un gasto de 30 USD de "Visa", **cuando** deshago el pago, **entonces** el gasto vuelve a pendiente, sin wallet ni fecha de pago y con la misma fecha máxima de pago. "Banco" vuelve a 100 USD y su historial muestra el pago original de -30 USD y un pago deshecho de +30 USD con fecha de hoy.
2. **Dado** que ese gasto se pagó en marzo y contó en el presupuesto de su categoría, **cuando** deshago el pago en mayo, **entonces**, unos segundos después, deja de contar en el resumen de marzo y en ese presupuesto, y los de mayo no cambian. Se cumple también si su subcategoría se movió después a otra categoría.
3. **Dado** que deshice ese pago, **cuando** pago el gasto otra vez, desde el mismo wallet o desde otro y con la fecha correcta, **entonces** queda pagado con los datos nuevos. Unos segundos después cuenta una sola vez, en la fecha del nuevo pago.
4. **Dado** que tengo un gasto de contado pagado, un ingreso, un gasto a crédito pendiente o anulado, o uno pagado desde un wallet archivado, **cuando** intento deshacer su pago, **entonces** recibo un 400 que dice el motivo y nada cambia. En cambio, si lo archivado es "Visa", el pago se deshace.
5. **Dado** que otra persona tiene sus propias transacciones, **cuando** intento deshacer el pago de una de ellas, **entonces** recibo un 404, igual que si no existiera.

**COI-15 — Corregir los datos de una transacción**

1. **Dado** que tengo pendiente un gasto de "Visa" de 30 USD del 10 de marzo, **cuando** cambio su descripción, subcategoría, monto, moneda, fecha, notas o método por "Mastercard", también de crédito, **entonces** sigue pendiente con los datos nuevos y ningún saldo cambia. Si cambié la fecha o el método, su fecha máxima de pago se recalcula.
2. **Dado** que tengo un gasto o un ingreso pagado, **cuando** cambio su descripción, sus notas o su subcategoría, **entonces** veo los datos nuevos, también en el historial del wallet, y ningún saldo cambia. Si intento cambiar su monto, moneda, fecha, método o wallet, recibo un 400 y nada cambia.
3. **Dado** que un gasto pagado en marzo contó en el presupuesto de "Transporte", **cuando** cambio su subcategoría por una de "Vehículo", **entonces**, unos segundos después, deja de contar en el de "Transporte" y cuenta en marzo en el de "Vehículo", si existe. El resumen mensual no cambia, y el dashboard lo muestra en "Vehículo".
4. **Dado** que quiero corregir una transacción, **cuando** elijo una subcategoría archivada o del otro tipo (ingreso o gasto), un método archivado o de contado, o una fecha futura, o la transacción está anulada, **entonces** recibo un 400 y nada cambia.
5. **Dado** que otra persona tiene sus propias transacciones, subcategorías y métodos, **cuando** intento corregir una de sus transacciones, o usar en la mía una de sus subcategorías o métodos, **entonces** recibo un 404, igual que si no existiera.

**COI-16 — Planificar un ingreso o un gasto que aún no ocurre**

1. **Dado** que mi seguro vence en dos semanas, **cuando** planifico un gasto con descripción, subcategoría, monto estimado y fecha prevista, **entonces** lo veo como planificado en mi lista, en esa fecha. Puedo indicar o no con qué método lo pagaré. Un ingreso, como mi sueldo, se planifica igual y puedo indicar o no a qué wallet llegará.
2. **Dado** que tengo un ingreso y un gasto planificados, **cuando** consulto mis wallets y su historial, el resumen mensual, mis presupuestos y el dashboard, **entonces** todo está igual que antes de planificarlos.
3. **Dado** que tengo una transacción planificada, **cuando** cambio cualquiera de sus datos, incluso para quitar el método o el wallet, **entonces** sigue planificada con los datos nuevos. **Cuando** la descarto, desaparece de mi lista y consultarla devuelve un 404.
4. **Dado** que quiero planificar o cambiar una planificada, **cuando** indico una fecha prevista pasada, un monto que no es mayor que cero, una subcategoría del otro tipo (ingreso o gasto), o una subcategoría, un método o un wallet archivados, **entonces** recibo un 400 y nada cambia. También recibo un 400 si intento pagar, anular o deshacer el pago de una planificada, o descartar una que no lo está.
5. **Dado** que otra persona tiene sus propias transacciones, subcategorías, métodos y wallets, **cuando** intento cambiar o descartar una de sus planificadas, o usar en la mía una de sus subcategorías, métodos o wallets, **entonces** recibo un 404, igual que si no existiera.

**COI-17 — Confirmar una transacción planificada**

1. **Dado** que planifiqué para el día 30 mi sueldo de 1.000 USD en "Banco", **cuando** lo confirmo con fecha del 28 y monto de 1.050 USD, **entonces** queda pagado con esos datos, "Banco" sube 1.050 USD y su historial muestra el ingreso. Unos segundos después cuenta en el resumen de ese mes.
2. **Dado** que planifiqué un gasto, **cuando** lo confirmo con un método de contado, **entonces** queda pagado y baja el saldo del wallet de ese método. Unos segundos después cuenta en el resumen y en el presupuesto de su categoría. **Cuando** lo confirmo con uno de crédito, queda pendiente, con su fecha máxima de pago calculada desde la fecha real, y ningún saldo cambia.
3. **Dado** que planifiqué un gasto sin método o un ingreso sin wallet, **cuando** lo confirmo, **entonces** debo indicarlo; si no, recibo un 400. Si ya lo tenía, puedo confirmarlo con otro.
4. **Dado** que tengo una transacción planificada, **cuando** la confirmo sin saldo suficiente en un wallet que no permite saldo negativo, con un wallet en otra moneda, con una subcategoría, un método o un wallet archivados, con una fecha futura o con un monto que no es mayor que cero, **entonces** recibo un 400 que dice el motivo y sigue planificada, sin cambios. También recibo un 400 al confirmar una que no está planificada.
5. **Dado** que otra persona tiene sus propias transacciones, métodos y wallets, **cuando** intento confirmar una de sus planificadas, o la mía con uno de sus métodos o wallets, **entonces** recibo un 404, igual que si no existiera.

**COI-18 — Encontrar transacciones por wallet, tipo y estado**

1. **Dado** que tengo transacciones de varios wallets, **cuando** filtro la lista por "Banco", por ingresos o por gastos, o por ambas cosas, **entonces** veo solo las que cumplen todo lo que pedí. Se combinan también con los filtros que ya existen: fechas, estado, categoría, subcategoría y método.
2. **Dado** que tengo una transacción anulada, **cuando** consulto la lista sin indicar estado o las transacciones recientes del dashboard, **entonces** no aparece. **Cuando** filtro por el estado "anulada", veo solo las anuladas, y puedo consultar su detalle.
3. **Dado** que tengo un gasto pendiente cuya fecha máxima de pago fue ayer, **cuando** lo veo en la lista o en su detalle, **entonces** aparece señalado como vencido. Si la fecha máxima es hoy, todavía no. Al pagarlo o anularlo, deja de estar señalado.
4. **Dado** que tengo una transacción planificada cuya fecha prevista fue ayer, **cuando** la veo en la lista o en su detalle, **entonces** aparece señalada como atrasada. Si la fecha prevista es hoy, todavía no. Al confirmarla, o al cambiar su fecha por una de hoy o futura, deja de estar señalada.
5. **Dado** que otra persona tiene sus propias transacciones y wallets, **cuando** consulto mi lista, **entonces** nunca veo las suyas. Si filtro por uno de sus wallets, recibo una lista vacía, igual que si no existiera.

## 3. Alcance

**Dentro:**
- Cuatro estados, con reglas propias para cada operación.
- Registrar y planificar con una sola operación cada una, sin separar ingreso y gasto.
- Confirmar, editar, anular, deshacer el pago y descartar.
- Resumen mensual y presupuestos recalculados desde las transacciones, también con varias monedas.
- Filtros por wallet y por tipo, anuladas ocultas y marca de vencidas y atrasadas.
- Retirada de la recurrencia y del número de cuota.
- Migración de esquema, sin convertir datos: las tablas empiezan vacías.
- Actualización de `README.md`, `CLAUDE.md`, las rules, las skills y `Aurora.Coinly.Api.http`.

**Fuera de alcance:**
- Proteger el saldo ante operaciones simultáneas (`xmin` en `Wallet` y `Transaction`): spec propio, antes de lanzar Coinly 2.0. Ver sección 10.
- Transacciones recurrentes ("Transaction templates" en el roadmap) y compras en cuotas, con pagos parciales: siguiente fase, en features propios.
- Lo gastado en la lista de presupuestos, que hoy es siempre cero porque no carga las transacciones, y si un gasto a crédito cuenta al comprar o al pagar: feature de presupuestos.
- Un presupuesto creado después de registrar los gastos no los incluye, como hoy: feature de presupuestos.
- Planificadas, vencidas y una vista de todos los movimientos en el dashboard: feature de rediseño del dashboard.
- Avisos: "Reminders and notifications" en el roadmap.
- Transferencias y ajustes como transacciones, y anularlos: no se hará.
- Convertir o reparar datos anteriores: no se hará (supuestos 18 y 19).

## 4. Supuestos y decisiones

| # | Supuesto o decisión | Motivo |
|---|---|---|
| 1 | Al anular y al deshacer, la app envía el día local de la persona, sin pedírselo. La API acepta hoy o ayer en UTC. | `IDateTimeService.Today` es UTC: en Ecuador, después de las 19:00 el servidor pondría la fecha de mañana. Igual que en los ajustes de saldo. |
| 2 | Para señalar vencidas y atrasadas, la app envía su día en `today`, opcional, con un día de margen respecto a UTC. Sin él se usa el día UTC. | COI-18.3 y COI-18.4: lo que vence hoy no está vencido, tampoco por la noche. |
| 3 | "Vencida" y "atrasada" son un solo campo, `isOverdue`. El estado dice cuál de las dos es. | Nunca se dan a la vez. |
| 4 | La fecha prevista admite desde ayer en UTC. | Para que "hoy" valga también por la noche. |
| 5 | Una anulada conserva su wallet y su fecha de pago. Una deshecha los pierde. | COI-14.1; la anulada se puede encontrar por wallet (COI-18). |
| 6 | En un gasto planificado con método de contado no se muestra wallet hasta confirmarlo. | El método puede cambiar de wallet antes. |
| 7 | Una transacción cuenta en un presupuesto solo si está en la moneda de su límite. | No hay conversión de monedas, y mezclarlas haría fallar la consulta. |
| 8 | Al corregir una pagada, el presupuesto solo cambia si la nueva subcategoría es de otra categoría que la actual. | Regla del feature. Cambiar la descripción de una transacción cuya subcategoría se movió no la cambia de presupuesto. |
| 9 | El historial del wallet y el detalle del presupuesto muestran la descripción actual de la transacción. | COI-15.2. Se lee al consultar, como el nombre del otro wallet en una transferencia. |
| 10 | Los estados son `Planned`, `Pending`, `Paid` y `Voided`. `WalletHistoryType` gana `Voided` y `PaymentUndone`. | Convención del repo: enums en inglés. |
| 11 | `POST transactions` registra y `POST transactions/planned` planifica, ambas con el tipo. Desaparecen `transactions/income` y `transactions/expense`. | Decisión del usuario. Ingreso y gasto comparten seis de sus siete datos, y editar y confirmar ya son una sola operación. Planificar va aparte porque su fecha y sus datos obligatorios son los contrarios. |
| 12 | `DELETE transactions/{id}` descarta una planificada y la borra de la base. | COI-16.3. Nunca ocurrió y nada la referencia. Es la única excepción a "nada se elimina". |
| 13 | Editar es una sola ruta para todos los estados y recibe los datos completos. Si cambia uno que el estado no permite, 400. | Un solo contrato para la app, que ya tiene los datos del detalle. |
| 14 | Al confirmar, si no se envía método o wallet, se usa el planificado. | COI-17.3. |
| 15 | La lista y el detalle tienen cada uno su respuesta, sin `isRecurring` ni `installmentNumber`. | Convención de `create-feature` al tocar las consultas de un feature. |
| 16 | El código `Transaction.Found` se corrige a `Transaction.NotFound`. | Errata; el contrato ya cambia. |
| 17 | Los eventos de `Transactions` se mueven a `Transactions/Events/`, un fichero por evento. Se elimina `BudgetUpdatedEvent`. | Convención de eventos, que pide moverlos al tocar el agregado. El segundo no lo lanza nadie. |
| 18 | La migración solo cambia el esquema, tal como la genera EF. Las tablas de transacciones, y lo que se deriva de ellas, están vacías antes de aplicarla. | Decisión del usuario: Coinly 2.0 empieza de cero. |
| 19 | No se tratan casos heredados, como un pago deshecho con el error actual. | Consecuencia del anterior: no habrá filas así. |
| 20 | La API cambia sin versionado. | Como en los tres features anteriores; el front se adapta a la vez. |
| 21 | Se acepta el riesgo de dos operaciones simultáneas sobre un wallet o una transacción. | `.claude/rules/concurrency.md` pide que el tercer agregado protegido cambie el pipeline de comandos, y eso merece su propio spec. |
| 22 | La lista de presupuestos sigue mostrando cero gastado. | Feature de presupuestos. |
| 23 | Un solo spec, un plan, una rama y un PR para las seis historias. | Comparten estados, migración y consultas, y el front se adapta una sola vez. |
| 24 | La documentación y `Aurora.Coinly.Api.http` se actualizan en el mismo PR. | Cambian rutas públicas y ejemplos. |
| 25 | En el detalle del presupuesto, `transactionId` pasa a ser el de la transacción. | Hoy devuelve el id de la fila interna (`BudgetTransactionModel`), y para leer la descripción hace falta el correcto. |
| 26 | La fecha máxima de pago de una planificada es su fecha prevista. Se calcula de verdad al confirmarla. | La columna es obligatoria, y el ciclo de la tarjeta depende de la fecha real (COI-17.2). |

## 5. Enfoques considerados

La decisión de fondo es cómo se corrigen el resumen mensual y los presupuestos al anular, deshacer o cambiar de categoría.

| Enfoque | Ventajas | Inconvenientes |
|---|---|---|
| **A (elegido): recalcular desde las transacciones.** Cada evento dice qué transacción y qué mes tocó; el resumen de ese mes se vuelve a sumar y la transacción se recoloca en el presupuesto que le toca | El orden no importa y repetirlo no cambia el resultado. Un mes que quedó mal se arregla con el siguiente movimiento de ese mes. Resuelve también la segunda moneda. | Vuelve a sumar las transacciones pagadas del mes en cada evento. Se cubre con un índice. |
| B: sumar y restar montos, con todos los datos dentro del evento | Cada evento hace un cambio mínimo y no relee transacciones. | Un evento que falle deja el resumen mal para siempre, y repetirlo suma dos veces. Los eventos pendientes al desplegar no tendrían los datos nuevos. |
| C: corregirlos en la misma operación, sin eventos | Se ve al instante. | Cada operación tendría que cargar wallet, resumen y presupuestos. Rompe el patrón del repo y obliga a cambiar también el pago. |

Se eligió A porque el resumen deja de ser un contador que puede desviarse y pasa a ser siempre la suma de lo pagado ese mes.

## 6. Diseño

### Domain

**`TransactionStatus`**: `Planned`, `Pending`, `Paid`, `Voided`.

**`Transaction`** (agregado raíz; pasa a la forma de dos constructores de `domain-entity`):

- Pierde `InstallmentNumber`, `IsRecurring`, `RemovedOnUtc` y `Remove`. Gana `VoidedOnUtc` y `UpdatedOnUtc`.
- `Subcategory`, `PaymentMethod` y `Wallet` pasan de `init` a `private set`, porque se pueden cambiar.
- Todos los métodos comprueban todo antes de cambiar nada.

| Método | Comprueba, en este orden |
|---|---|
| `static Result<Transaction> Create(userId, type, description, subcategory, transactionDate, amount, paymentMethod, wallet, notes, createdOnUtc)` | Descripción; subcategoría; medio de pago; que se pueda liquidar |
| `static Result<Transaction> Plan(...)`, con los mismos datos | Descripción; subcategoría; medio de pago, opcional |
| `Confirm(transactionDate, decimal amount, paymentMethod, wallet, updatedOnUtc)` | Planificada (`NotPlanned`); subcategoría; medio de pago; que se pueda liquidar |
| `Pay(wallet, paymentDate, paidOnUtc)` | Como hoy: pendiente (`NotPending`); el wallet admite el movimiento; fecha de pago no anterior a la de la transacción |
| `Update(description, subcategory, transactionDate, amount, paymentMethod, wallet, notes, DateOnly today, updatedOnUtc)` | No anulada (`IsVoided`); descripción; subcategoría; y lo que permita su estado, según la tabla de abajo |
| `Void(DateOnly voidedOn, voidedOnUtc)` | No planificada (`IsPlanned`); no anulada (`IsVoided`); si está pagada, que el wallet admita la reversión |
| `UndoPayment(DateOnly undoneOn, updatedOnUtc)` | Pagada (`NotPaid`); método de crédito (`PaymentNotReversible`); que el wallet admita la reversión |
| `Result Discard()` | Planificada (`NotPlanned`). No cambia nada: el handler la borra |

- **Descripción:** obligatoria y hasta `MaxDescriptionLength` (`DescriptionRequired`, `DescriptionTooLong`). Se guarda sin espacios alrededor.
- **Subcategoría:** del tipo indicado (`CategoryErrors.InvalidType`) y disponible (`CategoryErrors.IsArchived`, `CategoryErrors.SubcategoryIsArchived`). En `Update` el tipo es el actual, y solo se mira si está archivada cuando es distinta de la que tenía.
- **Medio de pago:**

  | Tipo | Método | Wallet |
  |---|---|---|
  | Gasto | obligatorio (`PaymentMethodRequired`) y no archivado (`PaymentMethodErrors.IsArchived`) | no permitido (`WalletNotAllowed`) |
  | Ingreso | no permitido (`PaymentMethodNotAllowed`) | obligatorio (`WalletRequired`) y no archivado (`WalletErrors.IsArchived`) |

  Al planificar, y al editar una planificada, el obligatorio pasa a ser opcional. `Confirm` recibe `null` si no se indicó otro, y entonces usa el planificado.
- **Liquidar** es un método privado que comparten `Create` y `Confirm`, para que confirmar sea igual que registrar:
  - un ingreso se paga en su wallet y un gasto de contado en el wallet de su método, ambos con la fecha de la transacción, con las comprobaciones de `Pay`;
  - un gasto a crédito queda pendiente, sin wallet, con `paymentMethod.GetMaxPaymentDate(transactionDate)`.
- **`Confirm`** conserva la moneda planificada. Si el wallet está en otra, falla con `WalletErrors.CurrenciesNotMatch`.
- **`Update` según el estado:**

  | Estado | Regla |
  |---|---|
  | `Planned` | Se cambia todo. Una fecha distinta de la que tenía no puede ser anterior a ayer (`ExpectedDateInPast`). Un método o un wallet archivado solo se rechaza si es distinto del que tenía |
  | `Pending` | Se cambia todo. La fecha no puede ser futura (`DateInFuture`), el método tiene que ser de crédito (`CreditMethodRequired`) y no se admite wallet. Un método archivado solo se rechaza si es distinto. La fecha máxima se recalcula si cambia la fecha o el método |
  | `Paid` | Fecha, monto, moneda, método y wallet tienen que ser los que tenía (`PaidDataNotEditable`), también el wallet de un gasto: enviarlo vacío cuenta como cambio. Si la subcategoría nueva es de otra categoría, lanza `TransactionRecategorizedEvent` |

- **`Void`** de una pagada llama a `Wallet.Revert` y lanza `TransactionUnpaidEvent`. Conserva `PaymentDate` y `WalletId`. De una pendiente solo cambia el estado.
- **`UndoPayment`** llama a `Wallet.Revert`, deja `PaymentDate`, `PaidOnUtc` y `WalletId` vacíos, vuelve a `Pending` con la misma fecha máxima y lanza `TransactionUnpaidEvent`. No mira si el método está archivado.
- `Void` y `UndoPayment` necesitan `Wallet` cargado; `UndoPayment`, además, `PaymentMethod`.

**`Wallet.Revert(transaction, WalletHistoryType type, DateOnly revertedOn, DateTime updatedOnUtc)`**:
- Comprueba que la transacción esté pagada; que el wallet no esté archivado (`IsArchived`); y, si es un ingreso, que haya saldo suficiente (`InsufficientFunds`). No mira si es de ahorro: anular un ingreso puede bajar su saldo.
- Añade una operación `Voided` o `PaymentUndone` con el monto contrario al original, la descripción de la transacción y su id. Pasa por el mismo punto que los demás cambios de saldo, así que el historial sigue sumando el saldo.

**`Budget`**:
- `AssignTransaction(transaction)` la añade al periodo si es de su categoría, está pagada, su fecha de pago cae en un periodo y está en la moneda del límite de ese periodo. Una que no cumple no es un error: devuelve `false` y no cuenta en ese presupuesto. `RemoveTransaction(Guid transactionId)` la quita del periodo en que esté, sin mirar su fecha ni su categoría.
- `BudgetPeriod.GetSpentAmount` suma en la moneda del límite, y solo las filas en esa moneda.
- `BudgetTransaction` pierde `Description` y guarda su propia copia del monto.

**`MonthlySummary`**: `SetTotals(decimal totalIncome, decimal totalExpense)` sustituye a `ApplyTransaction` y `RevertTransaction`.

**Eventos de dominio**, en `Transactions/Events/`:

| Evento | Lo lanza | Datos |
|---|---|---|
| `TransactionPaidEvent` | `Create` y `Confirm` cuando queda pagada, y `Pay` | `TransactionId` |
| `TransactionUnpaidEvent` | `Void` de una pagada y `UndoPayment` | `TransactionId`, `PaymentDate` que tenía |
| `TransactionRecategorizedEvent` | `Update` de una pagada que cambia de categoría | `TransactionId` |

Planificar, descartar, anular una pendiente y editar lo demás no lanzan eventos: no contaban en nada, o no cambian lo que cuenta.

### Application

Handlers y validators `internal sealed`. En los handlers que se tocan, el parámetro pasa de `request` a `command` o `query`.

**`Transactions/`**

| Carpeta | Comando o consulta | Handler |
|---|---|---|
| `Create/` | `CreateTransactionCommand(TransactionType? Type, SubcategoryId, PaymentMethodId?, WalletId?, Description, TransactionDate, CurrencyCode, Amount, Notes)` → `Guid` | Carga subcategoría, método con su wallet y wallet, y llama a `Create`. Sustituye a `CreateIncome/` y `CreateExpense/`. |
| `Plan/` | `PlanTransactionCommand`, con los mismos datos → `Guid` | Igual, con `Plan`. |
| `Confirm/` | `ConfirmTransactionCommand(Id, TransactionDate, Amount, PaymentMethodId?, WalletId?)` | Carga la transacción con subcategoría y categoría, método con su wallet y wallet; los nuevos, si se indican. |
| `Update/` | `UpdateTransactionCommand(Id, SubcategoryId, PaymentMethodId?, WalletId?, Description, TransactionDate, CurrencyCode, Amount, Notes)` | Carga la transacción y lo que se indique, y llama a `Update` con `Today`. |
| `Process/` | `ProcessTransactionPaymentCommand`, sin cambios | Sin cambios de lógica. |
| `UndoPayment/` | `UndoTransactionPaymentCommand(Id, UndoneOn)` | `UndoPayment`. |
| `Void/` | `VoidTransactionCommand(Id, VoidedOn)` | `Void`. Sustituye a `Remove/`. |
| `Discard/` | `DiscardTransactionCommand(Id)` | `Discard` y, si va bien, `dbContext.Transactions.Remove`. |
| `GetList/` | `GetTransactionListQuery`, que gana `WalletId?`, `Type?` y `Today?` → `TransactionSummaryResponse` | Sin `Status`, excluye `Voided`. |
| `GetById/` | `GetTransactionByIdQuery(Id, Today?)` → `TransactionResponse` | Cualquier estado. |

- Cada id que llega en un comando se carga con el filtro del usuario: subcategoría por `x.Category.UserId`, y método, wallet y transacción por `x.UserId`. Sin resultado → `NotFound` de cada uno. Si el id de subcategoría es de una categoría propia, `CategoryErrors.SubcategoryRequired`, como hoy.
- Filtrar la lista por un wallet ajeno devuelve una lista vacía.
- **`isOverdue`**: `Pending` con `MaxPaymentDate` anterior a `today`, o `Planned` con `TransactionDate` anterior a `today`. Se calcula en la proyección.
- **Validators:**
  - `Create`, `Plan` y `Update`: subcategoría no vacía; descripción obligatoria, de 3 a `MaxDescriptionLength`; `MustBeValidCurrencyCode`; `MustBePositiveAmount`; notas hasta `MaxNotesLength`. `Create` y `Plan`, además, tipo presente y dentro del enum.
  - `Create` y `Confirm`: fecha no posterior a `Today`. `Plan`: fecha prevista no anterior a `Today` menos un día. En `Update` la fecha depende del estado, así que la comprueba el dominio.
  - `Confirm`: `MustBePositiveAmount`.
  - `Void` y `UndoPayment`: fecha entre `Today` menos un día y `Today`.
  - `GetList` y `GetById`: `Today`, si se indica, con un día de diferencia como máximo respecto a UTC.
  - Las fechas relativas a hoy se evalúan en cada llamada, no al construir el validator.
- **Respuestas** (sustituyen a `TransactionModel`): los mismos datos que hoy sin `IsRecurring` ni `InstallmentNumber`, y con `IsOverdue`. `TransactionSummaryResponse` no lleva `DisplayDate` ni `DisplayDateType`: repetían `TransactionDate` o `PaymentDate`. La lista filtra solo por la fecha de la transacción, sin el parámetro `dt`, que nadie usaba con la fecha de pago. Cada una tiene sus tipos anidados, con nombres únicos.

**Eventos**, junto a la operación que los origina y sin lógica propia:

| Evento | Handlers |
|---|---|
| `TransactionPaidEvent` | `UpdateSummaryOnTransactionPaidEventHandler`, `UpdateBudgetOnTransactionPaidEventHandler` |
| `TransactionUnpaidEvent` | `UpdateSummaryOnTransactionUnpaidEventHandler`, `UpdateBudgetOnTransactionUnpaidEventHandler` |
| `TransactionRecategorizedEvent` | `UpdateBudgetOnTransactionRecategorizedEventHandler` |

**`Summary/RecalculateMonth/`**: `RecalculateMonthlySummaryCommand(TransactionId, DateOnly? PreviousPaymentDate)`. Sustituye a `AddTransaction/`.
1. Carga la transacción. Los meses afectados son el de `PreviousPaymentDate`, si se indica, y el de su fecha de pago, si está pagada. Si no hay ninguno, termina bien.
2. Por cada mes, suma en la base las transacciones `Paid` de ese usuario, agrupadas por moneda y tipo.
3. Por cada moneda con movimientos o con resumen de ese mes, llama a `SetTotals`, con cero si ya no hay movimientos. Si faltan los doce meses de ese año y esa moneda, los crea.

**`Budgets/ReassignTransaction/`**: `ReassignTransactionBudgetCommand(TransactionId)`. Sustituye a `AddTransaction/` y `RemoveTransaction/`.
1. Carga los presupuestos del usuario en que la transacción tiene una fila y, si está pagada, el de su categoría actual en el año de pago.
2. La quita de todos. Si está pagada y el de su categoría la acepta (`AssignTransaction`), la añade.
3. Un solo guardado. Sin presupuestos, termina bien.

Los dos usan el usuario de la transacción, porque en el job no hay `IUserContext`. Ejecutarlos varias veces, o en otro orden, da el mismo resultado.

**Otras consultas:**
- `GetDashboardSummaryHandler`: las recientes y el gasto por categoría solo incluyen `Pending` y `Paid`. Las tarjetas, la tendencia y los próximos pagos no cambian.
- `GetWalletHistoryHandler`: la descripción es la de la transacción si la operación tiene una, y la guardada si no.
- `GetBudgetByIdHandler`: lee las descripciones actuales de las transacciones de sus periodos en una sola consulta.

### Infrastructure

- **`TransactionConfiguration`:** índices por `(UserId, TransactionDate)` y `(UserId, PaymentDate)`. Sale el `Ignore` de `IsRecurring`.
- **`BudgetTransactionConfiguration`:** índice por `TransactionId`. Sale `Description`.
- `WalletHistory.Type` admite los valores nuevos sin cambios: se guarda como texto de hasta 40 caracteres.

### API

En `Endpoints/Transactions/`:

| Endpoint | Ruta | Éxito | Errores |
|---|---|---|---|
| `CreateTransaction` | `POST transactions` | 201 + `Guid` | 400, 404 |
| `PlanTransaction` | `POST transactions/planned` | 201 + `Guid` | 400, 404 |
| `ConfirmTransaction` | `PUT transactions/{id}/confirm` con `{ transactionDate, amount, paymentMethodId, walletId }` | 202 | 400, 404 |
| `UpdateTransaction` | `PUT transactions/{id}` | 202 | 400, 404 |
| `PayTransaction` | `PUT transactions/pay` | 202 | 400, 404 |
| `UndoTransactionPayment` | `PUT transactions/{id}/undopayment` con `{ undoneOn }` | 202 | 400, 404 |
| `VoidTransaction` | `PUT transactions/{id}/void` con `{ voidedOn }` | 202 | 400, 404 |
| `DiscardTransaction` | `DELETE transactions/{id}` | 202 | 400, 404 |
| `GetTransactions` | `GET transactions`, con los parámetros actuales y `wid` (wallet), `type` y `today` | 200 | 400 |
| `GetTransactionById` | `GET transactions/{id}?today=` | 200 | 400, 404 |

- Se eliminan `CreateIncomeTransaction`, `CreateExpenseTransaction` y `RemoveTransaction`.
- Todos declaran además el 500, como el resto de endpoints.
- `Aurora.Coinly.Api.http` cambia a las rutas nuevas.

### Cómo se cumple cada criterio

| Criterio | Dónde |
|---|---|
| COI-13.1 | `Transaction.Void` y `Wallet.Revert` con `Voided`. |
| COI-13.2 | `TransactionUnpaidEvent` con la fecha original: `RecalculateMonthlySummaryCommand` suma ese mes en cada moneda, y `ReassignTransactionBudgetCommand` la quita de donde esté. |
| COI-13.3 | `Wallet.Revert` → `InsufficientFunds`, `IsArchived`. |
| COI-13.4 | `Void` de una pendiente no toca el wallet. Después, `Pay` → `NotPending` y `Void` → `IsVoided`. |
| COI-13.5 | Filtro por `UserId` → 404. |
| COI-14.1 | `Transaction.UndoPayment` y `Wallet.Revert` con `PaymentUndone`. |
| COI-14.2 | Igual que COI-13.2. |
| COI-14.3 | `Pay` de nuevo. El recálculo la cuenta una vez, en la fecha nueva, aunque los eventos se procesen juntos. |
| COI-14.4 | `UndoPayment` → `NotPaid`, `PaymentNotReversible` o `Wallet.IsArchived`. No mira si el método está archivado. |
| COI-14.5 | Filtro por `UserId` → 404. |
| COI-15.1 | `Update` en `Pending`, que recalcula la fecha máxima. |
| COI-15.2 | `Update` en `Paid`; `PaidDataNotEditable`; el historial lee la descripción actual. |
| COI-15.3 | `TransactionRecategorizedEvent` → `ReassignTransactionBudgetCommand`. El dashboard agrupa por la subcategoría actual. |
| COI-15.4 | `Update` → `InvalidType`, `IsArchived`, `SubcategoryIsArchived`, `CreditMethodRequired`, `DateInFuture`, `IsVoided`. |
| COI-15.5 | Filtro por usuario al cargar la transacción, la subcategoría y el método → 404. |
| COI-16.1 | `Transaction.Plan`; la lista la muestra por su fecha prevista. |
| COI-16.2 | `Plan` no toca wallets ni lanza eventos; el dashboard solo mira `Pending` y `Paid`. |
| COI-16.3 | `Update` en `Planned`, con método y wallet opcionales; `DiscardTransactionCommand` la borra. |
| COI-16.4 | Validators y `Plan`/`Update`; `Pay` → `NotPending`, `Void` → `IsPlanned`, `UndoPayment` → `NotPaid`, `Discard` → `NotPlanned`. |
| COI-16.5 | Filtro por usuario → 404. |
| COI-17.1 | `Confirm` de un ingreso, con `TransactionPaidEvent`. |
| COI-17.2 | `Confirm` de un gasto, que se liquida igual que en `Create`. |
| COI-17.3 | `Confirm` → `PaymentMethodRequired` o `WalletRequired`; usa el planificado si no se indica otro. |
| COI-17.4 | `Confirm` comprueba antes de cambiar nada; fecha y monto en el validator; `NotPlanned`. |
| COI-17.5 | Filtro por usuario → 404. |
| COI-18.1 | `GetTransactionListQuery` con `WalletId` y `Type`, combinados con los actuales. |
| COI-18.2 | La lista excluye `Voided` sin `Status`; las recientes del dashboard, siempre. El detalle muestra cualquiera. |
| COI-18.3 | `IsOverdue` en `Pending`, con `MaxPaymentDate < today`. |
| COI-18.4 | `IsOverdue` en `Planned`, con `TransactionDate < today`. |
| COI-18.5 | Filtro por `UserId`; un wallet ajeno no coincide con ninguna fila propia. |

## 7. Errores y códigos HTTP

| Caso | Error | HTTP |
|---|---|---|
| La transacción no existe o es de otro usuario | `Transaction.NotFound` | 404 |
| La subcategoría, el método o el wallet no existe o es de otro usuario | `NotFound` de cada uno, como hoy | 404 |
| Descripción vacía o demasiado larga | `Transaction.DescriptionRequired`, `Transaction.DescriptionTooLong` (antes lo detiene el validator) | 400 |
| Falta el método o el wallet | `Transaction.PaymentMethodRequired`, `Transaction.WalletRequired` | 400 |
| Método en un ingreso, o wallet en un gasto | `Transaction.PaymentMethodNotAllowed`, `Transaction.WalletNotAllowed` | 400 |
| Editar o volver a anular una anulada | `Transaction.IsVoided` | 400 |
| Anular una planificada | `Transaction.IsPlanned` | 400 |
| Confirmar o descartar una que no está planificada | `Transaction.NotPlanned` | 400 |
| Pagar una que no está pendiente | `Transaction.NotPending` | 400 |
| Deshacer el pago de una que no está pagada | `Transaction.NotPaid` | 400 |
| Deshacer el pago de un ingreso o de un gasto de contado | `Transaction.PaymentNotReversible` | 400 |
| Cambiar monto, moneda, fecha, método o wallet de una pagada | `Transaction.PaidDataNotEditable` | 400 |
| Método de contado en una pendiente | `Transaction.CreditMethodRequired` | 400 |
| Al editar, fecha futura en una pendiente o pasada en una planificada | `Transaction.DateInFuture`, `Transaction.ExpectedDateInPast` | 400 |
| Fecha de pago anterior a la de la transacción | `Transaction.InvalidPaymentDate` | 400 |
| Subcategoría del otro tipo o archivada | `Category.InvalidType`, `Category.IsArchived`, `Category.SubcategoryIsArchived` | 400 |
| Método archivado | `PaymentMethod.IsArchived` | 400 |
| Wallet archivado, de ahorro para pagar, en otra moneda o sin saldo | `Wallet.IsArchived`, `Wallet.SavingsCannotPay`, `Wallet.CurrenciesNotMatch`, `Wallet.InsufficientFunds` | 400 |
| Entrada inválida (tipo ausente, monto cero, fecha fuera de rango) | `ValidationError` | 400 |

Se eliminan `Transaction.AlreadyPaid`, `Transaction.AlreadyRemoved`, `Transaction.InvalidMaxPaymentDate`, `Transaction.ImmediatePaymentNotReversible`, `SummaryErrors` entero y los errores de `BudgetErrors` que dejan de usarse (`TransactionAlreadyIsPaid`, `TransactionNotBelongs`, `TransactionNotPaid`, `TransactionCategoryMismatch` y `TransactionPaymentDateOutOfRange`).

## 8. Datos y migraciones

Una migración, `RedesignTransactions`, generada con `dotnet ef` y sin SQL a mano:

- **`transactions`:** sale `installment_number`, `removed_on_utc` deja paso a `voided_on_utc`, entra `updated_on_utc` y se crean los índices por usuario y fecha de la transacción, y por usuario y fecha de pago.
- **`budget_transactions`:** sale `description` y se crea el índice por transacción.

**Requisito antes de aplicarla:** estas tablas están vacías: `transactions`, `wallet_history` en sus operaciones de transacciones, `budget_transactions`, `monthly_summaries` y los mensajes pendientes de `outbox_messages`. La migración no las vacía ni lo comprueba. Con filas anteriores, una transacción `Removed` no se podría leer, y un evento pendiente fallaría porque su clase cambió de namespace.

**`Down`:** el que genera EF. Recupera el esquema, no los datos.

Staging aplica la migración al arrancar; producción, a mano.

**Documentación que cambia en el mismo PR:**
- `README.md`: transacciones, presupuestos y dashboard.
- `CLAUDE.md`: ejemplo del handler de eventos y convención de `Events/`, que ya no tiene excepciones.
- Rules: `domain-model.md` (estados, descartar como única eliminación, reversión en wallets, eventos), `domain-events-outbox.md` (efectos por recálculo), `concurrency.md` (anular o deshacer dos veces), `startup-and-migrations.md` (la migración nueva) y las demás que citen algo eliminado.
- Skills `domain-entity`, `create-feature` y `unit-testing`: entidades que siguen la forma nueva y ejemplos retirados.

## 9. Tests

- **Domain:**
  - `TransactionTests` se reescribe:
    - registrar ingreso, gasto de contado y a crédito, con cada medio de pago que falta o sobra;
    - planificar y editar una planificada (COI-16.1, COI-16.3, COI-16.4);
    - confirmar: cada tipo, sin medio de pago, con otro, sin saldo, con otra moneda y con datos archivados (COI-17.1 a COI-17.4);
    - editar una pendiente y una pagada, conservar datos archivados y elegir otros archivados (COI-15.1 a COI-15.4);
    - anular cada estado, y deshacer cada estado, con método y wallet archivados (COI-13.1, COI-13.3, COI-13.4, COI-14.1, COI-14.4);
    - cada operación rechazada deja la transacción y el wallet como estaban y no lanza eventos;
    - eventos: cuáles se lanzan y con qué fecha.
  - `WalletTests`: revertir ingreso y gasto, en un wallet de ahorro, archivado, sin saldo y con saldo negativo permitido. La suma del historial es el saldo después de cada caso.
  - `BudgetTests`: aceptar o no según categoría, año, moneda y estado; quitar por id en cualquier periodo; gastado en EUR.
  - `MonthlySummaryTests` (nuevo): crear los doce meses y `SetTotals`.
- **Application:**
  - Handlers de `Create`, `Plan`, `Confirm`, `Update`, `Void`, `UndoPayment` y `Discard`: caso correcto, recursos ajenos → `NotFound` (COI-13.5, COI-14.5, COI-15.5, COI-16.5, COI-17.5) y sin guardar cuando el dominio falla.
  - `RecalculateMonthlySummaryHandler`: pagar y anular antes de procesar los eventos; deshacer y pagar en otro mes; el mismo evento dos veces; dos monedas en un año; un mes que se queda en cero (COI-13.2, COI-14.2, COI-14.3).
  - `ReassignTransactionBudgetHandler`: subcategoría movida después de pagar, cambio de categoría, sin presupuesto, otra moneda y el mismo evento dos veces (COI-13.2, COI-14.2, COI-15.3).
  - Validators, con sus límites de fecha: anteayer, ayer, hoy y mañana.
  - `GetTransactionListHandler`: filtros solos y combinados, anuladas ocultas y pedidas, wallet ajeno, `IsOverdue` en el límite y con `today` (COI-18.1 a COI-18.5). `GetTransactionByIdHandler`: anulada, vencida y ajena.
  - `GetDashboardSummaryHandler`: sin planificadas ni anuladas (COI-16.2, COI-18.2).
  - `GetWalletHistoryHandler` y `GetBudgetByIdHandler`: descripción actual (COI-15.2).
- **Arquitectura:** sin cambios en los tests. Cubren los comandos, handlers, validators, endpoints, eventos y errores nuevos.
- **Verificación manual** (en una base desechable):
  - Aplicar la migración sobre una base sin transacciones, revertirla con `Down` y volver a aplicarla.
  - Recorrer por HTTP los 30 criterios, esperando a que se procesen los eventos.
  - Pagar y anular antes de que se procesen, y comprobar que el resumen y el presupuesto quedan en cero (COI-13.2).
  - Con un presupuesto en USD, pagar un gasto en EUR de su categoría: el resumen lo suma en EUR y el detalle del presupuesto responde 200.
  - Comprobar con SQL que el historial de cada wallet suma su saldo, que cada mes del resumen es la suma de lo pagado y que `coinly.outbox_messages` no tiene errores.

## 10. Riesgos y preguntas abiertas

- **Datos anteriores en staging:** la migración da por hecho que no hay transacciones (sección 8). Hay que vaciar esas tablas antes de fusionar; si no, la API arrancaría pero fallaría al leer las filas antiguas.
- **Contrato de la API:** cambian las rutas de registrar y eliminar, y los campos de la lista y el detalle, sin versionado. `DELETE transactions/{id}` sigue existiendo con otro significado: un front sin adaptar recibiría un 400 al eliminar una pendiente. El front tiene que adaptarse a la vez.
- **Concurrencia:** anular o deshacer dos veces a la vez la misma transacción podría devolver el dinero dos veces. Se acepta por ahora (supuesto 21) y conviene protegerlo antes de lanzar Coinly 2.0.
- **Un solo intento por evento:** si uno falla, el resumen o el presupuesto quedan mal hasta el siguiente movimiento de ese mes o de esa transacción. Ahora se puede repetir el evento sin riesgo, porque el resultado es el mismo.
- **Tamaño:** es el feature más grande de la serie. Si el plan pasa de unas 20 tareas, se puede partir en dos PR: corregir (COI-13 a COI-15) y planificar y encontrar (COI-16 a COI-18).
- **Preguntas abiertas:** ninguna.
