# Ver el plan del mes y lo que me queda libre — Historia

**Fecha:** 2026-12-28
**Estado:** Implementado
**Tickets:** COI-24
**Feature:** `docs/features/2026-005-budget-redesign/feature.md`
**Spec:** `docs/features/2026-005-budget-redesign/budget-redesign.design.md`

## Historia

**Como** persona que ya repartió su dinero entre gastos y ahorro, **quiero** ver en un solo lugar el plan del mes frente a mi ingreso, **para** saber cuánto me queda libre o corregir a tiempo un plan que no me alcanza.

## Criterios de aceptación

1. **Dado** que mi sueldo es de 2500 USD, **cuando** en marzo lo indico como ingreso esperado, **entonces** se repite en cada mes posterior hasta que lo cambie desde otro mes o indique el último, y los meses anteriores no cambian.
2. **Dado** que espero 2500 USD y tengo 800 USD en gastos fijos, 900 en variables, 200 en aportes para gastos ocasionales y 400 en aportes de ahorro, **cuando** consulto el plan de marzo, **entonces** veo cada parte y 200 USD libres. Si el plan suma más que el ingreso, veo cuánto me falta.
3. **Dado** que el mes avanza, **cuando** consulto el plan, **entonces** junto a cada monto previsto veo lo ocurrido: lo recibido, lo gastado en fijos y variables, y lo apartado para gastos ocasionales y ahorro. El gasto no presupuestado y el gasto ocasional del mes aparecen en líneas propias.
4. **Dado** que tengo planes en USD y EUR, **cuando** consulto un mes, pasado o futuro, **entonces** veo un plan por moneda, sin sumarlas, con los montos vigentes en ese mes. Si en una moneda no indiqué ingreso esperado, veo sus gastos y aportes, pero no un monto libre.
5. **Dado** que quiero indicar mi ingreso esperado, **cuando** el monto no es mayor que cero, el mes ya pasó o la moneda no existe, **entonces** recibo un 400; si ya tengo uno en esa moneda y esos meses, un 409. Si intento cambiar el de otra persona, recibo un 404.

## Notas

- **El ingreso esperado es un monto por moneda que indica la persona.** Quien tiene varias fuentes indica la suma. No sale de los ingresos planificados, porque habría que registrarlos cada mes mientras no existan las transacciones recurrentes. Se descartó también un monto por subcategoría de ingreso: da más detalle, pero es más que mantener. Resuelve una pregunta abierta del feature.
- **El monto libre es el del plan.** Lo que hay de verdad para gastar lo dice el saldo de los wallets.
- **El gasto ocasional no resta de lo libre,** porque se paga con lo apartado en meses anteriores. Se muestra para que no quede oculto si no estaba previsto.
- **Lo apartado para gastos ocasionales** es lo que entra en los wallets con ese propósito, con las reglas de la historia 5.
- **Fuera de alcance:** gráficos, comparar meses y llevar el plan al dashboard (rediseño del dashboard).
- **Depende de** las cinco historias anteriores del feature (COI-19 a COI-23).

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Ver el plan del mes por moneda: ingreso esperado, gastos, aportes y lo que queda libre |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería de Presupuestos |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
