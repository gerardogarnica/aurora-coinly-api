# Ver el gasto del mes por categoría y subcategoría en el dashboard — Historia

**Fecha:** 2026-12-21
**Estado:** Implementado
**Tickets:** COI-4
**Feature:** `docs/features/2026-001-category-redesign/feature.md`
**Spec:** `docs/features/2026-001-category-redesign/category-redesign.design.md`

## Historia

**Como** persona que revisa su mes en el dashboard, **quiero** ver en qué categorías y subcategorías se fue mi gasto del mes, **para** entender en qué gasto según mi propia clasificación y no según grupos fijos.

## Criterios de aceptación

1. **Dado** que tengo gastos este mes en varias subcategorías, **cuando** consulto el dashboard, **entonces** veo el gasto del mes por categoría, con su icono y su color, de mayor a menor, y dentro de cada una el desglose por subcategoría. Ya no aparece el desglose por grupo fijo.
2. **Dado** que tengo gasto este mes en más de 10 categorías, **cuando** consulto el dashboard, **entonces** veo las 9 categorías con más gasto y el resto sumado en "Otras".
3. **Dado** que moví "Peajes" de "Transporte" a "Vehículo", **cuando** consulto el dashboard, **entonces** los gastos de "Peajes" cuentan dentro de "Vehículo".
4. **Dado** que archivé "Peajes" después de registrar gastos en ella este mes, **cuando** consulto el dashboard, **entonces** esos gastos siguen contando dentro de su categoría.
5. **Dado** que este mes tengo un gasto eliminado y un ingreso, **cuando** consulto el dashboard, **entonces** ninguno de los dos suma en el desglose del gasto.

## Notas

- **El criterio 5 corrige un comportamiento actual:** hoy los gastos eliminados sí cuentan en el dashboard. Los pendientes del mes siguen contando, como ahora, y el mes se toma por la fecha de la transacción, también como ahora.
- **El criterio 2 conserva el límite actual** de 9 categorías más "Otras".
- **Fuera de alcance:** la evolución mensual del gasto recurrente y cualquier clasificación de presupuesto, que van al feature de presupuestos. El resto del dashboard tampoco cambia: tarjetas, tendencias y transacciones.
- **Depende de** `docs/features/2026-001-category-redesign/COI-1-category-hierarchy.story.md`.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Desglose del gasto del mes por categoría y subcategoría en el dashboard |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería de Categorías |
| Componente | — |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
