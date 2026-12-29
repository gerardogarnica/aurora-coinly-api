# Reingeniería de presupuestos (Coinly 2.0) — Diseño

**Fecha:** 2026-12-28
**Estado:** Implementado
**Tickets:** COI-19, COI-20, COI-21, COI-22, COI-23, COI-24
**Rama:** `feature/budget-redesign` · **PR:** #17
**Plan:** `docs/features/2026-005-budget-redesign/budget-redesign.plan.md`

## 1. Contexto y problema

Un `Budget` es hoy un límite por categoría y año, repartido en periodos que se crean por adelantado (`src/Aurora.Coinly.Domain/Budgets/Budget.cs:24`). No distingue un gasto fijo de uno variable u ocasional, no incluye el ahorro y hay que rehacerlo cada año.

Problemas que se corrigen, vistos al leer el código:

- **La lista siempre muestra cero gastado:** `GetBudgetListHandler` carga los periodos sin sus transacciones (`src/Aurora.Coinly.Application/Budgets/GetList/GetBudgetListHandler.cs:14`).
- **Un presupuesto nuevo ignora los gastos anteriores:** una transacción solo se asigna al procesar su evento, y crear el presupuesto no lanza ninguno.
- **Mover una subcategoría no recalcula lo contado:** las filas de `BudgetTransaction` se quedan en el presupuesto de la categoría anterior.
- **Periodos mal calculados:** la segunda quincena termina el día 15 del mes siguiente (`src/Aurora.Coinly.Domain/Budgets/BudgetPeriodService.cs:30`), y las 52 semanas dejan fuera el último día del año, o los dos últimos si es bisiesto (`src/Aurora.Coinly.Domain/Budgets/BudgetPeriodService.cs:9`).

Historias que cubre, todas del feature `docs/features/2026-005-budget-redesign/feature.md`:

- `docs/features/2026-005-budget-redesign/COI-19-expense-classification.story.md`
- `docs/features/2026-005-budget-redesign/COI-20-monthly-budgets.story.md`
- `docs/features/2026-005-budget-redesign/COI-21-budget-spending.story.md`
- `docs/features/2026-005-budget-redesign/COI-22-annual-goals.story.md`
- `docs/features/2026-005-budget-redesign/COI-23-savings-contributions.story.md`
- `docs/features/2026-005-budget-redesign/COI-24-monthly-plan.story.md`

## 2. Objetivo y criterios de éxito

Que cada persona arme su plan una vez, cambie solo lo que cambie y vea cifras que siempre coincidan con sus transacciones.

**COI-19: Clasificar mis subcategorías de gasto por tipo de presupuesto**

1. **Dado** que creo la categoría de gasto "Vehículo", **cuando** añado las subcategorías "Combustible" como variable y "Matrícula" como ocasional, al crearla o después, **entonces** veo cada una con su tipo. Si a una le falta el tipo o no es fijo, variable u ocasional, recibo un 400 y no se crea nada.
2. **Dado** que "Mantenimiento" es variable, **cuando** la cambio a ocasional, **entonces** la veo como ocasional, y su nombre, su categoría y sus transacciones no cambian. Si está archivada, o lo está su categoría, recibo un 400.
3. **Dado** que tengo una categoría de ingreso, **cuando** creo o edito una de sus subcategorías, **entonces** no lleva tipo de presupuesto; si indico uno, recibo un 400.
4. **Dado** que no tengo categorías, **cuando** cargo el catálogo sugerido, **entonces** cada subcategoría de gasto ya trae un tipo, que puedo cambiar como el de cualquier otra, y las de ingreso no traen ninguno.
5. **Dado** que otra persona tiene sus propias subcategorías, **cuando** intento cambiar el tipo de una de ellas, **entonces** recibo un 404, igual que si no existiera.

**COI-20: Presupuestar mis gastos fijos y variables del mes**

1. **Dado** que "Internet" es fija y "Supermercado" variable, **cuando** en marzo les asigno 45 y 400 USD al mes, **entonces** al consultar marzo o cualquier mes posterior, también del año siguiente, veo esos montos y la suma de cada categoría por moneda. En febrero no aparecen.
2. **Dado** que "Supermercado" tiene 400 USD desde marzo, **cuando** indico 450 USD a partir de mayo, **entonces** marzo y abril siguen en 400 USD, y mayo y los siguientes muestran 450 USD.
3. **Dado** que tengo un presupuesto mensual, **cuando** indico su último mes, al crearlo o después, **entonces** aparece hasta ese mes y no en los siguientes. **Cuando** archivo su subcategoría o su categoría, termina en el mes en curso. En ambos casos, los meses anteriores no cambian.
4. **Dado** que quiero presupuestar, **cuando** elijo una subcategoría de ingreso, ocasional o archivada, un monto que no es mayor que cero, un mes de inicio o de cambio ya pasado, o un último mes anterior al de inicio, **entonces** recibo un 400. Si la subcategoría ya tiene un presupuesto en esos meses, recibo un 409. En ambos casos, nada cambia.
5. **Dado** que otra persona tiene sus propias subcategorías y presupuestos, **cuando** intento presupuestar una de sus subcategorías, o ver, cambiar o terminar uno de sus presupuestos, **entonces** recibo un 404, igual que si no existiera.

**COI-21: Ver cuánto llevo gastado y cuánto me queda**

1. **Dado** que "Supermercado" tiene 400 USD al mes y en marzo compré 120 USD al contado y 80 USD con "Visa", aún sin pagar, **cuando** consulto marzo, **entonces** veo 200 USD gastados y 200 USD restantes, en la lista y en el detalle, y su categoría suma lo de sus subcategorías. Cuentan también las compras de marzo registradas antes de crear el presupuesto. Si gasto 430 USD, veo que me excedí en 30 USD.
2. **Dado** que una compra de marzo cuenta en su presupuesto, **cuando** la anulo o le cambio la subcategoría, el monto, la fecha o la moneda, **entonces** lo gastado refleja el cambio en cada mes y subcategoría afectados. **Cuando** la pago en abril o deshago ese pago, sigue contando en marzo y nada cambia.
3. **Dado** que "Peajes" tiene presupuesto y gastos en "Transporte", **cuando** la muevo a "Vehículo", **entonces** su presupuesto y todo lo gastado, también el de meses anteriores, aparecen en "Vehículo".
4. **Dado** que en marzo gasté en una subcategoría fija o variable sin presupuesto, o en una moneda distinta de la de su presupuesto, **cuando** consulto marzo, **entonces** veo ese gasto como no presupuestado, en su moneda. Lo planificado y los ingresos no cuentan.
5. **Dado** que quiero saber en qué se fue el dinero, **cuando** abro un presupuesto en un mes, **entonces** veo las compras que suman lo gastado, con su fecha, descripción, monto y estado. Si el presupuesto es de otra persona, recibo un 404.

**COI-22: Preparar mis gastos ocasionales con una meta anual**

1. **Dado** que "Viajes" y "Matrícula" son ocasionales, **cuando** en enero fijo 1200 USD al año para "Viajes", **entonces** veo un aporte de 100 USD al mes. **Cuando** en julio fijo 600 USD para "Matrícula", en la que ya gasté 120 USD este año, veo 80 USD al mes hasta diciembre: lo que falta entre los meses que quedan. Cada meta se repite el año siguiente, repartida en doce meses.
2. **Dado** que "Viajes" tiene una meta de 1200 USD y en marzo compro un viaje de 900 USD, **cuando** consulto el año, **entonces** veo 900 USD gastados y 300 USD restantes, o en cuánto me excedí. Lo gastado cuenta con las mismas reglas que un presupuesto mensual, y el aporte de cada mes no cambia.
3. **Dado** que "Viajes" tiene 1200 USD desde enero, **cuando** en julio subo la meta a 1800 USD, **entonces** los aportes de enero a junio siguen en 100 USD y los de julio a diciembre pasan a 200 USD. **Cuando** termino la meta o archivo su subcategoría o su categoría, deja de pedir aportes desde el mes siguiente y conserva lo anterior.
4. **Dado** que una subcategoría tiene un presupuesto mensual, **cuando** la cambio a ocasional, **entonces** ese presupuesto termina en el mes anterior y puedo fijarle una meta desde el mes en curso. Funciona igual en sentido contrario, y lo anterior no cambia.
5. **Dado** que quiero fijar una meta, **cuando** la subcategoría no es ocasional o está archivada, el monto no es mayor que cero o el mes ya pasó, **entonces** recibo un 400; si ya tiene una meta vigente, un 409. Si la subcategoría o la meta es de otra persona, recibo un 404.

**COI-23: Planificar los aportes a mis fondos de ahorro**

1. **Dado** que "Emergencia" e "Inversión" son wallets de ahorro en USD, **cuando** en marzo les fijo 400 y 250 USD al mes, **entonces** veo esos aportes y su suma por moneda en marzo y en cada mes posterior. Puedo cambiar el monto desde un mes o indicar el último, y los meses anteriores no cambian.
2. **Dado** que "Emergencia" tiene un aporte de 400 USD, **cuando** en marzo le transfiero 300 USD desde "Banco" y luego saco 50 USD, **entonces** veo 300 USD aportados, 100 USD por aportar y, aparte, 50 USD retirados. Si le transfiero 450 USD, veo que aporté 50 USD de más.
3. **Dado** que consulto lo aportado, **cuando** el wallet recibe un ingreso directo, como unos intereses, **entonces** cuenta. No cuentan el saldo inicial, los ajustes, lo que llega de otro wallet de ahorro ni un ingreso anulado.
4. **Dado** que un wallet tiene un aporte, **cuando** lo archivo, **entonces** el aporte termina en el mes en curso. **Cuando** cambio su propósito a gastos ocasionales, termina en el mes anterior; con cualquier otro propósito, sigue igual. Los meses anteriores no cambian.
5. **Dado** que quiero fijar un aporte, **cuando** el wallet es de uso diario, está archivado o es para gastos ocasionales, el monto no es mayor que cero o el mes ya pasó, **entonces** recibo un 400; si ya tiene un aporte en esos meses, un 409. Si el wallet o el aporte es de otra persona, recibo un 404.

**COI-24: Ver el plan del mes y lo que me queda libre**

1. **Dado** que mi sueldo es de 2500 USD, **cuando** en marzo lo indico como ingreso esperado, **entonces** se repite en cada mes posterior hasta que lo cambie desde otro mes o indique el último, y los meses anteriores no cambian.
2. **Dado** que espero 2500 USD y tengo 800 USD en gastos fijos, 900 en variables, 200 en aportes para gastos ocasionales y 400 en aportes de ahorro, **cuando** consulto el plan de marzo, **entonces** veo cada parte y 200 USD libres. Si el plan suma más que el ingreso, veo cuánto me falta.
3. **Dado** que el mes avanza, **cuando** consulto el plan, **entonces** junto a cada monto previsto veo lo ocurrido: lo recibido, lo gastado en fijos y variables, y lo apartado para gastos ocasionales y ahorro. El gasto no presupuestado y el gasto ocasional del mes aparecen en líneas propias.
4. **Dado** que tengo planes en USD y EUR, **cuando** consulto un mes, pasado o futuro, **entonces** veo un plan por moneda, sin sumarlas, con los montos vigentes en ese mes. Si en una moneda no indiqué ingreso esperado, veo sus gastos y aportes, pero no un monto libre.
5. **Dado** que quiero indicar mi ingreso esperado, **cuando** el monto no es mayor que cero, el mes ya pasó o la moneda no existe, **entonces** recibo un 400; si ya tengo uno en esa moneda y esos meses, un 409. Si intento cambiar el de otra persona, recibo un 404.

## 3. Alcance

**Dentro:**
- Tipo de presupuesto en cada subcategoría de gasto, también en el catálogo inicial.
- Presupuestos mensuales, metas anuales, aportes de ahorro e ingreso esperado, con montos que se repiten hasta que cambian.
- Lo gastado, lo aportado y lo recibido, calculados al consultar.
- Plan del mes por moneda.
- Fin automático al archivar, o al cambiar de tipo o de propósito.
- Retirada de los presupuestos actuales, con sus periodos, frecuencias y eventos.
- Migración de esquema, sin convertir datos.
- Actualización de `README.md`, `CLAUDE.md`, las rules, las skills y `Aurora.Coinly.Api.http`.

**Fuera de alcance:**
- Que el resumen mensual cuente por la fecha de compra: decidido, en un feature posterior.
- Llevar el plan al dashboard, gráficos y evolución del gasto: feature de rediseño del dashboard.
- Monto objetivo, fecha y progreso de un fondo, y el mes en que llega un gasto ocasional: "Savings goals" en el roadmap.
- Avisar al acercarse a un límite: "Reminders and notifications" en el roadmap.
- Crear las transacciones de un gasto fijo: "Transaction templates" en el roadmap.
- Convertir monedas: "Multi-currency" en el roadmap.
- Repartir una compra entre varias categorías: después de este feature.
- Pasar a la meta del año siguiente lo que sobró o faltó, y transferir el ahorro automáticamente: no se hará por ahora.
- Migrar los presupuestos actuales: no se hará.
- Proteger ante operaciones simultáneas (`xmin`): spec propio, antes de lanzar Coinly 2.0.

## 4. Supuestos y decisiones

| # | Supuesto o decisión | Motivo |
|---|---|---|
| 1 | El catálogo trae los tipos sugeridos de la sección 6. `Colegiaturas y matrículas` es ocasional. | COI-19.4. Son una sugerencia: la persona los cambia como cualquier otro. |
| 2 | La migración solo cambia el esquema y espera que no haya categorías ni nada que dependa de ellas. | Decisión del usuario: Coinly 2.0 empieza de cero. No hay que adivinar el tipo de las subcategorías anteriores. |
| 3 | El tipo se edita junto con el nombre, en la ruta actual de la subcategoría. Al crear una categoría, cada subcategoría se envía con nombre y tipo. | Un solo contrato para la app, que ya tiene los dos datos. |
| 4 | Cambiar el monto desde un mes conserva los cambios ya programados para después. Con 450 desde mayo, poner 420 desde abril solo afecta a abril. | Nada de lo que la persona programó se pierde sin que lo vea. |
| 5 | El último mes se puede cambiar o quitar mientras no haya pasado. Lo más temprano que se admite es el mes anterior al actual. | COI-20.3. Permite cambiar de moneda este mismo mes: se termina en el anterior y se crea otro en el actual. |
| 6 | Lo que empezó este mes o aún no empieza se puede eliminar. Lo demás solo se termina. | Corrige un error sin alterar meses pasados. |
| 7 | Al terminar algo, por la persona o al archivar o cambiar de tipo o de propósito, se eliminan los cambios de monto posteriores al último mes. Si al archivar o cambiar no queda ningún mes, se elimina entero. | Un presupuesto sin meses vigentes no aporta nada. |
| 8 | Hay conflicto si se cruzan los meses, aunque la moneda sea otra. | COI-20.4: una subcategoría tiene un presupuesto en cada mes. |
| 9 | El mes en curso sale de `IDateTimeService.Today`, en UTC. Al recibir un mes de la persona se acepta también el de ayer en UTC. | El último día del mes, por la noche en Ecuador, en UTC ya es el mes siguiente. Es el mismo margen que en transacciones. |
| 10 | Cada compra cuenta en un solo lugar del mes, según la regla de la sección 6. | Para que las partes del plan sumen lo gastado, sin repetir ni omitir. |
| 11 | En los meses pasados, un presupuesto figura como fijo o variable según el tipo actual de su subcategoría. | No se guarda un historial de tipos. El monto y lo gastado no cambian. |
| 12 | Lo restante, lo que falta por aportar y lo libre son una sola cifra, negativa si hay exceso o falta. | Un dato en lugar de dos que se excluyen. |
| 13 | Pedir el detalle de un presupuesto en un mes en que no está vigente, o de una meta en un año en que no lo está, devuelve 404. | No hay nada que mostrar. |
| 14 | Lo gastado antes de fijar la meta se guarda al crearla. Anular o editar después una de esas compras no cambia los aportes. | COI-22.2: el aporte de cada mes no cambia con las compras. |
| 15 | El aporte se redondea hacia abajo al centavo y diciembre lleva la diferencia. Nunca es negativo. | COI-22: los aportes del año suman la meta exacta. |
| 16 | Terminar una meta no pide mes: termina en el actual. Lo gastado del año cuenta desde enero hasta ese mes. | COI-22.3. |
| 17 | Si se crea otra meta el mismo año, descuenta lo gastado, pero no los aportes de la anterior. | El aporte es una sugerencia, y Coinly no sabe si se apartó. |
| 18 | "Retirado" es lo que sale hacia un wallet de uso diario. Mover dinero entre wallets de ahorro no cuenta ni como aporte ni como retiro. | COI-23.3. |
| 19 | Lo ahorrado en el plan incluye los wallets de ahorro sin aporte fijado. Un wallet con aporte vigente ese mes cuenta como ahorro aunque después cambie de propósito. | Ahorrar en un wallet sin aporte también es ahorrar. |
| 20 | Lo recibido son todos los ingresos registrados del mes. Unos intereses en un wallet de ahorro cuentan como recibidos y como ahorrados. | Son las dos cosas: entraron y quedaron apartados. |
| 21 | Los presupuestos dejan de usar eventos. El resumen mensual conserva los suyos. | Lo gastado se calcula al consultar: no puede quedar atrasado ni desviarse. |
| 22 | Archivar o cambiar el tipo o el propósito termina el presupuesto, la meta o el aporte en el mismo guardado, no por el outbox. | COI-22.4: con el outbox, crear la meta justo después daría un 409 durante unos segundos, y un evento fallido dejaría el presupuesto abierto. |
| 23 | En la API, los meses viajan como fecha y solo cuentan el año y el mes. | Evita un tipo y un conversor propios. |
| 24 | La migración elimina `budget_periods` y `budget_transactions` y cambia las columnas de `budgets`. | Es lo que genera EF. `budgets` tiene que estar vacía, igual que las categorías (supuesto 2). |
| 25 | Se acepta el riesgo de dos operaciones simultáneas. | `.claude/rules/concurrency.md`: el tercer agregado protegido cambia el pipeline de comandos y merece su propio spec. |
| 26 | La API cambia sin versionado. | Como en los cuatro features anteriores; el front se adapta a la vez. |
| 27 | Un solo spec, un plan, una rama y un PR para las seis historias. | Decisión del usuario: staging se vacía una vez y el front se adapta una vez. |
| 28 | El dashboard y el resumen mensual no cambian. | Fuera de alcance del feature. |
| 29 | La documentación y `Aurora.Coinly.Api.http` se actualizan en el mismo PR. | Cambian rutas públicas y ejemplos. |
| 30 | Cambiar el monto o el último mes exige que la subcategoría o el wallet siga admitiéndolo. | Sin esta regla, se podría alargar el presupuesto de una subcategoría archivada. |
| 31 | Terminar en el mes anterior al actual no se puede deshacer: hay que crear otro. | Consecuencia del supuesto 5: ese mes ya pasó. |
| 32 | Al indicar o consultar un mes o un año, se admiten desde los 5 años anteriores al actual hasta los 5 posteriores. En 2026, de 2021 a 2031. | Decisión del usuario. El año actual sale de `IDateTimeService.Today` en cada petición, así que el rango avanza solo. |

## 5. Enfoques considerados

La decisión de fondo es cómo se guardan los cuatro montos que se repiten: presupuesto, meta, aporte e ingreso esperado.

| Enfoque | Ventajas | Inconvenientes |
|---|---|---|
| **A (elegido): cuatro agregados** que comparten la lógica de los montos por mes | Cada uno tiene solo sus datos, reglas y errores. La base obliga a que un presupuesto tenga subcategoría y un aporte, wallet. Uno puede crecer sin tocar los demás. | Más tablas, y operaciones parecidas que se repiten: crear, cambiar monto y terminar. |
| B: un solo agregado con una clase de elemento | Dos tablas y una sola versión de cada operación. | Subcategoría, wallet y moneda serían opcionales según la clase. Las reglas se llenan de condiciones, y la meta anual, que se calcula de otra forma, encaja mal. |
| C: una fila por mes, creada por adelantado | Consultar un mes es trivial. | Alguien tiene que crear los meses que faltan, y cambiar un monto obliga a reescribir los futuros. Repite el problema de rehacer los presupuestos cada año. |

Se eligió A porque los cuatro se parecen al repetir un monto, pero difieren en lo demás: a qué se atan, qué los termina y con qué se comparan. Lo común, saber qué monto vale en un mes, se escribe y se prueba una vez.

También se descartó guardar lo gastado y corregirlo con eventos, como hoy. Obligaría a lanzar eventos nuevos al registrar un gasto a crédito, al editar o anular uno pendiente, al mover una subcategoría y al crear un presupuesto, y las cifras seguirían llegando tarde.

## 6. Diseño

### Domain

**Tipos (`Domain/Categories/`)**

- Enum `BudgetType`: `Fixed`, `Variable`, `Occasional`.
- `Subcategory.BudgetType` es opcional: vacío en las de ingreso. Mover, archivar y reactivar no lo tocan.
- `Category.Create` recibe `IReadOnlyCollection<(string Name, BudgetType? BudgetType)>`, y `AddSubcategory(name, budgetType, createdOnUtc)`, el tipo.
- `Category.UpdateSubcategory(subcategoryId, name, budgetType, updatedOnUtc)` sustituye a `RenameSubcategory`, con sus mismas comprobaciones.
- En una categoría de gasto, sin tipo falla con `CategoryErrors.BudgetTypeRequired`. En una de ingreso, con tipo falla con `CategoryErrors.BudgetTypeNotAllowed`.

**`RecurringAmount` (`Domain/Shared/`)**, clase abstracta que hereda de `BaseEntity`

Guarda `UserId`, `StartMonth`, `LastMonth?`, `CreatedOnUtc`, `UpdatedOnUtc` y `Amounts`. Los meses se guardan como el primer día del mes; todos los métodos aceptan cualquier día y lo normalizan. `Currency` se lee del primer monto y no se guarda aparte.

`AmountVersion` es su entidad hija: `Id`, `FromMonth` y `Amount` (`Money`). Siempre hay una con el mes de inicio.

El **mes en curso** para lo que indica la persona es el de `today` menos un día (supuesto 9).

| Método | Comportamiento |
|---|---|
| `Money? GetAmount(DateOnly month)` | El monto con el `FromMonth` más reciente que no pase de ese mes. `null` si el mes está fuera de sus meses |
| `bool Overlaps(DateOnly startMonth, DateOnly? lastMonth)` | Si comparte algún mes con ese rango |
| `Result ChangeAmount(decimal amount, DateOnly fromMonth, DateOnly today, DateTime updatedOnUtc)` | Comprueba, en orden: que no haya terminado (`HasEnded`); que su destino lo siga admitiendo; monto mayor que cero (`InvalidAmount`); mes no pasado (`MonthInPast`); y mes dentro de sus meses (`MonthOutOfRange`). Si ya hay un cambio en ese mes, le cambia el monto; si no, lo añade. Los posteriores se conservan |
| `Result SetLastMonth(DateOnly? lastMonth, DateOnly today, DateTime updatedOnUtc)` | Comprueba, en orden: `HasEnded`; el destino; no anterior al inicio (`LastMonthBeforeStart`); y no anterior al mes previo al actual (`MonthInPast`). Elimina los cambios posteriores |
| `bool EndBy(DateOnly lastMonth, DateTime updatedOnUtc)` | Termina por archivar o cambiar de tipo. Si empieza después de ese mes, devuelve `false` y el handler lo elimina. Si ya termina antes, no cambia nada |
| `Result Discard(DateOnly today)` | Solo dice si se puede eliminar: empieza en el mes en curso o después (`AlreadyStarted`) |

- `HasEnded`: su último mes es anterior al mes en curso.
- **El destino** lo comprueba cada agregado con un método abstracto protegido, que también usa su `Create`.
- La comprobación común de `Create` es: destino; monto; mes de inicio no pasado; último mes no anterior al de inicio.
- Los errores comunes van en `RecurringAmountErrors`, en `Domain/Shared/`.
- `DateRange` gana `OfMonth(DateOnly)` y `OfYear(int)`, para que las consultas no calculen los límites cada una.

**Agregados**

| Agregado y carpeta | `Create` | El destino lo admite si | Error |
|---|---|---|---|
| `Budget` (`Budgets/`) | `(userId, subcategory, amount, startMonth, lastMonth?, today, createdOnUtc)` | La subcategoría está disponible y es fija o variable | `Category.IsArchived`, `Category.SubcategoryIsArchived`, `Budget.TypeNotAllowed` |
| `AnnualGoal` (`AnnualGoals/`) | `(userId, subcategory, amount, startMonth, spentBefore, today, createdOnUtc)` | Está disponible y es ocasional | Los de categoría y `AnnualGoal.TypeNotAllowed` |
| `SavingsContribution` (`SavingsContributions/`) | `(userId, wallet, decimal amount, startMonth, lastMonth?, today, createdOnUtc)`, en la moneda del wallet | Está activo, es de ahorro y su propósito no es `OccasionalExpenses` | `Wallet.IsArchived`, `SavingsContribution.WalletNotAllowed` |
| `ExpectedIncome` (`ExpectedIncomes/`) | `(userId, amount, startMonth, lastMonth?, today, createdOnUtc)` | Siempre | — |

`Budget` y `AnnualGoal` tienen la navegación `Subcategory`, y `SavingsContribution`, `Wallet`. Hay que cargarlas para cambiar el monto o el último mes; la subcategoría, con su categoría.

**`AnnualGoal`** añade:

- `SpentBefore` (`Money`): lo gastado en el año de inicio hasta el momento de crearla. Es cero si empieza en un año posterior.
- `Result End(DateOnly today, DateTime updatedOnUtc)`: último mes, el actual. Si ya terminó, `HasEnded`; si aún no empieza, `NotStarted`, porque lo que corresponde es eliminarla.
- `Money? GetGoal(int year)`: el monto del último mes de ese año en que está vigente. `null` si no lo está en ninguno.
- `Money? GetContribution(DateOnly month)`, que se calcula así dentro de cada año:
  1. Se empieza en enero, o en el mes de inicio si es de ese año. Al apartar se le descuenta `SpentBefore` solo en el año de inicio.
  2. Cada vez que cambia el monto, lo que falta es la meta, menos `SpentBefore`, menos los aportes de los meses anteriores del año. El aporte es lo que falta entre los meses que quedan hasta diciembre, incluido ese, redondeado hacia abajo al centavo.
  3. En diciembre, el aporte es todo lo que falta.
  4. Si lo que falta es cero o menos, el aporte es cero.

  Ejemplo: una meta de 100 desde enero da 8,33 al mes y 8,37 en diciembre. Si en julio sube a 200, ya se apartaron 49,98 y quedan 150,02: son 25,00 al mes y 25,02 en diciembre.

**Lo que se elimina:** `BudgetPeriod`, `BudgetTransaction`, `BudgetFrequency`, `BudgetPeriodService` y `TransactionRecategorizedEvent`. `Transaction.Update` deja de lanzar ese evento; lo demás de `Transaction` no cambia. No hay eventos nuevos.

### Application

Handlers y validators `internal sealed`. Todo id se carga con el filtro del usuario: subcategoría por `x.Category.UserId`, y lo demás por `x.UserId`.

**Comandos**

| Carpeta | Comando | Handler |
|---|---|---|
| `Budgets/Create/` | `CreateBudgetCommand(SubcategoryId, CurrencyCode, Amount, StartMonth, LastMonth?)` → `Guid` | Carga la subcategoría (`GetSubcategoryAsync`, como en transacciones) y sus presupuestos. Si alguno se cruza, `BudgetErrors.AlreadyExists` |
| `Budgets/ChangeAmount/` | `ChangeBudgetAmountCommand(Id, Amount, FromMonth)` | `ChangeAmount` |
| `Budgets/SetLastMonth/` | `SetBudgetLastMonthCommand(Id, LastMonth?)` | Si al alargarlo se cruza con otro, `AlreadyExists`. Después, `SetLastMonth` |
| `Budgets/Discard/` | `DiscardBudgetCommand(Id)` | `Discard` y, si va bien, `Remove` |
| `AnnualGoals/Create/` | `CreateAnnualGoalCommand(SubcategoryId, CurrencyCode, Amount, StartMonth)` → `Guid` | Igual. Si no empieza en un año posterior al actual, suma antes lo gastado en su año de inicio, en su moneda |
| `AnnualGoals/ChangeAmount/`, `End/`, `Discard/` | `ChangeAnnualGoalAmountCommand(Id, Amount, FromMonth)`, `EndAnnualGoalCommand(Id)`, `DiscardAnnualGoalCommand(Id)` | Los métodos del agregado |
| `SavingsContributions/Create/` | `CreateSavingsContributionCommand(WalletId, Amount, StartMonth, LastMonth?)` → `Guid` | Carga el wallet y sus aportes |
| `SavingsContributions/ChangeAmount/`, `SetLastMonth/`, `Discard/` | Como en presupuestos | Como en presupuestos |
| `ExpectedIncomes/Create/` | `CreateExpectedIncomeCommand(CurrencyCode, Amount, StartMonth, LastMonth?)` → `Guid` | Compara con los de la misma moneda |
| `ExpectedIncomes/ChangeAmount/`, `SetLastMonth/`, `Discard/` | Como en presupuestos | Como en presupuestos |

**Validators:** ids no vacíos; `MustBePositiveAmount`; `MustBeValidCurrencyCode`; tipo de presupuesto, si se indica, dentro del enum; y meses y años dentro de los 5 anteriores y los 5 posteriores al actual, con una regla compartida que se evalúa en cada llamada. Que un mes haya pasado lo comprueba el dominio.

**Gasto de un rango (`Budgets/SpendingExtensions.cs`)**

Suma en la base las transacciones `Paid` y `Pending` de categorías de gasto, con `TransactionDate` en el rango, agrupadas por subcategoría y moneda. No filtra por subcategorías archivadas. Lo usan la lista de presupuestos, las metas y el plan.

**Reparto del gasto de un mes (`Budgets/MonthlySpending.cs`)**

Cada suma va al primer caso que se cumpla:

1. La subcategoría tiene un presupuesto vigente ese mes en esa moneda → gasto de ese presupuesto.
2. Tiene un presupuesto vigente en otra moneda → no presupuestado.
3. Tiene una meta vigente ese mes → gasto ocasional.
4. Su tipo actual es ocasional → gasto ocasional.
5. En otro caso → no presupuestado.

Los casos 2 y 3 van antes que el tipo actual para que cambiarlo no mueva lo gastado en meses anteriores. La lista de presupuestos y el plan usan el mismo reparto, así que no pueden dar cifras distintas.

**Movimientos de ahorro de un mes (`SavingsContributions/SavingsMovementExtensions.cs`)**

Por cada wallet de ahorro, activo o archivado, suma en la base las operaciones de `wallet_history` con `Date` en el mes:

- **Aportado:** `Transfer` con monto positivo cuyo otro wallet es `Daily`, e `Income` cuya transacción no está anulada.
- **Retirado:** `Transfer` con monto negativo cuyo otro wallet es `Daily`, en positivo.

No cuentan `InitialBalance`, `Adjustment`, `Voided` ni las transferencias entre wallets de ahorro.

**Consultas**

| Carpeta | Consulta | Respuesta |
|---|---|---|
| `Budgets/GetList/` | `GetBudgetListQuery(Month)` | `MonthlyBudgetsResponse`: por categoría, sus presupuestos vigentes (tipo, moneda, monto, gastado, restante, inicio y último mes) y la suma por moneda; aparte, lo no presupuestado por subcategoría y moneda |
| `Budgets/GetById/` | `GetBudgetByIdQuery(Id, Month)` | `BudgetResponse`: lo mismo de uno, sus cambios de monto y sus compras del mes, con fecha, descripción, monto y estado |
| `AnnualGoals/GetList/` | `GetAnnualGoalListQuery(Year)` | `AnnualGoalSummaryResponse`: subcategoría, categoría, meta, gastado, restante y el aporte de cada mes vigente |
| `AnnualGoals/GetById/` | `GetAnnualGoalByIdQuery(Id, Year)` | `AnnualGoalResponse`: lo mismo de una, sus cambios de monto y sus compras |
| `SavingsContributions/GetList/` | `GetSavingsContributionListQuery(Month)` | `MonthlyContributionsResponse`: por wallet, previsto, aportado, por aportar, retirado y cambios de monto; y la suma por moneda |
| `ExpectedIncomes/GetList/` | `GetExpectedIncomeListQuery(Month)` | `ExpectedIncomeSummaryResponse`: moneda, monto, inicio, último mes y cambios de monto |
| `MonthlyPlan/Get/` | `GetMonthlyPlanQuery(Month)` | `MonthlyPlanResponse`: una entrada por moneda, según la tabla de abajo |

- La lista y el detalle de presupuestos agrupan por la categoría actual de la subcategoría.
- Lo gastado de una meta en un año son las compras de su subcategoría en su moneda, desde enero hasta su último mes, o hasta diciembre. Incluye las que contaron en un presupuesto mensual antes de crearla, porque también se descontaron del aporte.

**Plan del mes.** Aparece cada moneda que tenga algo previsto u ocurrido:

| Parte | Previsto | Ocurrido |
|---|---|---|
| Ingreso | `ExpectedIncome` vigente, o vacío | Ingresos `Paid` con `TransactionDate` en el mes |
| Fijos y variables | Suma de los presupuestos vigentes, por tipo actual | Gasto de esos presupuestos |
| Gastos ocasionales | Suma de `GetContribution` de las metas | Aportado a los wallets de propósito `OccasionalExpenses` sin aporte vigente ese mes |
| Ahorro | Suma de los aportes vigentes | Aportado a los demás wallets de ahorro |
| No presupuestado | — | Del reparto |
| Gasto ocasional | — | Del reparto |

Lo libre es el ingreso previsto menos los otros cuatro previstos. Sin ingreso esperado, va vacío.

**Cambios en lo que ya existe**

| Handler | Cambio |
|---|---|
| `ArchiveCategoryHandler`, `ArchiveSubcategoryHandler` | Si el dominio acepta, `EndBy` del mes de `Today` en los presupuestos y metas de sus subcategorías |
| `UpdateSubcategoryHandler` | Al pasar a ocasional, `EndBy` del mes anterior en sus presupuestos. Al dejar de serlo, en sus metas. Entre fija y variable, nada |
| `ArchiveWalletHandler` | `EndBy` del mes de `Today` en sus aportes |
| `UpdateWalletHandler` | Si el propósito pasa a `OccasionalExpenses`, `EndBy` del mes anterior |
| `CreateCategoryHandler`, `CreateSubcategoryHandler`, `LoadCategoryCatalogHandler` y las consultas de categorías | Incluyen el tipo |

Un solo guardado en todos. Terminar y eliminar lo que se queda sin meses está en un único método compartido, para que ningún handler olvide el segundo caso.

**Tipos sugeridos del catálogo**

| Categoría | Fijo | Variable | Ocasional |
|---|---|---|---|
| Vivienda | Arriendo, Hipoteca, Alícuota, Seguro de vivienda | Jardín y limpieza | Mantenimiento y reparaciones, Impuestos y tasas |
| Servicios básicos | Internet, Telefonía | Luz, Agua, Gas | — |
| Víveres | — | Todas | — |
| Restaurantes y delivery | — | Todas | — |
| Transporte y vehículos | Seguro de vehículo | Combustible, Parqueo y peajes, Taxis y apps, Transporte público | Mantenimiento y reparaciones, Tasas, Multas |
| Salud | Seguro médico, Gimnasio | Consultas y exámenes, Medicinas, Suplementos | — |
| Educación | — | — | Todas |
| Compras y hogar | — | Cuidado personal, Mascotas | Ropa y calzado, Accesorios, Joyería, Artículos para el hogar, Herramientas, Papelería |
| Ocio y viajes | — | Cine y teatro, Deportes | Viajes, Paseos |
| Suscripciones y tecnología | Streaming, Software | — | Electrónicos |
| Finanzas e impuestos | Préstamos, Seguridad social, Seguro de vida, Seguros de tarjetas | Comisiones bancarias, Intereses | Impuestos, Bienes raíces, Trámites |
| Trabajo y negocio | Herramientas y software, Servicios profesionales | Comisiones | Equipos de trabajo |
| Otros | — | Donaciones, Colaboraciones, Loterías y apuestas, Gastos menores | Regalos, Celebraciones |

**Lo que se elimina:** `Budgets/UpdateLimit/`, `Budgets/ReassignTransaction/`, `BudgetModel`, `BudgetPeriodModel`, `BudgetTransactionModel`, los tres `UpdateBudgetOn…EventHandler` y el registro de `BudgetPeriodService` en `DependencyInjection.cs`. `TransactionPaidEvent` y `TransactionUnpaidEvent` siguen, con sus handlers del resumen.

### Infrastructure

- Una configuración por agregado. Lo común (montos, meses, índice por `UserId`) va en una extensión compartida de `Configurations/`.
- `Amounts` se mapea con `OwnsMany` a su propia tabla, como los roles de `User`, con clave `Id` e índice único por dueño y `FromMonth`. Se carga siempre con su dueño, sin `Include`.
- `RecurringAmount` no se mapea: EF ve cuatro entidades sin relación entre ellas.
- Relaciones con `subcategories` y `wallets` con `DeleteBehavior.Restrict`.
- `Subcategory.BudgetType` como texto de hasta 40 caracteres.
- `ICoinlyDbContext` y `ApplicationDbContext`: salen `BudgetPeriods` y `BudgetTransactions`; entran `AnnualGoals`, `SavingsContributions` y `ExpectedIncomes`.
- El gasto por rango usa el índice `(UserId, TransactionDate)`, que ya existe.

### API

| Endpoint | Ruta | Éxito | Errores |
|---|---|---|---|
| `CreateBudget` | `POST budgets` | 201 + `Guid` | 400, 404, 409 |
| `GetBudgets` | `GET budgets?month=` | 200 | 400 |
| `GetBudgetById` | `GET budgets/{id}?month=` | 200 | 400, 404 |
| `ChangeBudgetAmount` | `PUT budgets/{id}/amount` | 202 | 400, 404 |
| `SetBudgetLastMonth` | `PUT budgets/{id}/lastmonth` | 202 | 400, 404, 409 |
| `DiscardBudget` | `DELETE budgets/{id}` | 202 | 400, 404 |
| `CreateAnnualGoal` | `POST annualgoals` | 201 + `Guid` | 400, 404, 409 |
| `GetAnnualGoals` | `GET annualgoals?year=` | 200 | 400 |
| `GetAnnualGoalById` | `GET annualgoals/{id}?year=` | 200 | 400, 404 |
| `ChangeAnnualGoalAmount` | `PUT annualgoals/{id}/amount` | 202 | 400, 404 |
| `EndAnnualGoal` | `PUT annualgoals/{id}/end` | 202 | 400, 404 |
| `DiscardAnnualGoal` | `DELETE annualgoals/{id}` | 202 | 400, 404 |
| `CreateSavingsContribution`, `GetSavingsContributions`, `ChangeSavingsContributionAmount`, `SetSavingsContributionLastMonth`, `DiscardSavingsContribution` | `contributions`, con las mismas rutas que `budgets` salvo el detalle | Igual | Igual |
| `CreateExpectedIncome`, `GetExpectedIncomes`, `ChangeExpectedIncomeAmount`, `SetExpectedIncomeLastMonth`, `DiscardExpectedIncome` | `expectedincomes`, con las mismas rutas que `budgets` salvo el detalle | Igual | Igual; crear no da 404 |
| `GetMonthlyPlan` | `GET plan?month=` | 200 | 400 |

- `month` y `year` son obligatorios.
- Todos declaran además el 500 y exigen autenticación. `EndpointTags` gana `AnnualGoals`, `SavingsContributions`, `ExpectedIncomes` y `MonthlyPlan`.
- `POST categories` recibe `subcategories: [{ name, budgetType }]`. Crear y editar subcategorías reciben `budgetType`, y las consultas lo devuelven.
- Se eliminan `UpdateBudget` y `GET budgets/year/{year}`.
- `Aurora.Coinly.Api.http` cambia a las rutas nuevas.

### Cómo se cumple cada criterio

| Criterio | Dónde |
|---|---|
| COI-19.1 | `Category.Create` y `AddSubcategory` con el tipo; `BudgetTypeRequired`; un tipo desconocido lo rechazan la lectura del JSON o el validator. |
| COI-19.2 | `Category.UpdateSubcategory` → `IsArchived`, `SubcategoryIsArchived`. |
| COI-19.3 | `BudgetTypeNotAllowed`. |
| COI-19.4 | `StarterCategoryCatalog` con los tipos sugeridos. |
| COI-19.5 | Filtro por `UserId` → 404. |
| COI-20.1 | `Budget.Create` y `GetAmount`; suma por categoría y moneda en `GetBudgetListHandler`. |
| COI-20.2 | `ChangeAmount` añade una versión y no toca las anteriores. |
| COI-20.3 | `SetLastMonth`; `EndBy` al archivar la subcategoría o la categoría. |
| COI-20.4 | Errores de `Budget`, de categoría y de `RecurringAmount`; `Budget.AlreadyExists` → 409. |
| COI-20.5 | Filtro por `UserId` → 404. |
| COI-21.1 | Gasto por `TransactionDate` de `Paid` y `Pending`, calculado al consultar. Restante negativo si hay exceso. |
| COI-21.2 | Lo mismo: anular o editar cambia la transacción, y pagar no cambia su `TransactionDate`. |
| COI-21.3 | El presupuesto y las compras apuntan a la subcategoría; la categoría se lee al consultar. |
| COI-21.4 | Casos 2 y 5 del reparto. El gasto no incluye `Planned` ni ingresos. |
| COI-21.5 | `GetBudgetByIdHandler`; filtro por `UserId` → 404. |
| COI-22.1 | `GetContribution`, con `SpentBefore`. |
| COI-22.2 | `GetGoal` y el gasto del año. El aporte no lee compras. |
| COI-22.3 | `ChangeAmount` y el paso 2 del cálculo; `End` y `EndBy`. |
| COI-22.4 | `UpdateSubcategoryHandler`, en el mismo guardado. |
| COI-22.5 | `AnnualGoal.TypeNotAllowed`, los errores comunes, `AnnualGoal.AlreadyExists` → 409 y filtro por `UserId` → 404. |
| COI-23.1 | `SavingsContribution` con `GetAmount`, `ChangeAmount` y `SetLastMonth`; suma por moneda en la consulta. |
| COI-23.2 | Movimientos de ahorro: aportado y retirado por separado. |
| COI-23.3 | Los tipos de operación que cuentan y los que no. |
| COI-23.4 | `ArchiveWalletHandler` y `UpdateWalletHandler` con `EndBy`. |
| COI-23.5 | `SavingsContribution.WalletNotAllowed`, `Wallet.IsArchived`, los errores comunes, `AlreadyExists` → 409 y filtro por `UserId` → 404. |
| COI-24.1 | `ExpectedIncome` con la lógica común. |
| COI-24.2 | Previstos y monto libre del plan. |
| COI-24.3 | Columna "Ocurrido" del plan, con las dos líneas propias. |
| COI-24.4 | Una entrada por moneda, con `GetAmount` del mes pedido; sin ingreso esperado, sin monto libre. |
| COI-24.5 | Validator de moneda, errores comunes, `ExpectedIncome.AlreadyExists` → 409 y filtro por `UserId` → 404. |

## 7. Errores y códigos HTTP

| Caso | Error | HTTP |
|---|---|---|
| No existe, es de otro usuario o no está vigente en el mes o año pedido | `Budget.NotFound`, `AnnualGoal.NotFound` | 404 |
| No existe o es de otro usuario | `SavingsContribution.NotFound`, `ExpectedIncome.NotFound`, `Category.SubcategoryNotFound`, `Wallet.NotFound` | 404 |
| Ya hay otro en esos meses | `Budget.AlreadyExists`, `AnnualGoal.AlreadyExists`, `SavingsContribution.AlreadyExists`, `ExpectedIncome.AlreadyExists` | 409 |
| Subcategoría de gasto sin tipo, o de ingreso con tipo | `Category.BudgetTypeRequired`, `Category.BudgetTypeNotAllowed` | 400 |
| Presupuestar una de ingreso u ocasional | `Budget.TypeNotAllowed` | 400 |
| Fijar una meta en una que no es ocasional | `AnnualGoal.TypeNotAllowed` | 400 |
| Aporte en un wallet de uso diario o para gastos ocasionales | `SavingsContribution.WalletNotAllowed` | 400 |
| Se indica una categoría en lugar de una subcategoría | `Category.SubcategoryRequired` | 400 |
| Subcategoría, categoría o wallet archivado | `Category.SubcategoryIsArchived`, `Category.IsArchived`, `Wallet.IsArchived` | 400 |
| Monto que no es mayor que cero | `RecurringAmount.InvalidAmount` (antes lo detiene el validator) | 400 |
| Mes de inicio, de cambio o último ya pasado | `RecurringAmount.MonthInPast` | 400 |
| Último mes anterior al de inicio | `RecurringAmount.LastMonthBeforeStart` | 400 |
| Cambio de monto fuera de sus meses | `RecurringAmount.MonthOutOfRange` | 400 |
| Cambiar algo que ya terminó | `RecurringAmount.HasEnded` | 400 |
| Terminar una meta que aún no empieza | `AnnualGoal.NotStarted` | 400 |
| Eliminar algo que ya contó en meses pasados | `RecurringAmount.AlreadyStarted` | 400 |
| Entrada inválida (moneda, id vacío, año fuera de rango) | `ValidationError` | 400 |

Se eliminan de `BudgetErrors` los que dejan de usarse, como `PeriodNotFound`.

## 8. Datos y migraciones

Una migración, `RedesignBudgets`, generada con `dotnet ef` y sin SQL a mano:

- **`subcategories`:** entra `budget_type`, opcional.
- **`budgets`:** salen `category_id`, `year` y `frequency`; entran `subcategory_id`, `start_month` y `last_month`.
- **Nuevas:** `annual_goals`, `savings_contributions` y `expected_incomes`, y las tablas de montos `budget_amounts`, `annual_goal_amounts`, `savings_contribution_amounts` y `expected_income_amounts`.
- **Se eliminan:** `budget_periods` y `budget_transactions`.

**Requisito antes de aplicarla:** vaciar todo menos los usuarios (`users`, `user_roles` y `user_tokens`), en staging y en las bases locales. Conservar los wallets obligaría a quitar de su historial las operaciones de transacciones y cuadrar los saldos. La migración no vacía nada:

- con filas en `budgets`, falla al crear la relación con `subcategories`, y la API no arranca;
- con subcategorías de gasto anteriores, no falla, pero quedan sin tipo, algo que el modelo no permite;
- con un `TransactionRecategorizedEvent` pendiente en `outbox_messages`, el job lo marca con error.

**`Down`:** el que genera EF. Recupera el esquema, no los datos.

Staging aplica la migración al arrancar; producción, a mano.

**Documentación que cambia en el mismo PR:**
- `README.md`: presupuestos, metas, ahorro, plan del mes, categorías y enums.
- `CLAUDE.md`: `BudgetPeriodService` y los efectos por eventos.
- Rules: `domain-model.md` (tipos, `RecurringAmount`, qué se puede eliminar), `domain-events-outbox.md` (efectos que quedan), `ef-core-queries.md`, `concurrency.md`, `architecture-tests.md` y `startup-and-migrations.md` (la migración nueva).
- Skills `domain-entity`, `create-feature` y `unit-testing`: ejemplos que citan los presupuestos actuales.

## 9. Tests

- **Domain:**
  - `CategoryTests`: crear, añadir y editar con tipo, sin él y en ingreso; mover, archivar y reactivar lo conservan (COI-19.1 a COI-19.3).
  - `BudgetTests`, que cubre además la lógica común:
    - monto en el mes de inicio, antes, después y al año siguiente (COI-20.1);
    - cambios de monto: en el mismo mes, con uno posterior programado, fuera de rango y en un mes pasado (COI-20.2, COI-20.4);
    - último mes: poner, mover, quitar, anterior al inicio y ya terminado (COI-20.3, COI-20.4);
    - `Overlaps`, `EndBy` y `Discard`, con lo que queda sin ningún mes;
    - el primer día del mes en UTC, con el margen de un día;
    - subcategoría de cada tipo, de ingreso y archivada (COI-20.4);
    - cada operación rechazada lo deja como estaba.
  - `AnnualGoalTests`: los ejemplos de COI-22.1 y COI-22.3; el redondeo de la sección 6; meta ya superada; meta que baja; año siguiente; terminar y sin empezar; los aportes de un año suman la meta (COI-22.1 a COI-22.5).
  - `SavingsContributionTests` y `ExpectedIncomeTests`: sus reglas de `Create` (COI-23.5, COI-24.1, COI-24.5).
  - `DateRangeTests`: `OfMonth` y `OfYear`, también en febrero bisiesto.
  - `TransactionTests`: `Update` ya no lanza eventos.
- **Application:**
  - Crear, cambiar, terminar y eliminar de los cuatro: caso correcto, recurso ajeno → `NotFound` y cruce de meses → `AlreadyExists` (COI-20.4, COI-20.5, COI-22.5, COI-23.5, COI-24.5).
  - `CreateAnnualGoalHandler`: lo gastado este año, en otra moneda y con inicio el año siguiente (COI-22.1).
  - Reparto del gasto: los cinco casos, también tras un cambio de tipo (COI-21.4, COI-22.4).
  - `GetBudgetListHandler` y `GetBudgetByIdHandler`: gastado, exceso, suma por categoría y moneda, planificadas y anuladas fuera, mes no vigente (COI-21.1, COI-21.2, COI-21.4, COI-21.5).
  - `GetAnnualGoalListHandler` y `GetAnnualGoalByIdHandler` (COI-22.2).
  - Movimientos de ahorro: cada tipo de operación, ingreso anulado y transferencia entre wallets de ahorro (COI-23.2, COI-23.3).
  - `GetMonthlyPlanHandler`: el ejemplo de COI-24.2, falta de dinero, dos monedas y sin ingreso esperado (COI-24.2 a COI-24.4).
  - Archivar categoría, subcategoría y wallet, y cambiar tipo y propósito: termina en el mes que toca y elimina lo que queda sin meses (COI-20.3, COI-22.3, COI-22.4, COI-23.4).
  - `StarterCategoryCatalog`: toda subcategoría de gasto tiene tipo y ninguna de ingreso lo tiene (COI-19.4).
  - Validators, con los límites del rango de años: 5 y 6 años antes y después del actual.
- **Arquitectura:** sin cambios en los tests. Tienen que seguir viendo los cuatro agregados, que heredan de `BaseEntity` a través de `RecurringAmount`; se comprueba al implementar.
- **Verificación manual** (en una base desechable):
  - Aplicar la migración sin datos, revertirla con `Down` y volver a aplicarla.
  - Recorrer por HTTP los 30 criterios. Los tests de Application usan una base simulada, así que no prueban que las consultas funcionen en PostgreSQL.
  - Mover una subcategoría con presupuesto y gastos de varios meses, y consultar los meses anteriores (COI-21.3).
  - Cambiar una subcategoría a ocasional y crear su meta en la llamada siguiente (COI-22.4).
  - Comprobar con SQL que lo gastado de un mes es igual en la lista y en el plan, y que coincide con la suma directa de las transacciones.
  - Comprobar que el dashboard y el resumen mensual responden como antes, y que `coinly.outbox_messages` no tiene errores.

## 10. Riesgos y preguntas abiertas

- **Datos anteriores en staging:** hay que vaciarla antes de fusionar (sección 8). Con presupuestos anteriores, la migración falla y la API no arranca.
- **Contrato de la API:** cambian los presupuestos por completo, y crear categorías y subcategorías de gasto exige el tipo. Un front sin adaptar no podría crear ninguna. Tiene que adaptarse a la vez.
- **Concurrencia:** dos altas simultáneas pueden crear dos presupuestos en los mismos meses. Se arregla eliminando uno (supuesto 25).
- **Fin de mes:** archivar o cambiar el tipo en la última noche del mes, hora de Ecuador, cuenta ya como el mes siguiente. El presupuesto termina un mes más tarde de lo esperado, y la persona puede corregirlo solo mientras la subcategoría esté activa.
- **`RecurringAmount` es la primera clase base entre `BaseEntity` y un agregado.** Si EF o los tests de arquitectura ponen problemas, se ve en la primera tarea que la use, antes de repetirla en los otros tres.
- **Tamaño:** el PR será grande, con cuatro agregados y 23 endpoints. El plan tiene que ordenarlo por historias para que se pueda revisar por commits.
- **Preguntas abiertas:** ninguna.
