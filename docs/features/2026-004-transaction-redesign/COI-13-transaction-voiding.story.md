# Anular una transacción registrada por error — Historia

**Fecha:** 2026-12-24
**Estado:** Implementado
**Tickets:** COI-13
**Feature:** `docs/features/2026-004-transaction-redesign/feature.md`
**Spec:** `docs/features/2026-004-transaction-redesign/transaction-redesign.design.md`

## Historia

**Como** persona que registra sus ingresos y gastos día a día, **quiero** anular una transacción que registré por error, **para** que mis cuentas queden como si nunca hubiera existido, sin inventar otro movimiento que la compense.

## Criterios de aceptación

1. **Dado** que "Banco" tenía 100 USD y registré por error un gasto de contado de 30 USD, **cuando** lo anulo, **entonces** queda anulado, "Banco" vuelve a 100 USD y su historial muestra el gasto original de -30 USD y una anulación de +30 USD con fecha de hoy. Funciona igual con un gasto a crédito ya pagado.
2. **Dado** que ese gasto se pagó en marzo y contó en el presupuesto de su categoría, **cuando** lo anulo en mayo, **entonces**, unos segundos después, deja de contar en el resumen de marzo y en ese presupuesto, y los de mayo no cambian. Se cumple también si su subcategoría se movió después a otra categoría, o si el gasto está en una moneda distinta de la primera que usé ese año.
3. **Dado** que registré por error un ingreso de 200 USD en "Banco", **cuando** lo anulo, **entonces** su saldo baja 200 USD. Si "Banco" tiene menos de 200 USD y no permite saldo negativo, recibo un 400 y nada cambia. También recibo un 400 al anular cualquier transacción pagada cuyo wallet está archivado.
4. **Dado** que tengo un gasto a crédito pendiente, **cuando** lo anulo, **entonces** queda anulado y ningún saldo cambia. Si después intento pagarlo o anularlo otra vez, recibo un 400.
5. **Dado** que otra persona tiene sus propias transacciones, **cuando** intento anular una de ellas, **entonces** recibo un 404, igual que si no existiera.

## Notas

- **Anulada reemplaza a eliminada:** hoy solo se puede eliminar una transacción pendiente.
- **Es definitivo:** si se anuló sin querer, se registra de nuevo.
- **No se pide fecha ni motivo.** La fecha de la anulación en el historial es la del día de la persona, como en los ajustes de saldo.
- **Wallets de ahorro:** anular un ingreso que entró en uno de ellos también baja su saldo, aunque ese wallet no pague gastos.
- **Dos monedas en el resumen:** se corrige aquí que el resumen mensual no sume una segunda moneda. Si no, al anular se descontaría un monto que nunca contó.
- **Fuera de alcance:**
  - historia 2: devolver a pendiente un gasto a crédito pagado;
  - historia 4: descartar una planificada, que se borra en lugar de anularse;
  - historia 6: ocultar las anuladas en la lista y en las transacciones recientes del dashboard;
  - anular transferencias y ajustes: no se hará, se corrigen con otra operación.
- **Dependencias:** ninguna. La historia 2 depende de esta, porque corrige el saldo, el resumen y el presupuesto de la misma forma.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Anular transacciones pendientes o pagadas y corregir saldo, resumen mensual y presupuesto |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Transacciones |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
