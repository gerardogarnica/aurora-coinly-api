# 0001 — Aplicar las migraciones al arrancar en todos los entornos

**Fecha:** 2026-12-30
**Estado:** Aprobado
**Tickets:** —
**Rama:** `feature/production-readiness` · **PR:** —
**Relacionado:** `docs/reviews/short-term-remediation.md` (punto 6), `.claude/rules/startup-and-migrations.md`

## Contexto

La API aplicaba las migraciones de EF Core al arrancar solo en Development y Staging. En Production había que aplicarlas a mano, y ningún paso de CI ni de Dokploy lo hacía. Un push a `main` despliega la imagen enseguida, así que una versión con migración podía llegar a producción con el esquema anterior y fallar al usar una columna nueva.

Al decidirlo, la situación es esta:

- La primera versión 2.0 en producción la usa una sola persona, con una sola instancia de la API.
- Producción estrena una base de datos PostgreSQL en Dokploy. Los datos de la anterior se migran aparte.
- El historial de migraciones se sustituyó por una única `InitialMigration`, porque ninguna base tiene que conservar el esquema anterior.

## Decisión

La API aplica las migraciones pendientes al arrancar en **todos** los entornos, también en Production, antes de aceptar peticiones. `Database:ApplyMigrationsOnStartup` lo controla: vale `true` si no se configura, y con `false` la API arranca sin migrar.

## Alternativas descartadas

| Alternativa | Por qué se descartó |
|---|---|
| Aplicarlas a mano en producción (`dotnet ef database update`) | Depende de acordarse en cada versión, y un push a `main` despliega sin esperar a nadie |
| Script SQL idempotente revisado en el PR | Se puede revisar antes, pero alguien tiene que ejecutarlo justo antes de cada despliegue. Sigue siendo útil para una migración delicada |
| *Migration bundle* generado en CI y ejecutado antes de arrancar el contenedor | Es la opción más segura con varias instancias, pero añade un paso a CI y otro a Dokploy, con acceso a la base de datos. No compensa con un usuario y una instancia |

## Consecuencias

- **Positivas:**
  - El código y el esquema se despliegan juntos, sin pasos manuales.
  - Todos los entornos arrancan igual, y staging prueba cada migración antes que producción.
  - Una base vacía queda lista con el primer arranque.
- **Negativas / costes:**
  - Una migración que falla impide que la API arranque. Mientras no se corrija, el servicio no está disponible.
  - Un cambio en el modelo sin su migración también impide el arranque: EF lo trata como un error.
  - Volver a la imagen anterior no deshace el esquema.
  - El usuario de la base de datos de la API necesita permisos para cambiar el esquema.
  - La API no responde, ni siquiera en `/alive`, hasta que terminan las migraciones.
- **Qué hay que hacer a partir de ahora:**
  - Antes de fusionar un cambio del modelo, comprobar que tiene migración con `dotnet ef migrations has-pending-model-changes`. Los tests no lo detectan.
  - Hacer una copia de la base de producción antes de fusionar en `main` una versión con migraciones.
  - Para una migración delicada, poner `Database__ApplyMigrationsOnStartup=false`, aplicar el script idempotente a mano y volver a activarlo.
  - Revisar esta decisión si la API pasa a tener varias instancias, si una migración tarda demasiado para un arranque o si Coinly se abre al público.
