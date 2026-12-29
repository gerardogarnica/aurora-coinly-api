# Presupuestar mis gastos fijos y variables del mes — Historia

**Fecha:** 2026-12-28
**Estado:** Implementado
**Tickets:** COI-20
**Feature:** `docs/features/2026-005-budget-redesign/feature.md`
**Spec:** `docs/features/2026-005-budget-redesign/budget-redesign.design.md`

## Historia

**Como** persona con gastos que se repiten todos los meses, **quiero** fijar un monto mensual para cada subcategoría fija o variable, **para** decidir una sola vez cuánto destino a cada gasto y ajustar solo lo que cambie.

## Criterios de aceptación

1. **Dado** que "Internet" es fija y "Supermercado" variable, **cuando** en marzo les asigno 45 y 400 USD al mes, **entonces** al consultar marzo o cualquier mes posterior, también del año siguiente, veo esos montos y la suma de cada categoría por moneda. En febrero no aparecen.
2. **Dado** que "Supermercado" tiene 400 USD desde marzo, **cuando** indico 450 USD a partir de mayo, **entonces** marzo y abril siguen en 400 USD, y mayo y los siguientes muestran 450 USD.
3. **Dado** que tengo un presupuesto mensual, **cuando** indico su último mes, al crearlo o después, **entonces** aparece hasta ese mes y no en los siguientes. **Cuando** archivo su subcategoría o su categoría, termina en el mes en curso. En ambos casos, los meses anteriores no cambian.
4. **Dado** que quiero presupuestar, **cuando** elijo una subcategoría de ingreso, ocasional o archivada, un monto que no es mayor que cero, un mes de inicio o de cambio ya pasado, o un último mes anterior al de inicio, **entonces** recibo un 400. Si la subcategoría ya tiene un presupuesto en esos meses, recibo un 409. En ambos casos, nada cambia.
5. **Dado** que otra persona tiene sus propias subcategorías y presupuestos, **cuando** intento presupuestar una de sus subcategorías, o ver, cambiar o terminar uno de sus presupuestos, **entonces** recibo un 404, igual que si no existiera.

## Notas

- **Al archivar, el presupuesto termina.** Reactivar la subcategoría no lo recupera; la persona lo crea de nuevo. Resuelve una pregunta abierta del feature. Se descartó impedir que se archive mientras lo tenga, porque obligaría a terminarlos uno a uno al archivar una categoría entera.
- **No se puede empezar en un mes pasado.** Los gastos ya hechos en el mes en curso sí cuentan.
- **El último mes sirve para fijos y variables.** Así hay una sola forma de terminar un compromiso, como un préstamo, y de dejar de presupuestar algo.
- **Pasar de fija a variable, o al revés,** conserva el presupuesto. Pasar a ocasional se resuelve en la historia 4.
- **Un mes excepcional,** como diciembre, se presupuesta con un cambio desde ese mes y otro desde el siguiente.
- **La moneda no cambia:** para usar otra, se termina el presupuesto y se crea uno nuevo.
- **Sustituye a los presupuestos actuales** por categoría y año, con todas sus frecuencias. No se migran.
- **Fuera de alcance:** lo gastado y lo que queda (historia 3), las metas anuales (historia 4) y los aportes de ahorro (historia 5).
- **Depende de** `docs/features/2026-005-budget-redesign/COI-19-expense-classification.story.md`.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Presupuestar las subcategorías fijas y variables con un monto mensual que se repite |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Presupuestos |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
