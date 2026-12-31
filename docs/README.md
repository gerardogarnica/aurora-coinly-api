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
- ADRs:
  - [0001 — Aplicar las migraciones al arrancar en todos los entornos](architecture/adr/0001-apply-migrations-on-startup.md) (Aprobado)

### Features

Una fila por carpeta de feature. Sus historias, spec y plan están dentro de la carpeta y `feature.md` lista las historias.

| Nº | Tema | Estado | Milestone | Tickets | Feature |
|---|---|---|---|---|---|
| 2026-001 | Reingeniería de categorías (Coinly 2.0) | Implementado | Reingeniería de Categorías | COI-1, COI-2, COI-3, COI-4 | [feature.md](features/2026-001-category-redesign/feature.md) |
| 2026-002 | Reingeniería de métodos de pago (Coinly 2.0) | Implementado | Reingeniería de Métodos de Pago | COI-5, COI-6, COI-7, COI-8 | [feature.md](features/2026-002-payment-method-redesign/feature.md) |
| 2026-003 | Reingeniería de wallets (Coinly 2.0) | Implementado | Reingeniería de Wallets | COI-9, COI-10, COI-11, COI-12 | [feature.md](features/2026-003-wallet-redesign/feature.md) |
| 2026-004 | Reingeniería de transacciones (Coinly 2.0) | Implementado | Reingeniería de Transacciones | COI-13, COI-14, COI-15, COI-16, COI-17, COI-18 | [feature.md](features/2026-004-transaction-redesign/feature.md) |
| 2026-005 | Reingeniería de presupuestos (Coinly 2.0) | Implementado | Reingeniería de Presupuestos | COI-19, COI-20, COI-21, COI-22, COI-23, COI-24 | [feature.md](features/2026-005-budget-redesign/feature.md) |
| 2026-006 | Reingeniería del dashboard (Coinly 2.0) | Implementado | Reingeniería del Dashboard | COI-25, COI-26, COI-27 | [feature.md](features/2026-006-dashboard-redesign/feature.md) |

### Cambios sin feature

Una fila por carpeta de `changes/`.

| Fecha | Tema | Estado | Tickets | Carpeta |
|---|---|---|---|---|
| 2026-12-30 | Operaciones simultáneas en wallets y transacciones | Implementado | — | [2026-12-30-wallet-concurrency](changes/2026-12-30-wallet-concurrency/design.md) |

### Revisiones
- [Remediación a corto plazo](reviews/short-term-remediation.md): 14 problemas encontrados al adaptar los agents y las rules, priorizados
