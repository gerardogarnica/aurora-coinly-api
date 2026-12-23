# Catálogo sugerido de categorías — Diseño

**Fecha:** 2026-12-22
**Estado:** Implementado
**Tickets:** COI-3
**Rama:** `feature/category-redesign` · **PR:** #12
**Plan:** `docs/features/2026-001-category-redesign/starter-catalog.plan.md`

## 1. Contexto y problema

Tras el rediseño de COI-1, COI-2 y COI-4 (`docs/features/2026-001-category-redesign/category-redesign.design.md`), cada persona crea sus categorías una a una con `POST categories` (`src/Aurora.Coinly.Api/Endpoints/Categories/CreateCategory.cs`). Quien empieza en Coinly 2.0 arranca en blanco y tiene que armar su clasificación completa antes de registrar su primer gasto. El repo no tiene datos de catálogo ni de seed de ningún tipo.

Este spec cubre la historia `docs/features/2026-001-category-redesign/COI-3-starter-catalog.story.md`, del feature `docs/features/2026-001-category-redesign/feature.md`. El contenido parte de una clasificación real de 14 categorías y 67 pares categoría–subcategoría de gasto, generalizada para cualquier persona y completada con categorías de ingreso.

## 2. Objetivo y criterios de éxito

Criterios de aceptación de la historia, tal como se aprobaron:

**COI-3 — Cargar el catálogo sugerido de categorías**

1. **Dado** que no tengo categorías, **cuando** pido cargar el catálogo sugerido, **entonces** tengo las categorías de gasto y de ingreso del catálogo en español, cada una con su icono, su color y sus subcategorías, y puedo registrar un gasto o un ingreso en ellas de inmediato.
2. **Dado** que ya tengo al menos una categoría, activa o archivada, **cuando** pido cargar el catálogo sugerido, **entonces** recibo un 409 y mis categorías no cambian.
3. **Dado** que cargué el catálogo, **cuando** edito, muevo o archivo cualquiera de sus categorías o subcategorías, o creo nuevas junto a ellas, **entonces** funciona igual que con las que creo yo: ninguna está bloqueada.
4. **Dado** que modifiqué el catálogo que cargué, **cuando** otra persona carga el suyo, **entonces** recibe el catálogo original, sin mis cambios; y si más adelante Coinly cambia su catálogo sugerido, mis categorías no cambian.

## 3. Alcance

**Dentro:**
- El contenido del catálogo en español: 14 categorías de gasto con 72 subcategorías y 3 de ingreso con 10, cada categoría con icono y color.
- Un endpoint que copia el catálogo en las categorías de la persona, solo si no tiene ninguna.

**Fuera de alcance:**
- El catálogo en otros idiomas: más adelante, según la historia.
- Ofrecer el catálogo al registrarse: feature de registro de cuentas de Coinly 2.0, que decidirá cómo se pregunta.
- Una consulta de vista previa del catálogo: la pedirá el registro si la necesita.
- Cargar solo una parte del catálogo o volver a cargarlo sobre categorías existentes: no se hará mientras nadie lo pida.

## 4. Supuestos y decisiones

| # | Supuesto o decisión | Motivo |
|---|---|---|
| 1 | El catálogo es el de la sección 6, "Contenido del catálogo": 14 categorías de gasto con 72 subcategorías y 3 de ingreso con 10. | Generaliza la clasificación real: quita lo personal, une duplicados y añade lo que casi cualquier persona necesita. |
| 2 | "Ahorro e inversión" entra como categoría de gasto. El dashboard la suma al gasto del mes. | Está en la clasificación real, y el feature de presupuestos clasificará categorías como fondo de emergencia o planificación futura. |
| 3 | Los iconos son nombres de [Lucide](https://lucide.dev) en kebab-case y cumplen el formato de `Icon`. | El icono es un identificador que elige el front (supuesto 7 del spec de COI-1); Lucide da nombres estables y legibles. |
| 4 | Cada categoría lleva un color hexadecimal `#RRGGBB` distinto, de la paleta de la sección 6. Las notas van vacías. | Distinguir las 17 categorías a simple vista; las notas son de cada persona. |
| 5 | Las subcategorías se crean en el orden del catálogo; las listas las ordenan por nombre. | El orden de creación no se ve; no hace falta guardar uno. |
| 6 | El catálogo es una clase `internal static StarterCategoryCatalog` en `Application/Categories/LoadCatalog/`. | Es contenido de producto, no una regla del negocio, así que no va en Domain. En código, un cambio del catálogo pasa por revisión y no necesita migración. |
| 7 | `LoadCategoryCatalogCommand : ICommand`, sin parámetros ni validator. El handler comprueba con `AnyAsync(x => x.UserId == userContext.UserId)`, construye cada categoría con `Icon.Create`, `Color.Create` y `Category.Create`, y guarda una vez. | Reutiliza el dominio tal cual; un solo `SaveChangesAsync` es atómico. |
| 8 | Tener alguna categoría, activa o archivada, devuelve `CategoryErrors.CatalogRequiresNoCategories` (`Conflict`, 409). | Criterio 2: cargar sobre categorías existentes crearía duplicados por nombre. |
| 9 | Si una entrada del catálogo no pasa `Icon.Create`, `Color.Create` o `Category.Create`, el handler devuelve ese error sin guardar nada. | No debería ocurrir: un test construye el catálogo entero en cada build. |
| 10 | `POST categories/catalog` responde 201 Created sin cuerpo; el cliente vuelve a pedir `GET categories`. | Crea recursos, pero muchos a la vez: no hay un id único que devolver. |
| 11 | Dos peticiones simultáneas de la misma persona podrían cargar el catálogo dos veces; se acepta el riesgo. | No hay índice único que lo impida, y solo afecta a una persona que pulsa dos veces. Ver sección 10. |
| 12 | Sin migración, sin eventos de dominio y sin cambios en el modelo de EF. | Las filas van a `categories` y `subcategories`; `Category.Create` no emite eventos. |
| 13 | Otros idiomas, registro, vista previa, carga parcial y recarga quedan fuera. | Ver alcance. |

## 5. Enfoques considerados

| Enfoque | Ventajas | Inconvenientes |
|---|---|---|
| **A (elegido): catálogo en código y un comando que lo copia** | Sin tabla, migración ni seed. Los cambios pasan por revisión de código y un test valida el catálogo entero en cada build. Las copias son independientes, sin nada que sincronizar. | Cambiar el catálogo exige desplegar. |
| B: catálogo en un JSON embebido que el handler deserializa | El contenido queda separado del código. | Añade lectura, deserialización y errores de formato que solo aparecen al ejecutar, y cambiarlo también exige desplegar. |
| C: tablas de catálogo sembradas por migración | Se podría cambiar sin desplegar código. | Dos tablas, una migración con seed y un mantenimiento que nadie necesita: no hay quien administre el catálogo. |

Se eligió A: es lo mínimo que cumple los cuatro criterios, y el catálogo cambiará rara vez y siempre de la mano de un desarrollador.

## 6. Diseño

### Domain

- `CategoryErrors.CatalogRequiresNoCategories = BaseError.Conflict("Category.CatalogRequiresNoCategories", "The starter catalog can only be loaded when you have no categories.")`.
- Nada más cambia: se reutilizan `Category.Create`, `Icon.Create` y `Color.Create`.

### Application

Carpeta `Categories/LoadCatalog/`:

- **`LoadCategoryCatalogCommand`:** `public sealed record LoadCategoryCatalogCommand : ICommand`, sin parámetros y sin validator.
- **`StarterCategoryCatalog`** (`internal static`):
  - `internal sealed record CatalogCategory(string Name, TransactionType Type, string Icon, string Color, IReadOnlyCollection<string> Subcategories)`;
  - `internal static IReadOnlyCollection<CatalogCategory> Categories`, con las 17 entradas de "Contenido del catálogo", en ese orden.
- **`LoadCategoryCatalogHandler`** (`internal sealed`, `ICommandHandler<LoadCategoryCatalogCommand>`, con `ICoinlyDbContext`, `IUserContext` e `IDateTimeService`):
  1. `AnyAsync(x => x.UserId == userContext.UserId)`; si es `true`, devuelve `CatalogRequiresNoCategories`. No filtra por estado, así que cuenta las archivadas.
  2. Toma un único `utcNow = dateTimeService.UtcNow`. Por cada entrada llama a `Icon.Create`, `Color.Create` y `Category.Create(userContext.UserId, name, type, icon, color, notes: null, subcategories, utcNow)`. Ante el primer fallo devuelve su error sin guardar nada.
  3. `dbContext.Categories.AddRange(categories)` y un `SaveChangesAsync`.

#### Contenido del catálogo

| Tipo | Categoría | Icono | Color | Subcategorías |
|---|---|---|---|---|
| Gasto | Vivienda | `house` | `#6366F1` | Arriendo, Hipoteca, Alícuota, Mantenimiento y reparaciones, Jardín y limpieza, Seguro de vivienda, Impuestos y tasas |
| Gasto | Servicios básicos | `plug` | `#F59E0B` | Luz, Agua, Gas, Internet, Telefonía |
| Gasto | Víveres | `shopping-cart` | `#22C55E` | Supermercado, Tiendas, Panadería y pastelería, Otros alimentos |
| Gasto | Restaurantes y delivery | `utensils` | `#F97316` | Restaurantes y cafés, Comida rápida, Delivery |
| Gasto | Transporte y vehículos | `car` | `#3B82F6` | Combustible, Mantenimiento y reparaciones, Parqueo y peajes, Tasas, Seguro de vehículo, Taxis y apps, Transporte público, Multas |
| Gasto | Salud | `heart-pulse` | `#EF4444` | Seguro médico, Consultas y exámenes, Medicinas, Suplementos, Gimnasio |
| Gasto | Educación | `graduation-cap` | `#0EA5E9` | Colegiaturas y matrículas, Cursos y libros, Útiles escolares |
| Gasto | Compras y hogar | `shopping-bag` | `#EC4899` | Ropa y calzado, Accesorios, Joyería, Cuidado personal, Artículos para el hogar, Herramientas, Mascotas, Papelería |
| Gasto | Ocio y viajes | `plane` | `#14B8A6` | Viajes, Cine y teatro, Deportes, Paseos |
| Gasto | Suscripciones y tecnología | `smartphone` | `#8B5CF6` | Streaming, Software, Electrónicos |
| Gasto | Finanzas e impuestos | `landmark` | `#64748B` | Comisiones bancarias, Intereses, Préstamos, Impuestos, Seguridad social, Seguro de vida, Seguros de tarjetas, Trámites |
| Gasto | Trabajo y negocio | `briefcase` | `#A16207` | Herramientas y software, Equipos de trabajo, Servicios profesionales, Comisiones |
| Gasto | Ahorro e inversión | `piggy-bank` | `#10B981` | Ahorro, Fondo de emergencia, Inversiones, Bienes raíces |
| Gasto | Otros | `ellipsis` | `#78716C` | Regalos, Celebraciones, Donaciones, Colaboraciones, Loterías y apuestas, Gastos menores |
| Ingreso | Trabajo | `wallet` | `#16A34A` | Sueldo, Bonos y comisiones, Trabajo independiente |
| Ingreso | Inversiones | `trending-up` | `#0D9488` | Intereses, Dividendos y rendimientos, Arriendos cobrados |
| Ingreso | Otros ingresos | `circle-plus` | `#84CC16` | Regalos recibidos, Reembolsos, Ventas, Varios |

Cambios frente a la clasificación real:

- **Quitado:** "Cadena familiar (ahorro rotativo)", por personal; "Agua embotellada", "Hosting y dominios" y "Apoyo familiar".
- **Unido:** "Préstamos: vehículo" y "Préstamos: avance de efectivo diferido" en "Préstamos"; "Ropa y accesorios" en "Ropa y calzado"; "Hogar y tecnología" en "Artículos para el hogar"; "Aportes comunitarios" en "Donaciones".
- **Categorías renombradas:** "Alimentación" → "Víveres"; "Transporte" → "Transporte y vehículos"; "Compras personales y hogar" → "Compras y hogar"; "Negocio / Trabajo" → "Trabajo y negocio".
- **Subcategorías renombradas:** "Terreno (activo)" → "Bienes raíces"; "Contador (declaraciones IVA)" → "Servicios profesionales"; "Comisión por cobro del sueldo" → "Comisiones"; "Herramientas de desarrollo" → "Herramientas y software"; "Celebraciones familiares" → "Celebraciones"; "Taxis / apps" → "Taxis y apps"; "Mantenimiento vehículo" y "Reparaciones vehículo" → "Mantenimiento y reparaciones"; "Seguros y servicios de tarjetas" → "Seguros de tarjetas"; "Ahorro vivienda" → "Ahorro"; "Fondo de inversión" → "Inversiones"; "Internet y TV" → "Internet"; "Celular" → "Telefonía"; "Supermercado y mercado" → "Supermercado"; "Tiendas de barrio" → "Tiendas"; "Matrícula y revisión" → "Tasas"; "Cine, teatro y shows" → "Cine y teatro"; "Salidas y paseos" → "Paseos"; "Streaming y contenido" → "Streaming"; "Equipos" → "Electrónicos"; "Rifas y colaboraciones" → "Colaboraciones".
- **Movido:** "Impuestos vivienda" de Finanzas e impuestos a Vivienda, como "Impuestos y tasas"; "Facturación" queda dentro de "Herramientas y software".
- **Añadido:** Arriendo, Hipoteca, Seguro de vivienda, Delivery, Transporte público, Seguro de vehículo, Gimnasio, Colegiaturas y matrículas, Útiles escolares, Accesorios, Joyería, Herramientas, Mascotas, Papelería, Fondo de emergencia y Loterías y apuestas, más las tres categorías de ingreso.

### Infrastructure

Sin cambios: ni tabla, ni configuración, ni migración.

### API

`Endpoints/Categories/LoadCategoryCatalog.cs` (`public sealed`, `IBaseEndpoint`):

- `MapPost("categories/catalog", ...)`, con `ICommandHandler<LoadCategoryCatalogCommand>`.
- `result.Match(() => Results.Created(string.Empty, null), ApiResponses.Problem)`.
- `.RequireAuthorization()`, `.WithName("LoadCategoryCatalog")`, `.WithTags(EndpointTags.Categories)`, `.Produces(StatusCodes.Status201Created)`, `.Produces<ProblemDetails>(StatusCodes.Status409Conflict)` y `.Produces<ProblemDetails>(StatusCodes.Status500InternalServerError)`, como el resto de endpoints de `Categories`.

### Cómo se cumple cada criterio

| Criterio | Dónde |
|---|---|
| COI-3.1 | `LoadCategoryCatalogHandler` crea las 17 categorías con icono, color y subcategorías activas; `CreateExpenseTransaction` y `CreateIncomeTransaction` las aceptan como cualquier otra. |
| COI-3.2 | `AnyAsync` sin filtro de estado → `CatalogRequiresNoCategories` (409), antes de crear nada. |
| COI-3.3 | Las categorías se crean con `Category.Create` y no llevan ninguna marca de catálogo: editar, mover, archivar y crear funcionan igual. |
| COI-3.4 | Cada carga construye entidades nuevas a partir de `StarterCategoryCatalog`, que es inmutable y no guarda referencia a lo cargado; cambiar el catálogo en código no toca filas existentes. |

## 7. Errores y códigos HTTP

| Caso | Error | HTTP |
|---|---|---|
| Catálogo cargado | — | 201 Created, sin cuerpo |
| La persona ya tiene alguna categoría, activa o archivada | `Category.CatalogRequiresNoCategories` | 409 |
| Una entrada del catálogo no pasa `Icon.Create`, `Color.Create` o `Category.Create` | El error de ese método | 400 (no debería ocurrir: el test del catálogo lo impide) |
| Sin token o token caducado | — | 401 |

## 8. Datos y migraciones

Sin cambios de esquema: `has-pending-model-changes` sigue sin cambios. La carga inserta 17 filas en `coinly.categories` y 82 en `coinly.subcategories` en la transacción del único `SaveChangesAsync`.

## 9. Tests

- **Domain:** sin tests nuevos. Las categorías del catálogo son `Category` normales y `CategoryTests` ya cubre editar, mover y archivar (criterio 3).
- **Application, `Categories/LoadCatalog/StarterCategoryCatalogTests`:**
  - cada entrada se construye sin errores con `Icon.Create`, `Color.Create` y `Category.Create`;
  - hay 14 categorías de gasto con 72 subcategorías y 3 de ingreso con 10;
  - los nombres de categoría no se repiten dentro de un mismo tipo, sin distinguir mayúsculas;
  - los 17 colores son distintos.
- **Application, `Categories/LoadCatalog/LoadCategoryCatalogHandlerTests`:**
  - `Should_AddEveryCatalogCategory_When_UserHasNoCategories`: captura el `AddRange` y comprueba 17 categorías del usuario con el nombre, tipo, icono, color y subcategorías del catálogo, ninguna archivada, y una llamada a `SaveChangesAsync` (criterio 1);
  - `Should_ReturnCatalogRequiresNoCategoriesError_When_UserHasActiveCategory` y `Should_ReturnCatalogRequiresNoCategoriesError_When_UserHasOnlyArchivedCategories`, sin `AddRange` ni `SaveChangesAsync` (criterio 2);
  - `Should_LoadCatalog_When_OnlyOtherUsersHaveCategories`: el filtro por `UserId`;
  - `Should_LoadOriginalCatalog_When_AnotherUserChangedTheirs`: carga para A, renombra y archiva una de sus categorías, carga para B y comprueba que B recibe los nombres originales y entidades distintas (criterio 4).
- **Arquitectura:** `LoadCategoryCatalogCommand` (`sealed`, sufijo `Command`), `LoadCategoryCatalogHandler` (`sealed`, `internal`, nombre del caso de uso) y `LoadCategoryCatalog` (`public sealed`).
- **Verificación manual** (`src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`, con un usuario sin categorías y el token de `auth/login`):
  1. `POST categories/catalog` → 201. `GET categories?type=Expense` → 14 categorías y `GET categories?type=Income` → 3, con sus subcategorías.
  2. Registrar un gasto en "Combustible" → 201 (criterio 1).
  3. Repetir `POST categories/catalog` → 409; `GET categories` no cambia (criterio 2).
  4. Renombrar "Otros", mover "Delivery" a "Víveres" y archivar "Educación" → 202 en los tres (criterio 3).
  5. Con un segundo usuario, `POST categories/catalog` → 201 y el catálogo original, sin los cambios del paso 4 (criterio 4).
  6. Archivar todas las categorías del primer usuario y repetir `POST categories/catalog` → 409 (criterio 2, con archivadas).

## 10. Riesgos y preguntas abiertas

- **Carga duplicada por concurrencia:** dos `POST categories/catalog` simultáneos de la misma persona pasan los dos la comprobación y cargan el catálogo dos veces, porque no hay índice único en `(user_id, type, name)`. Se acepta: afecta solo a esa persona, y lo arregla archivando el duplicado. Un índice único resolvería también la carrera de `NameAlreadyExists`, pero cambia el esquema y queda fuera.
- **Dependencia:** necesita el modelo de categorías de COI-1. Se implementa en la misma rama, `feature/category-redesign`, y llega a `staging` en el mismo PR.
- **Iconos:** si el front no usa Lucide, cambiar los nombres de icono del catálogo es un cambio de código sin migración, pero las categorías ya cargadas conservan los nombres viejos.
