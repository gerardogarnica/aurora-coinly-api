# Organizar categorías en categoría y subcategoría — Historia

**Fecha:** 2026-12-21
**Estado:** Implementado
**Tickets:** COI-1
**Feature:** `docs/features/2026-001-category-redesign/feature.md`
**Spec:** `docs/features/2026-001-category-redesign/category-redesign.design.md`

## Historia

**Como** persona que lleva sus finanzas en Coinly, **quiero** organizar mis ingresos y gastos en categorías con subcategorías dentro, **para** registrar cada movimiento con el detalle que necesito sin perder la vista agrupada.

## Criterios de aceptación

1. **Dado** que no tengo categorías, **cuando** creo la categoría de gasto "Transporte" con icono y color, y dentro las subcategorías "Combustible" y "Peajes", **entonces** veo "Transporte" con sus dos subcategorías, ambas de gasto, y ninguna me pide grupo ni días para revertir.
2. **Dado** que tengo la categoría "Transporte" con la subcategoría "Peajes", **cuando** cambio el nombre, el icono, el color o las notas de la categoría, o el nombre de la subcategoría, **entonces** veo los nuevos datos, también en las transacciones que ya las usan.
3. **Dado** que tengo "Peajes" dentro de "Transporte" y una categoría de gasto "Vehículo", **cuando** muevo "Peajes" a "Vehículo", **entonces** aparece dentro de "Vehículo" y sus transacciones la acompañan; si intento moverla a una categoría de ingreso, recibo un 400.
4. **Dado** que tengo subcategorías de gasto y de ingreso, **cuando** registro un gasto, **entonces** solo se acepta una subcategoría de gasto; si indico una categoría (no una subcategoría) o una subcategoría de ingreso, recibo un 400.
5. **Dado** que otra persona tiene sus propias categorías, **cuando** intento ver, editar o crear una subcategoría dentro de una de ellas, o mover una subcategoría mía a una de ellas, **entonces** recibo un 404, igual que si no existiera.

## Notas

- **Fuera de alcance:** archivar categorías y subcategorías (historia 2), el catálogo inicial sugerido (historia 3), el desglose por categoría en el dashboard (historia 4) y la clasificación de presupuesto (feature de presupuestos).
- Coinly 2.0 empieza de cero: las categorías actuales no se migran.
- El criterio 3 resuelve una pregunta abierta del feature: una subcategoría solo se puede mover a una categoría del mismo tipo.
- **Para el spec:**
  - ¿Se permiten nombres repetidos (dos subcategorías "Otros" en categorías distintas, o dos categorías con el mismo nombre)?
  - ¿A qué se atan los presupuestos actuales (categoría o subcategoría) hasta que llegue el feature de presupuestos?

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Organizar categorías de ingreso y gasto en categoría y subcategoría |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Categorías |
| Componente | — |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
