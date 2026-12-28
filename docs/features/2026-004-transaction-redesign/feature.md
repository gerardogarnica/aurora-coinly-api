# Reingeniería de transacciones (Coinly 2.0) — Feature

**Fecha:** 2026-12-24
**Estado:** Implementado
**Milestone:** Reingeniería de Transacciones
**Historias:** `docs/features/2026-004-transaction-redesign/COI-13-transaction-voiding.story.md`, `docs/features/2026-004-transaction-redesign/COI-14-payment-undo.story.md`, `docs/features/2026-004-transaction-redesign/COI-15-transaction-editing.story.md`, `docs/features/2026-004-transaction-redesign/COI-16-transaction-planning.story.md`, `docs/features/2026-004-transaction-redesign/COI-17-planned-confirmation.story.md`, `docs/features/2026-004-transaction-redesign/COI-18-transaction-filters.story.md`

## 1. Problema

Una transacción registrada por error no se puede corregir sin descuadrar las cuentas:

- Un gasto de contado queda pagado al registrarlo y no hay forma de anularlo.
- "Deshacer pago" devuelve la transacción a pendiente, pero no corrige el saldo del wallet, el resumen mensual ni el presupuesto.
- Ningún dato se puede editar, ni siquiera la descripción.

Tampoco hay dónde anotar lo que se sabe que va a ocurrir, como el sueldo de fin de mes o un seguro que vence en dos semanas: un ingreso o un gasto solo se registra con fecha de hoy o pasada.

Además, algunas vistas no son de fiar:

- Las transacciones recientes del dashboard incluyen las eliminadas, y la lista también las muestra si no se filtra por estado.
- El resumen mensual no suma una segunda moneda: si el primer movimiento del año fue en USD, lo que se pague o cobre en EUR ese año no cuenta.
- La lista no se puede filtrar por wallet ni por ingreso o gasto.

Este feature es el cuarto paso de **Coinly 2.0**, después de las reingenierías de categorías (`docs/features/2026-001-category-redesign/feature.md`), métodos de pago (`docs/features/2026-002-payment-method-redesign/feature.md`) y wallets (`docs/features/2026-003-wallet-redesign/feature.md`). Las tres se encuentran en la transacción, y las dos últimas dejaron para este feature anular gastos de contado y corregir "deshacer pago". Como ellas, no migra los datos actuales.

## 2. Usuarios afectados

Quien registra sus ingresos y gastos día a día, a veces se equivoca, y quiere anticipar los cobros y pagos que ya conoce.

## 3. Valor esperado

- Corregir un error sin inventar movimientos para compensarlo.
- Tener a la vista lo que está por ocurrir, separado de lo que ya ocurrió.
- La base para presupuestos, que necesita que lo gastado sea correcto también después de una corrección, y para las transacciones recurrentes y en cuotas.

Se notaría en que, después de anular, deshacer o editar, el saldo del wallet, el resumen mensual y el presupuesto siguen coincidiendo con lo que pasó de verdad.

## 4. Alcance

**Dentro:**

*Estados*
- Una transacción está **planificada**, **pendiente**, **pagada** o **anulada**. Anulada reemplaza a eliminada.
- Un gasto a crédito queda pendiente hasta que se paga. Un gasto de contado y un ingreso nunca están pendientes: están planificados o pagados.
- Desaparecen los datos de recurrencia y de número de cuota, que hoy no se usan.

*Planificar*
- La persona planifica un ingreso o un gasto que aún no ocurre, con descripción, subcategoría, monto estimado y fecha prevista, de hoy o futura. El método de pago de un gasto y el wallet de un ingreso son opcionales.
- Una planificada no afecta a nada: ni a saldos, ni al resumen mensual, ni a presupuestos, ni al dashboard.
- Se puede editar entera, y descartar. Descartarla la borra sin dejar rastro, porque nunca ocurrió.

*Confirmar*
- La persona confirma la planificada cuando ocurre, con la fecha y el monto reales. En ese momento indica el método o el wallet si faltaba, y puede cambiarlo.
- Al confirmarla se comporta igual que si se registrara entonces: un gasto de contado o un ingreso queda pagado, y un gasto a crédito, pendiente. Si no se puede registrar, por ejemplo por falta de saldo, sigue planificada.
- Coinly nunca la confirma por su cuenta. Si su fecha prevista ya pasó, la señala.

*Anular*
- Sirve para una transacción registrada por error, esté pendiente o pagada. Es definitivo: si se anuló sin querer, se registra de nuevo.
- Si estaba pagada, el saldo del wallet se corrige, y el monto se descuenta del resumen del mes y del presupuesto **en que contó**, no de los actuales. El presupuesto correcto es aquel en que contó aunque su subcategoría se haya movido después a otra categoría.
- El historial del wallet conserva la operación original y añade otra de anulación, con fecha de hoy.
- Se rechaza si el wallet está archivado: primero se reactiva. Anular un ingreso también se rechaza si su dinero ya no está en el wallet, salvo que este permita saldo negativo.

*Deshacer un pago*
- Solo para gastos a crédito: el gasto vuelve a pendiente y se puede pagar otra vez. El dinero vuelve al wallet, y el resumen, el presupuesto y el historial se corrigen igual que al anular.
- También se rechaza si el wallet está archivado. No importa si el método de pago lo está.
- Un ingreso y un gasto de contado no se deshacen; se anulan.

*Editar*

| Estado | Qué se puede cambiar |
|---|---|
| Planificada | Todo |
| Pendiente | Todo, pero el método solo por otro de crédito. La fecha máxima de pago se recalcula |
| Pagada | Descripción, notas y subcategoría. Para cambiar monto, fecha, método o wallet, se anula y se registra otra |
| Anulada | Nada |

- La nueva subcategoría debe ser del mismo tipo, ingreso o gasto, y no estar archivada. Si la de una pagada pasa a otra categoría, el monto pasa también al presupuesto de esa categoría.

*Encontrar*
- La lista se filtra además por wallet y por ingreso o gasto. Las anuladas solo aparecen si se piden.
- Señala las pendientes cuya fecha máxima de pago ya pasó y las planificadas cuya fecha prevista ya pasó.
- Las transacciones recientes del dashboard dejan de incluir las anuladas.
- El resumen mensual suma cada moneda por separado, sin depender de cuál se usó primero.

**Fuera de alcance:**
- Transacciones recurrentes: siguiente fase, "Transaction templates" en el roadmap. Se apoyarán en las planificadas.
- Compras a crédito en cuotas, con intereses, pago mínimo y pagos parciales: siguiente fase, en un feature propio.
- Transferencias y ajustes de wallets como transacciones: no se hará. No son ingresos ni gastos, no tienen categoría y habría que excluirlos de resúmenes y presupuestos. Se ven en el historial de cada wallet.
- Una vista con todos los movimientos juntos, y lo planificado en el dashboard: feature de rediseño del dashboard.
- Planificar una transferencia: con las transacciones recurrentes.
- Decidir si un gasto a crédito cuenta en el presupuesto al comprar o al pagar: feature de presupuestos. Mientras tanto, cuenta al pagar, como hoy.
- Repartir una compra entre varias categorías: después de presupuestos.
- Reembolsos parciales: después. Mientras tanto se registran como un ingreso.
- Avisar de lo planificado o lo vencido: "Reminders and notifications" en el roadmap.
- Etiquetas, comercio y foto del recibo: no por ahora; bastan la descripción y las notas.
- Dos operaciones simultáneas sobre un mismo wallet: necesita su propio spec, recomendado antes de lanzar Coinly 2.0.
- Migrar las transacciones actuales: no se hará. Coinly 2.0 empieza de cero.

### Reglas ya implementadas que cambian

Los documentos de los features anteriores son un registro histórico y no se editan; las historias de este feature recogen la regla nueva.

| Dónde | Regla actual | Regla nueva |
|---|---|---|
| COI-4, criterio 5 | Los gastos eliminados y los ingresos no suman en el desglose del gasto | Tampoco suman los planificados. "Eliminado" pasa a ser "anulado" |
| COI-7, criterio 1 y notas | Un gasto de contado no se puede corregir: deshacer su pago se rechaza | Deshacer su pago se sigue rechazando, pero se puede anular |
| COI-8, notas | Un gasto a crédito siempre nace pendiente | Nace pendiente o planificado. Confirmado, queda pendiente |
| COI-9 y feature 2026-003 | El dinero de un wallet de ahorro solo sale con una transferencia o un ajuste | También sale al anular un ingreso que entró en él |
| COI-10, criterio 4 | El historial distingue saldo inicial, ingreso, gasto, transferencia y ajuste | Distingue además las anulaciones y los pagos deshechos |
| COI-12, criterio 3 | Un wallet archivado no admite ninguna operación; deshacer un pago quedó sin decidir | Tampoco admite anular ni deshacer un pago |

## 5. Prioridad y tamaño

- **Prioridad:** Alta. Bloquea el lanzamiento de Coinly 2.0, y presupuestos necesita que las correcciones cuadren, así que este feature va antes.
- **Tamaño:** L (6 historias).

## 6. Historias candidatas

1. Anular una transacción registrada por error.
2. Deshacer el pago de un gasto a crédito.
3. Corregir los datos de una transacción.
4. Planificar un ingreso o un gasto que aún no ocurre.
5. Confirmar una transacción planificada.
6. Encontrar transacciones por wallet, tipo y estado.

## 7. Registro en Flowboard

**¿Milestone?** Sí: el feature es de tamaño L. Se crea en `Draft` y pasa a `Active` cuando empiece el trabajo.

| Campo | Valor |
|---|---|
| Nombre | Reingeniería de Transacciones |
| Descripción | Cuarto paso de Coinly 2.0: una transacción se puede planificar antes de que ocurra y confirmar después, corregir, y anular si fue un error. Al anular o deshacer un pago se corrigen el saldo del wallet, el resumen mensual y el presupuesto. La lista se filtra por wallet, tipo y estado. Base para presupuestos y para las transacciones recurrentes y en cuotas. |
| Color | Sky |
| Inicio objetivo | — |
| Fin objetivo | — |

## 8. Preguntas abiertas

Ninguna.
