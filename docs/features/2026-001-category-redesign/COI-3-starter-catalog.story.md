# Cargar el catálogo sugerido de categorías — Historia

**Fecha:** 2026-12-21
**Estado:** Implementado
**Tickets:** COI-3
**Feature:** `docs/features/2026-001-category-redesign/feature.md`
**Spec:** `docs/features/2026-001-category-redesign/starter-catalog.design.md`

## Historia

**Como** persona que empieza a llevar sus finanzas en Coinly, **quiero** cargar un catálogo de categorías y subcategorías sugeridas, **para** empezar a registrar mis ingresos y gastos de inmediato, sin armar mi clasificación desde cero.

## Criterios de aceptación

1. **Dado** que no tengo categorías, **cuando** pido cargar el catálogo sugerido, **entonces** tengo las categorías de gasto y de ingreso del catálogo en español, cada una con su icono, su color y sus subcategorías, y puedo registrar un gasto o un ingreso en ellas de inmediato.
2. **Dado** que ya tengo al menos una categoría, activa o archivada, **cuando** pido cargar el catálogo sugerido, **entonces** recibo un 409 y mis categorías no cambian.
3. **Dado** que cargué el catálogo, **cuando** edito, muevo o archivo cualquiera de sus categorías o subcategorías, o creo nuevas junto a ellas, **entonces** funciona igual que con las que creo yo: ninguna está bloqueada.
4. **Dado** que modifiqué el catálogo que cargué, **cuando** otra persona carga el suyo, **entonces** recibe el catálogo original, sin mis cambios; y si más adelante Coinly cambia su catálogo sugerido, mis categorías no cambian.

## Notas

- **Contenido del catálogo:** la lista exacta se define en el spec. Parte de una clasificación real de 14 categorías y 66 subcategorías de gasto, generalizada para cualquier persona: sin subcategorías personales (un préstamo o un fondo con nombre propio, una cadena familiar). Hay que añadir las categorías de ingreso.
- **Registro:** cuando se abra el registro de cuentas nuevas (otro feature de Coinly 2.0), este ofrecerá cargar el catálogo y decidirá cómo se pregunta. Esta historia no depende del registro.
- **Fuera de alcance:** el catálogo en otros idiomas (más adelante).
- **Depende de** `docs/features/2026-001-category-redesign/COI-1-category-hierarchy.story.md`.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Cargar el catálogo sugerido de categorías y subcategorías |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería de Categorías |
| Componente | — |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
