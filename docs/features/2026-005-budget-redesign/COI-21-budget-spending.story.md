# Ver cuánto llevo gastado y cuánto me queda — Historia

**Fecha:** 2026-12-28
**Estado:** Implementado
**Tickets:** COI-21
**Feature:** `docs/features/2026-005-budget-redesign/feature.md`
**Spec:** `docs/features/2026-005-budget-redesign/budget-redesign.design.md`

## Historia

**Como** persona que ya fijó sus montos del mes, **quiero** ver lo gastado y lo que me queda en cada subcategoría, **para** saber si puedo gastar más antes de hacerlo, no a fin de mes.

## Criterios de aceptación

1. **Dado** que "Supermercado" tiene 400 USD al mes y en marzo compré 120 USD al contado y 80 USD con "Visa", aún sin pagar, **cuando** consulto marzo, **entonces** veo 200 USD gastados y 200 USD restantes, en la lista y en el detalle, y su categoría suma lo de sus subcategorías. Cuentan también las compras de marzo registradas antes de crear el presupuesto. Si gasto 430 USD, veo que me excedí en 30 USD.
2. **Dado** que una compra de marzo cuenta en su presupuesto, **cuando** la anulo o le cambio la subcategoría, el monto, la fecha o la moneda, **entonces** lo gastado refleja el cambio en cada mes y subcategoría afectados. **Cuando** la pago en abril o deshago ese pago, sigue contando en marzo y nada cambia.
3. **Dado** que "Peajes" tiene presupuesto y gastos en "Transporte", **cuando** la muevo a "Vehículo", **entonces** su presupuesto y todo lo gastado, también el de meses anteriores, aparecen en "Vehículo".
4. **Dado** que en marzo gasté en una subcategoría fija o variable sin presupuesto, o en una moneda distinta de la de su presupuesto, **cuando** consulto marzo, **entonces** veo ese gasto como no presupuestado, en su moneda. Lo planificado y los ingresos no cuentan.
5. **Dado** que quiero saber en qué se fue el dinero, **cuando** abro un presupuesto en un mes, **entonces** veo las compras que suman lo gastado, con su fecha, descripción, monto y estado. Si el presupuesto es de otra persona, recibo un 404.

## Notas

- **Corrige dos errores actuales:** la lista que siempre muestra cero y el presupuesto que ignora los gastos anteriores.
- **El gasto sin presupuesto se muestra** para que cumplir todos los límites no oculte que se gastó de más en otra parte.
- **El resumen mensual no cambia:** sigue contando al pagar, así que puede diferir de estas cifras.
- **Un reembolso no reduce lo gastado,** porque hoy se registra como un ingreso.
- **Fuera de alcance:** los gastos ocasionales (historia 4), los avisos al acercarse al límite, y la evolución y los gráficos (rediseño del dashboard).
- **Depende de** `docs/features/2026-005-budget-redesign/COI-19-expense-classification.story.md` y `docs/features/2026-005-budget-redesign/COI-20-monthly-budgets.story.md`.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Ver lo gastado y lo restante de cada presupuesto mensual, contando por fecha de compra |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Presupuestos |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
