# Deshacer el pago de un gasto a crédito — Historia

**Fecha:** 2026-12-25
**Estado:** Implementado
**Tickets:** COI-14
**Feature:** `docs/features/2026-004-transaction-redesign/feature.md`
**Spec:** `docs/features/2026-004-transaction-redesign/transaction-redesign.design.md`

## Historia

**Como** persona que paga sus tarjetas desde varios wallets, **quiero** deshacer un pago que registré mal, **para** dejar el gasto pendiente y pagarlo bien, sin volver a registrarlo ni descuadrar mis cuentas.

## Criterios de aceptación

1. **Dado** que pagué desde "Banco", que tenía 100 USD, un gasto de 30 USD de "Visa", **cuando** deshago el pago, **entonces** el gasto vuelve a pendiente, sin wallet ni fecha de pago y con la misma fecha máxima de pago. "Banco" vuelve a 100 USD y su historial muestra el pago original de -30 USD y un pago deshecho de +30 USD con fecha de hoy.
2. **Dado** que ese gasto se pagó en marzo y contó en el presupuesto de su categoría, **cuando** deshago el pago en mayo, **entonces**, unos segundos después, deja de contar en el resumen de marzo y en ese presupuesto, y los de mayo no cambian. Se cumple también si su subcategoría se movió después a otra categoría.
3. **Dado** que deshice ese pago, **cuando** pago el gasto otra vez, desde el mismo wallet o desde otro y con la fecha correcta, **entonces** queda pagado con los datos nuevos. Unos segundos después cuenta una sola vez, en la fecha del nuevo pago.
4. **Dado** que tengo un gasto de contado pagado, un ingreso, un gasto a crédito pendiente o anulado, o uno pagado desde un wallet archivado, **cuando** intento deshacer su pago, **entonces** recibo un 400 que dice el motivo y nada cambia. En cambio, si lo archivado es "Visa", el pago se deshace.
5. **Dado** que otra persona tiene sus propias transacciones, **cuando** intento deshacer el pago de una de ellas, **entonces** recibo un 404, igual que si no existiera.

## Notas

- **Corrige un error actual:** hoy el gasto vuelve a pendiente, pero el dinero no vuelve al wallet y el gasto sigue contando en el resumen y en el presupuesto. Además, hoy se puede deshacer el cobro de un ingreso.
- **Deshacer o anular:** se deshace si el gasto es real pero el pago está mal; se anula si el gasto nunca debió registrarse. Un ingreso o un gasto de contado equivocado se anula (COI-13).
- **Sin límites:** no hay plazo para deshacer un pago, y se puede deshacer y volver a pagar las veces que haga falta.
- **De uno en uno:** aunque varios gastos se hayan pagado a la vez, cada pago se deshace por separado.
- **No se pide fecha ni motivo,** igual que al anular.
- **Fuera de alcance:**
  - historia 3: corregir los datos del gasto una vez pendiente;
  - historia 6: señalar que está vencido si su fecha máxima ya pasó;
  - pagos parciales: con las compras en cuotas.
- **Depende de** `docs/features/2026-004-transaction-redesign/COI-13-transaction-voiding.story.md`, que define cómo se corrigen el saldo, el historial, el resumen y el presupuesto.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Deshacer el pago de un gasto a crédito y corregir saldo, resumen mensual y presupuesto |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Transacciones |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
