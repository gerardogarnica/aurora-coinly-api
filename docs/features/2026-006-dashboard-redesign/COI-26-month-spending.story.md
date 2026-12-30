# Ver en qué se fue mi dinero este mes — Historia

**Fecha:** 2026-12-29
**Estado:** Implementado
**Tickets:** COI-26
**Feature:** `docs/features/2026-006-dashboard-redesign/feature.md`
**Spec:** `docs/features/2026-006-dashboard-redesign/dashboard-redesign.design.md`

## Historia

**Como** persona que compra de contado y con crédito, **quiero** ver cuánto he gastado este mes en cada categoría, **para** saber en qué se me va el dinero y frenar a tiempo si me estoy pasando.

## Criterios de aceptación

1. **Dado** que este mes gasté 200 USD en "Alimentación" con "Efectivo", 100 en "Alimentación" con "Visa", que sigue pendiente, y 60 en "Transporte", **cuando** consulto el dashboard, **entonces** veo 360 USD gastados: 300 en "Alimentación" y 60 en "Transporte", cada una con su icono y su color, de mayor a menor. Un gasto planificado, uno anulado o un ingreso no cuentan.
2. **Dado** que en marzo compré algo de 90 USD con "Visa", **cuando** lo pago en abril, **entonces** no aparece en el gasto de abril, porque contó en marzo. Pagar un gasto de este mes o deshacer su pago tampoco cambia la cifra.
3. **Dado** que este mes gasté en 14 categorías, **cuando** consulto el dashboard, **entonces** veo las 14, sin ninguna agrupación "Others". Si archivé una después de gastar en ella, sigue apareciendo. Si moví una subcategoría a otra categoría, sus gastos cuentan en la nueva.
4. **Dado** que este mes gasté 360 USD y 25 EUR, **cuando** consulto el dashboard, **entonces** veo el total y las categorías de cada moneda por separado, sin sumarlas. Una categoría con gastos en las dos aparece en ambas. Si este mes no he gastado nada, veo cero y ninguna categoría.
5. **Dado** que en mi ciudad es 31 de marzo a las 20:00 y en UTC ya es 1 de abril, **cuando** consulto el dashboard indicando mi fecha, **entonces** veo el gasto de marzo. Si no la indico, se usa la fecha UTC; si se aleja más de un día de ella, recibo un 400.

## Notas

- **La fecha funciona igual que en las transacciones,** donde ya se puede indicar el día de la persona con el mismo margen de un día.
- **Aquí se retiran** las tarjetas de ingresos y gastos con su variación, la tendencia de 12 meses, el desglose por subcategoría y el resumen mensual guardado. El ingreso del mes se sigue viendo en el plan.
- **Las cifras cambian al momento,** sin los segundos de espera del resumen mensual.
- **Fuera de alcance:**
  - comparar con otros meses y ver la evolución: feature de informes;
  - lo gastado frente al presupuesto: ya se ve en presupuestos y en el plan;
  - lo planificado y los pagos pendientes (historia 3).
- **Dependencias:** ninguna.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Ver en el dashboard el gasto del mes por categoría y moneda, según la fecha de compra |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería del Dashboard |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
