# Reingeniería de presupuestos (Coinly 2.0) — Feature

**Fecha:** 2026-12-28
**Estado:** Implementado
**Milestone:** Reingeniería de Presupuestos
**Historias:** `docs/features/2026-005-budget-redesign/COI-19-expense-classification.story.md`, `docs/features/2026-005-budget-redesign/COI-20-monthly-budgets.story.md`, `docs/features/2026-005-budget-redesign/COI-21-budget-spending.story.md`, `docs/features/2026-005-budget-redesign/COI-22-annual-goals.story.md`, `docs/features/2026-005-budget-redesign/COI-23-savings-contributions.story.md`, `docs/features/2026-005-budget-redesign/COI-24-monthly-plan.story.md`

## 1. Problema

Un presupuesto (`src/Aurora.Coinly.Domain/Budgets/Budget.cs`) es hoy un límite por categoría y año, y eso no basta para planificar el dinero:

- No distingue un gasto fijo, como internet, de uno variable, como el supermercado, ni de uno ocasional, como un viaje o la matrícula del vehículo.
- Se define por categoría, pero una categoría suele mezclar gastos de distinto tipo. En la clasificación real que sirvió de base al catálogo inicial, 11 de las 14 categorías los mezclan, mientras que 61 de las 67 subcategorías tienen un solo tipo.
- No incluye lo que se aparta para ahorrar, así que no dice cuánto queda libre en el mes.
- Hay que crearlo de nuevo cada año.

Además, sus cifras no son de fiar:

- La lista siempre muestra cero gastado.
- Un presupuesto creado después de registrar los gastos no los incluye.
- Si una subcategoría se mueve a otra categoría, lo ya contado no se recalcula.
- La segunda quincena termina el día 15 del mes siguiente, y el presupuesto semanal deja fuera el último día del año, o los dos últimos si es bisiesto (`src/Aurora.Coinly.Domain/Budgets/BudgetPeriodService.cs`).

Este feature es el quinto paso de **Coinly 2.0**, después de las reingenierías de categorías (`docs/features/2026-001-category-redesign/feature.md`), métodos de pago (`docs/features/2026-002-payment-method-redesign/feature.md`), wallets (`docs/features/2026-003-wallet-redesign/feature.md`) y transacciones (`docs/features/2026-004-transaction-redesign/feature.md`). Recoge lo que las cuatro dejaron para presupuestos y, como ellas, no migra los datos actuales.

## 2. Usuarios afectados

Quien quiere decidir a principios de mes a dónde va su dinero, y prepararse para los gastos que no llegan todos los meses.

## 3. Valor esperado

- Saber cuánto se lleva gastado y cuánto queda, con cifras que coinciden con las transacciones.
- Llegar a un viaje, una matrícula o un impuesto anual con el dinero ya apartado.
- Ver cuánto queda libre en el mes después de los gastos y del ahorro.

Se notaría en que la persona arma su plan una vez, solo cambia lo que cambia, y un gasto anual deja de ser una sorpresa.

## 4. Alcance

**Dentro:**

*Clasificación*

| Parte del plan | Se enlaza a | Cómo se presupuesta |
|---|---|---|
| **Fijo:** se repite cada mes con un monto parecido (internet, alícuota) | Subcategoría de gasto | Monto mensual, con un último mes opcional para compromisos como un préstamo |
| **Variable:** ocurre cada mes y su monto depende del consumo (supermercado, combustible) | Subcategoría de gasto | Monto mensual, también con un último mes opcional |
| **Ocasional:** no llega todos los meses (viajes, matrícula, ropa) | Subcategoría de gasto | Meta anual, de la que sale un aporte mensual |
| **Ahorro:** fondo de emergencia, largo plazo e inversión, meta concreta y ahorro general | Wallet de ahorro, por su propósito | Aporte mensual |

- El tipo se indica en la subcategoría de gasto y se puede cambiar. El catálogo inicial ya trae uno sugerido para cada una.
- El ahorro no se enlaza a subcategorías porque en Coinly 2.0 ahorrar es una transferencia y no un gasto. Se mide por lo que entra en el wallet.
- El dinero para gastos ocasionales se aparta en wallets con ese propósito. Su aporte sale de las metas anuales y cuenta una sola vez en el plan.

*Presupuestar*
- Se presupuesta por subcategoría, y cada categoría muestra la suma de las suyas.
- Un monto mensual se repite cada mes hasta que la persona lo cambia. No hay que rehacerlo cada año, y cambiarlo no altera los meses anteriores.
- Los periodos son solo mensuales y anuales. Desaparecen los semanales, quincenales, trimestrales y semestrales.
- Cada presupuesto está en una moneda y solo cuenta los gastos en ella.

*Lo gastado*
- La lista y el detalle muestran lo gastado y lo que queda, o cuánto se ha excedido.
- Cuentan todos los gastos del periodo, también los registrados antes de crear el presupuesto.
- Un gasto cuenta en la **fecha de compra**, esté pagado o pendiente. Uno a crédito deja de esperar a que se pague.
- Las cifras siguen siendo correctas después de anular o editar un gasto, o de mover su subcategoría a otra categoría. Pagar un gasto o deshacer su pago no las cambia.
- Lo planificado no cuenta como gastado hasta que se confirma.

*Plan del mes*
- Ingreso esperado, menos gastos fijos y variables, aportes para gastos ocasionales y aportes de ahorro: el resultado es lo que queda libre.
- Compara lo planificado con lo que va ocurriendo. Cada moneda se muestra por separado.

**Fuera de alcance:**
- **Que el resumen mensual cuente por la fecha de compra y no por la de pago:** decidido, en un feature posterior. Hasta entonces el resumen cuenta al pagar y el presupuesto al comprar, así que sus cifras de un mismo mes pueden diferir cuando hay gastos a crédito.
- Evolución mensual del gasto recurrente, que el feature 2026-001 había dejado para este, y cualquier gráfico: feature de rediseño del dashboard. La clasificación de este feature le sirve de base.
- Monto objetivo, fecha y progreso de un fondo, y marcar gastos como esenciales para calcular el de emergencia: "Savings goals" en el roadmap.
- Avisar al acercarse a un límite o superarlo: "Reminders and notifications" en el roadmap.
- Repartir una compra entre varias categorías: después de este feature.
- Crear las transacciones de un gasto fijo: "Transaction templates" en el roadmap.
- Convertir monedas: "Multi-currency" en el roadmap.
- Transferir el ahorro automáticamente: no se hará por ahora. Coinly dice cuánto apartar y la persona registra la transferencia.
- Migrar los presupuestos actuales: no se hará. Coinly 2.0 empieza de cero.

### Reglas ya implementadas que cambian

Los documentos de los features anteriores son un registro histórico y no se editan; las historias de este feature recogen la regla nueva.

| Dónde | Regla actual | Regla nueva |
|---|---|---|
| Feature 2026-001, spec de categorías, supuesto 11 | Un presupuesto se ata a una categoría y recibe los pagos de todas sus subcategorías. Mover una subcategoría no recalcula lo asignado | Se ata a una subcategoría, y sus gastos la siguen si cambia de categoría |
| COI-8, criterio 4 | Un gasto a crédito pendiente no cuenta en el presupuesto; cuenta en la fecha en que se paga | Cuenta en la fecha de compra, aunque esté pendiente. En el resumen mensual no cambia nada |
| COI-13 | Al anular un gasto, solo hay que corregir el presupuesto si estaba pagado | También si estaba pendiente |
| COI-14, criterio 2 | Deshacer un pago descuenta el gasto del presupuesto | El gasto sigue contando, porque la compra ocurrió |
| COI-15 | Al editar una transacción, el presupuesto solo cambia si una pagada pasa a otra categoría | Cambia con cualquier otra subcategoría y, en una pendiente, también con otra fecha, monto o moneda |

## 5. Prioridad y tamaño

- **Prioridad:** Alta. Es el siguiente paso de Coinly 2.0, y los cuatro anteriores le prepararon la base.
- **Tamaño:** L (6 historias). Las tres primeras ya sirven por sí solas.

## 6. Historias candidatas

1. Clasificar mis subcategorías de gasto por tipo de presupuesto.
2. Presupuestar mis gastos fijos y variables del mes.
3. Ver cuánto llevo gastado y cuánto me queda.
4. Preparar mis gastos ocasionales con una meta anual.
5. Planificar los aportes a mis fondos de ahorro.
6. Ver el plan del mes y lo que me queda libre.

## 7. Registro en Flowboard

**¿Milestone?** Sí: el feature es de tamaño L. Se crea en `Draft` y pasa a `Active` cuando empiece el trabajo.

| Campo | Valor |
|---|---|
| Nombre | Reingeniería de Presupuestos |
| Descripción | Quinto paso de Coinly 2.0: cada subcategoría de gasto es fija, variable u ocasional, y se presupuesta con un monto mensual que se repite o con una meta anual. El ahorro se planifica como un aporte a cada wallet de ahorro. Lo gastado cuenta en la fecha de compra e incluye los gastos anteriores al presupuesto. El plan del mes muestra ingreso esperado, gastos, aportes y lo que queda libre. Solo hay periodos mensuales y anuales. |
| Color | Emerald |
| Inicio objetivo | — |
| Fin objetivo | — |

## 8. Preguntas abiertas

Ninguna. Las que había quedaron resueltas en las historias:

- Al archivar una subcategoría, su presupuesto termina en el mes en curso, y reactivarla no lo recupera (COI-20, criterio 3).
- El aporte de una meta anual creada a mitad de año reparte lo que falta entre los meses que quedan (COI-22, criterio 1).
- Lo que se retira de un wallet de ahorro se muestra aparte y no resta de lo aportado (COI-23, criterio 2).
- El ingreso esperado es un monto por moneda que indica la persona (COI-24, criterio 1).
