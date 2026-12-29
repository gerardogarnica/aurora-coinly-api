# Clasificar mis subcategorías de gasto por tipo de presupuesto — Historia

**Fecha:** 2026-12-28
**Estado:** Implementado
**Tickets:** COI-19
**Feature:** `docs/features/2026-005-budget-redesign/feature.md`
**Spec:** `docs/features/2026-005-budget-redesign/budget-redesign.design.md`

## Historia

**Como** persona que quiere planificar su dinero, **quiero** indicar si cada subcategoría de gasto es fija, variable u ocasional, **para** presupuestarla según cómo llega ese gasto, sin tratar igual el internet, el supermercado y un viaje.

## Criterios de aceptación

1. **Dado** que creo la categoría de gasto "Vehículo", **cuando** añado las subcategorías "Combustible" como variable y "Matrícula" como ocasional, al crearla o después, **entonces** veo cada una con su tipo. Si a una le falta el tipo o no es fijo, variable u ocasional, recibo un 400 y no se crea nada.
2. **Dado** que "Mantenimiento" es variable, **cuando** la cambio a ocasional, **entonces** la veo como ocasional, y su nombre, su categoría y sus transacciones no cambian. Si está archivada, o lo está su categoría, recibo un 400.
3. **Dado** que tengo una categoría de ingreso, **cuando** creo o edito una de sus subcategorías, **entonces** no lleva tipo de presupuesto; si indico uno, recibo un 400.
4. **Dado** que no tengo categorías, **cuando** cargo el catálogo sugerido, **entonces** cada subcategoría de gasto ya trae un tipo, que puedo cambiar como el de cualquier otra, y las de ingreso no traen ninguno.
5. **Dado** que otra persona tiene sus propias subcategorías, **cuando** intento cambiar el tipo de una de ellas, **entonces** recibo un 404, igual que si no existiera.

## Notas

- **El tipo es obligatorio en las subcategorías de gasto.** Así ningún gasto queda fuera del plan sin que la persona lo note, y Coinly no adivina uno por ella. Se descartó permitir subcategorías "sin clasificar".
- **Mover o archivar no cambia el tipo:** una subcategoría lo conserva al pasar a otra categoría y al reactivarse.
- **Fuera de alcance:**
  - los montos, la meta anual y la fecha de fin (historias 2 y 4), y con ellos qué pasa con un presupuesto si cambia el tipo de su subcategoría;
  - los presupuestos actuales, que siguen siendo por categoría hasta la historia 2;
  - el ahorro, que se planifica por wallet (historia 5).
- **Para el spec:** el tipo sugerido para cada subcategoría del catálogo.
- **Dependencias:** ninguna. Las historias 2, 4 y 6 dependen de esta.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Clasificar las subcategorías de gasto como fijas, variables u ocasionales |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Presupuestos |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
