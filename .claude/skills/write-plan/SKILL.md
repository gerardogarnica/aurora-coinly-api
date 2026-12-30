---
name: write-plan
description: Escribe el plan de implementación de un spec aprobado. Lo divide en tareas commiteables con TDD, código completo, comandos de verificación y la skill del repo que implementa cada tarea, y lo guarda junto al spec (<tema>.plan.md en la carpeta del feature, o plan.md en la del cambio) con la plantilla del repo. Úsala cuando el usuario pida el plan de un spec, o al terminar la skill spec.
argument-hint: <ruta del spec, p. ej. docs/features/2026-001-savings-goals/goal-progress.design.md>
---

# Escribir un plan de implementación

Spec: **$ARGUMENTS**

Habla con el usuario en español. Sigue `.claude/rules/documentation.md` (estructura, encabezado, estados, idioma). El plan lo ejecutará la skill `execute-plan`, posiblemente en otra sesión y sin el contexto de esta: todo lo que necesite tiene que estar escrito en el plan.

**No escribas código de producción** mientras uses esta skill: el código va dentro del plan, no en `src/`.

<!-- Inspirado en el método de superpowers (MIT, Jesse Vincent). Texto propio. -->

## 1. Entrada

- Lee el spec completo. Si su encabezado no dice `**Estado:** Aprobado`, para y dilo: el plan se escribe sobre un diseño aprobado.
- Si no se indicó ruta, busca en `docs/features/*/*.design.md` y `docs/changes/*/design.md` el spec aprobado más reciente sin `**Plan:**` y confírmalo con el usuario.

## 2. Contexto

- Lee las rules de `.claude/rules/` de las áreas afectadas y las skills que se usarán al implementar: `domain-entity`, `create-feature` y `unit-testing` (con sus referencias). Los nombres de ficheros, tipos, tests y carpetas del plan tienen que ser los que esas skills esperan.
- Lee el código que se va a tocar: firmas, builders de test existentes (`test/Aurora.Coinly.Domain.UnitTests/{Aggregate}/*Data.cs`), `BaseTest`.

## 3. Mapa de ficheros

Antes de dividir en tareas, decide qué ficheros se crean y cuáles se modifican, con la responsabilidad de cada uno, y escríbelo en la sección `## Mapa de ficheros` del plan (quien lo ejecute empieza sin contexto y lo necesita). Un fichero, una responsabilidad; si uno ya existente crece demasiado, dilo en el plan en vez de repartirlo por tu cuenta.

## 4. Tareas

Crea el plan a partir de `docs/templates/plan.md`, en la misma carpeta que el spec: `<tema>.plan.md` con el mismo `<tema>` que `<tema>.design.md` en una carpeta de feature, o `plan.md` en una de `docs/changes/`. Usa `**Estado:** Borrador`.

- **Una tarea es una unidad commiteable**: p. ej. un método de dominio y sus tests, un handler con su validator, un endpoint, una configuración de EF y su migración, una actualización de docs. Orden habitual: dominio → application → infraestructura → API → docs.
- Cada tarea lleva:
  - **Skill:** `domain-entity`, `create-feature`, `unit-testing` o `—`.
  - **Ficheros:** rutas exactas a crear, modificar y testear.
  - Pasos de 2 a 5 minutos, en orden de TDD:
    1. el test que falla, con su **código completo**;
    2. el comando para verlo fallar y el fallo esperado: `dotnet build "Aurora Coinly.slnx"` y después `dotnet test test/Aurora.Coinly.Domain.UnitTests --no-build --filter-class "Aurora.Coinly.Domain.UnitTests.{Aggregate}.{Entity}Tests"`; si es un error de compilación, el stub que hace falta para ver fallar la assertion;
    3. la implementación, con su **código completo**;
    4. el comando para verlo pasar;
    5. `Commit` con el mensaje exacto (en inglés, imperativo) y los ficheros a añadir.
- Nada de "añadir validación", "manejar errores" o "similar a la tarea 3": escribe el código. Si una tarea repite un patrón, repite el código.
- Solo el dominio tiene tests unitarios. Lo que no tiene proyecto de tests (handlers, validators, endpoints, configuraciones de EF, `Program.cs`) lleva:
  - `dotnet build "Aurora Coinly.slnx"` y el proyecto `Aurora.Coinly.ArchitectureTests` (`dotnet test test/Aurora.Coinly.ArchitectureTests --no-build`), que comprueba nombres, `sealed` y visibilidad de cada tipo nuevo;
  - pasos de verificación manual exactos: petición HTTP (Swagger o `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`) con el token de `auth/login`, resultado esperado y, si aplica, la consulta SQL sobre el esquema `coinly`.
- Si el plan añade o cambia un evento de dominio, la verificación manual incluye esperar al `ProcessOutboxJob` (`Outbox:IntervalInSeconds`) y comprobar `coinly.outbox_messages` (`is_processed`, `attempts`, `error`).
- La sección "Verificación final" de la plantilla se completa con lo que aplique al plan.

## 5. Autorrevisión

Revisa el fichero y corrige sin preguntar:

1. **Cobertura:** cada criterio de éxito (sección 2 del spec) y cada elemento del diseño (secciones 6–9) tiene al menos una tarea. Lista los que no y añade tareas.
2. **Marcadores:** ningún "TBD", "TODO", "etc." ni paso sin código o sin comando.
3. **Consistencia:** los nombres de tipos, métodos, errores y ficheros coinciden entre tareas y con el spec.
4. **Skills:** todas las tareas tienen su línea `**Skill:**` y respetan las convenciones de esa skill.
5. **Tamaño:** ninguna tarea mezcla capas que convenga commitear por separado.

## 6. Cierre

- Enlaza el plan desde el encabezado del spec (`**Plan:**`). `docs/README.md` no cambia: la fila del feature o del cambio ya existe (si es de `changes/` y falta, créala).
- Pide al usuario que lo revise. Si pide cambios, aplícalos y repite el paso 5.
- Con su aprobación, cambia el encabezado a `**Estado:** Aprobado`. **Aprobar el plan autoriza un commit por tarea durante su ejecución**; nunca push ni PR sin que el usuario lo pida.
- No hagas commit del plan salvo que el usuario lo pida.
- Siguiente paso, **solo a petición del usuario**: no invoques `execute-plan` por tu cuenta, porque escribe código y hace commits. Tras la aprobación, dile que la lance escribiendo `/execute-plan <ruta del plan>`, aquí o en una sesión nueva (la skill no se puede invocar de otra forma). Si el plan es largo, recomienda la sesión nueva, que empieza con el contexto limpio.
