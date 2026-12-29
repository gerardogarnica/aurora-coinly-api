# Preparar mis gastos ocasionales con una meta anual — Historia

**Fecha:** 2026-12-28
**Estado:** Implementado
**Tickets:** COI-22
**Feature:** `docs/features/2026-005-budget-redesign/feature.md`
**Spec:** `docs/features/2026-005-budget-redesign/budget-redesign.design.md`

## Historia

**Como** persona con gastos que no llegan todos los meses, **quiero** fijar una meta anual para cada subcategoría ocasional y saber cuánto apartar al mes, **para** tener el dinero listo cuando llegue el gasto.

## Criterios de aceptación

1. **Dado** que "Viajes" y "Matrícula" son ocasionales, **cuando** en enero fijo 1200 USD al año para "Viajes", **entonces** veo un aporte de 100 USD al mes. **Cuando** en julio fijo 600 USD para "Matrícula", en la que ya gasté 120 USD este año, veo 80 USD al mes hasta diciembre: lo que falta entre los meses que quedan. Cada meta se repite el año siguiente, repartida en doce meses.
2. **Dado** que "Viajes" tiene una meta de 1200 USD y en marzo compro un viaje de 900 USD, **cuando** consulto el año, **entonces** veo 900 USD gastados y 300 USD restantes, o en cuánto me excedí. Lo gastado cuenta con las mismas reglas que un presupuesto mensual, y el aporte de cada mes no cambia.
3. **Dado** que "Viajes" tiene 1200 USD desde enero, **cuando** en julio subo la meta a 1800 USD, **entonces** los aportes de enero a junio siguen en 100 USD y los de julio a diciembre pasan a 200 USD. **Cuando** termino la meta o archivo su subcategoría o su categoría, deja de pedir aportes desde el mes siguiente y conserva lo anterior.
4. **Dado** que una subcategoría tiene un presupuesto mensual, **cuando** la cambio a ocasional, **entonces** ese presupuesto termina en el mes anterior y puedo fijarle una meta desde el mes en curso. Funciona igual en sentido contrario, y lo anterior no cambia.
5. **Dado** que quiero fijar una meta, **cuando** la subcategoría no es ocasional o está archivada, el monto no es mayor que cero o el mes ya pasó, **entonces** recibo un 400; si ya tiene una meta vigente, un 409. Si la subcategoría o la meta es de otra persona, recibo un 404.

## Notas

- **El aporte se reparte entre los meses que quedan,** incluido el actual. Dividir siempre entre doce dejaría la meta incompleta el primer año. Resuelve una pregunta abierta del feature.
- **Los aportes de un año suman la meta exacta,** descontando lo gastado antes de fijarla, aunque haya que redondear centavos.
- **Cambiar el tipo surte efecto desde el mes en curso.** Al archivar, en cambio, el mes en curso todavía cuenta.
- **El aporte es una sugerencia:** Coinly no mueve dinero. Compararlo con lo apartado se ve en la historia 6.
- **Fuera de alcance:** indicar en qué mes llega el gasto para tenerlo listo antes ("Savings goals", en el roadmap), y pasar a la meta del año siguiente lo que sobró o faltó. Hasta entonces, un gasto que llega a principios de año puede encontrar la meta a medio apartar.
- **Depende de** `docs/features/2026-005-budget-redesign/COI-19-expense-classification.story.md`, `docs/features/2026-005-budget-redesign/COI-20-monthly-budgets.story.md` y `docs/features/2026-005-budget-redesign/COI-21-budget-spending.story.md`.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Fijar una meta anual para los gastos ocasionales y calcular su aporte mensual |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Presupuestos |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
