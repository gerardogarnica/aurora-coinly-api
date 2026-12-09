# Documentación de Aurora Coinly

Las convenciones completas (nombres, encabezado, estados, idioma) están en `.claude/rules/documentation.md`. Las plantillas están en `templates/`.

## Estructura

| Carpeta | Contenido |
|---|---|
| `product/` | Requisitos de producto |
| `architecture/` | Referencias de arquitectura y ADRs (`adr/NNNN-<tema>.md`) |
| `features/YYYY-###-<tema>/` | Una carpeta por feature con toda su cadena: `feature.md`, `COI-NN-<tema>.story.md`, `<tema>.design.md`, `<tema>.plan.md` |
| `changes/YYYY-MM-DD-<tema>/` | Una carpeta por trabajo sin feature (historia suelta, cambio técnico, punto de una revisión): `story.md`, `design.md`, `plan.md` |
| `reviews/` | Revisiones, análisis de gaps y planes de remediación |
| `templates/` | Plantillas de feature, historia, spec, plan y ADR |

Los documentos nuevos se escriben en español; código, rutas e identificadores van en inglés.

La cadena es `feature → historia → spec → plan`. Cada eslabón es opcional según el tamaño: un bug o un cambio acotado no necesita feature, y una historia acotada no necesita spec.

## Índice

### Producto
- —

### Arquitectura
- [.NET Clean Architecture — plantilla de arranque](architecture/clean-architecture-template.md)
- ADRs: —

### Features

Una fila por carpeta de feature. Sus historias, spec y plan están dentro de la carpeta y `feature.md` lista las historias.

| Nº | Tema | Estado | Milestone | Tickets | Feature |
|---|---|---|---|---|---|

### Cambios sin feature

Una fila por carpeta de `changes/`.

| Fecha | Tema | Estado | Tickets | Carpeta |
|---|---|---|---|---|

### Revisiones
- [Remediación a corto plazo](reviews/short-term-remediation.md): 14 problemas encontrados al adaptar los agents y las rules, priorizados
