# Archivar categorías y subcategorías sin perder el historial — Historia

**Fecha:** 2026-12-21
**Estado:** Implementado
**Tickets:** COI-2
**Feature:** `docs/features/2026-001-category-redesign/feature.md`
**Spec:** `docs/features/2026-001-category-redesign/category-redesign.design.md`

## Historia

**Como** persona que lleva sus finanzas en Coinly, **quiero** archivar las categorías y subcategorías que ya no uso, **para** mantener mi lista limpia sin perder el historial de lo que registré con ellas.

## Criterios de aceptación

1. **Dado** que tengo "Transporte" con "Combustible" y "Peajes", **cuando** archivo "Transporte", **entonces** la categoría y sus dos subcategorías dejan de aparecer entre mis categorías activas y las veo si pido también las archivadas; si archivo solo "Peajes", "Transporte" y "Combustible" siguen activas.
2. **Dado** que "Peajes" está archivada, **cuando** registro un gasto en ella, **entonces** recibo un 400; lo mismo si creo o muevo una subcategoría dentro de una categoría archivada.
3. **Dado** que tengo gastos registrados en "Peajes", **cuando** la archivo, **entonces** esos gastos siguen mostrando "Transporte › Peajes" y siguen contando en mis resúmenes y en el dashboard.
4. **Dado** que archivé "Transporte" con sus subcategorías, **cuando** la reactivo, **entonces** vuelven a estar activas ella y las subcategorías que se archivaron con ella; una subcategoría que había archivado antes por separado sigue archivada, y reactivar una subcategoría dentro de una categoría archivada devuelve un 400.
5. **Dado** que otra persona tiene sus propias categorías, **cuando** intento archivar o reactivar una de ellas o de sus subcategorías, **entonces** recibo un 404, igual que si no existiera.

## Notas

- Reactivar entra en esta historia (criterio 4): es deshacer la misma acción, y sin él un archivado por error no tendría vuelta atrás. Resuelve la pregunta abierta del feature sobre reactivar.
- Archivar reemplaza a eliminar: no hay eliminación definitiva de categorías ni subcategorías, para que ninguna transacción pierda su historial.
- **Depende de** `docs/features/2026-001-category-redesign/COI-1-category-hierarchy.story.md`.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Archivar y reactivar categorías y subcategorías conservando el historial |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería de Categorías |
| Componente | — |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
