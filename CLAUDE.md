# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Contexto del proyecto

Sistema de gestión para los **Bomberos Voluntarios de Chivilcoy**, desarrollado como práctica
profesionalizante por estudiantes de la **E.E.S.T. N°1 "Mariano Moreno" de Chivilcoy**. Gestiona
salidas/emergencias, personal (bomberos, comisión directiva, cobradores), socios y pagos, vehículos
(flota y afectados), licencias, sanciones y equipos.

Es un proyecto de aprendizaje que evolucionó de forma dispar a lo largo de los años con distintos
estudiantes. Vas a encontrar inconsistencias: CSS repetido, lógica de negocio metida directo en
archivos `.razor` en unos lugares y en servicios en otros. El objetivo es **homogeneizar y
estandarizar** todos los módulos con el patrón de la sección "Patrón de un módulo", siguiendo el
plan de [`docs/refactor-por-modulos.md`](docs/refactor-por-modulos.md). Al tocar código, mové la
lógica de negocio a servicios y reutilizá componentes y estilos existentes en lugar de duplicar.
Ante una decisión de arquitectura no obvia, consultá antes de propagar un patrón.

**El código y la UI están en español** (identificadores, comentarios, dominio). Escribí el código
nuevo, los comentarios y los términos de dominio en español para mantener la coherencia.

### Convenciones de código

- **PascalCase siempre**, que es la convención de C#: clases, propiedades y también **tablas y
  columnas** de la base (`BomberoEstado`, no `Bombero_Estado`). Lo que tiene su propia convención
  (CSS, por ejemplo) usa la suya.
- **El código viejo no es un estándar.** Si un nombre o un patrón existente está mal, se corrige
  al tocarlo en lugar de copiarlo.
- **Sin patrón repositorio.** El repositorio es el `DbContext`.

### Patrón de un módulo

Es el destino de todos los módulos. La meta es migrar a .NET 10 con Blazor Web App (probablemente
solo WebAssembly) y exponer cada servicio como Minimal API, así que un servicio no puede depender
de nada de la interfaz ni entregarle entidades de EF.

- **Servicio separado de la pantalla.** Las reglas viven en el servicio. El `.razor` muestra,
  junta lo que se tipea y llama: sin `IDbContextFactory`, sin consultas de EF y sin reglas de
  negocio en `@code`.
- **Dónde va cada cosa.** La interfaz del servicio y sus DTO, en `FireForce.Shared`. La
  implementación, en `FireForce.Core/Services/<Módulo>`. En `FireForce.Client/Services` queda
  solo `UsuarioActual`, la implementación de `IUsuarioActual` que lee la sesión de Blazor.
- **DTO de entrada y de salida.** El servicio recibe y devuelve DTO, nunca entidades. Tampoco
  recibe entidades de otro servicio: entre servicios se pasan ids o DTO.
  - **Nombres:** `DatosDe<Entidad>` para lo que carga un formulario (el mismo DTO sirve para el
    alta y la edición; el id va como parámetro aparte), `<Entidad>ParaLista` para una fila de una
    lista, `<Entidad>Detalle` para la lectura completa de una, `<Entidad>ParaSelector` para un
    `Select`, y `<Entidad>Para<Uso>` cuando un formulario necesita algo propio
    (`BomberoParaAscenso`).
  - **Enums:** toda propiedad enum de un DTO de entrada lleva `[EnumDataType(typeof(...))]`,
    además de `[Required]` si es obligatoria: `[Required]` solo pide que haya un valor y deja
    pasar números que no son del enum.
  - **Texto de un enum:** el DTO de salida trae una propiedad calculada
    (`CategoriaParaMostrar => Categoria.GetDisplayName()`), así la pantalla no arma un ViewModel.
  - **Lecturas:** una lista devuelve la lista, sin `Resultado`. Una lectura por id devuelve
    `Resultado<T>`, con `NoEncontrado` si no existe.
  - **Consultas sobre un record:** un `OrderBy`, `Where` o `Select` encadenado después de
    proyectar a un `record` posicional (`new XParaLista(...)`) no se traduce a SQL y falla recién
    al ejecutar: ordená y filtrá antes de proyectar, o proyectá con inicializador de
    propiedades. La compilación no lo detecta, así que cada consulta nueva se prueba una vez.
- **Un contexto por operación.** El servicio inyecta `IDbContextFactory<BomberosDbContext>` y
  crea el contexto en cada método (`await using var context = await
  _fabrica.CreateDbContextAsync()`). En Blazor Server el contexto scoped se comparte entre todos
  los componentes del circuito y dos cargas simultáneas terminan en "A second operation was
  started on this context instance". Consecuencia: ninguna transacción cruza servicios.
- **Validación doble** en formularios, en el frontend y en el backend:
  - **Frontend:** las validaciones de Ant Design (`<Form Model="..." ValidateOnChange>`), que
    leen las Data Annotations del DTO y marcan cada campo. El formulario envía por `OnFinish`.
  - **Backend:** el servicio valida primero el DTO con sus **Data Annotations**
    (`Validator.TryValidateObject`) y **después** aplica las reglas de negocio, que son las que
    necesitan mirar la base o el resto del dominio (un documento que no se repite, un bombero en
    actividad que no puede integrar la comisión). Nunca confía en que la pantalla ya validó.
  - El formulario y el servicio comparten el mismo DTO, así las reglas de formato se escriben
    una sola vez.
  - **El `Form` de Ant Design no ejecuta `IValidatableObject`:** solo valida las Data
    Annotations de cada campo. Una regla entre dos campos ("hasta" no anterior a "desde", el
    móvil obligatorio si el incidente es de un móvil) va en el `Validate` del DTO, con el nombre
    del campo en `MemberNames`: la frena el servicio y `ErroresDelServicio` la marca en el campo.
- **Errores como resultado, no como excepción.** Una operación devuelve un `Resultado` basado en
  RFC 9457 (Problem Details), con extensiones propias. Un error corta la operación y viaja como
  Problem Details. Una advertencia no corta: va en una lista dentro del resultado exitoso, con
  código y mensaje. Los tipos están en `FireForce.Shared/Resultados`:
  - `Resultado` (sin valor) o `Resultado<T>` (con `Valor`) es lo que devuelve el método. Se
    arma con `Resultado.Ok()`, `Resultado.Ok(advertencias)`, `Resultado.ConValor(dto)` o
    devolviendo directamente un `Problema`. Los dos tipos no se convierten entre sí, así un valor
    no se pierde sin aviso; lo que tienen en común está en `IResultado`.
  - `Problema` es el error, creado por categoría: `Validacion` (400), `SinPermiso` (403),
    `NoEncontrado` (404), `Conflicto` (409, por ejemplo un valor repetido) y `ReglaDeNegocio`
    (422). Lleva un `Codigo` estable con la forma `modulo.motivo` (`partes-vehiculo.nombre-repetido`)
    y, si corresponde, el campo del DTO que la pantalla tiene que marcar. Los códigos del módulo
    son constantes de una clase `CodigosDe<Módulo>` en `FireForce.Shared`, junto a sus DTO, así
    el servicio y la pantalla no repiten el texto.
  - `Advertencia(Codigo, Mensaje)` va en `Resultado.Advertencias`.
  - Para la validación del DTO: `ValidationHelper.ProblemaDeValidacion(dto)`
    (`FireForce.Shared/Validacion`) devuelve el `Problema` con los mensajes por campo, o `null`.
  - En la pantalla: `<ErroresDelServicio Problema="@problema" />` dentro del `Form` marca los
    campos (necesita `@using FireForce.Client.Components`, que no está en `_Imports.razor`), y
    `Mensajes.Mostrar(resultado, "Guardado.")` (`MensajesDeResultado`) avisa el error o el éxito
    con sus advertencias. Cada respuesta tiene que traer un `Problema` nuevo, no uno guardado en
    un campo `static`. Un error de un campo aparece dos veces, debajo del campo y en el mensaje:
    es a propósito, así no se pierde si el campo está en otra pestaña o fuera de la vista.
- **Errores inesperados en la pantalla.** Lo que no es un `Problema` (la base no responde, un
  error de programación) llega como excepción. La pantalla envuelve cada llamada al servicio en
  `try`/`catch` y avisa con `Mensajes.ErrorInesperado(Logger, ex, "No se pudo guardar la parte")`
  (`MensajesDeResultado`, con `@inject ILogger<Componente> Logger`): la persona ve un texto fijo
  y el detalle queda en el registro. Cada `catch` de una pantalla del patrón usa este aviso.
- **Envío del formulario.** El botón de guardar no se deshabilita con `IsModified`: el campo de
  texto marca el cambio recién al perder el foco, así que el primer clic después de tipear y la
  tecla Enter no hacían nada. El doble envío se frena con una bandera (`guardando`) en la
  pantalla.
- **Tablas que se recargan.** Una `Table` con `PageSize` conserva la página al cambiar su
  `DataSource`: si el resultado nuevo tiene menos páginas, se ve vacía. Con filtros o búsquedas,
  la tabla lleva `@bind-PageIndex` y la pantalla lo vuelve a 1 al recargar. Los botones que
  disparan una carga se deshabilitan mientras carga. Si igual pueden solaparse dos cargas
  (cambiar un filtro mientras carga la anterior), cada carga lleva un número y la pantalla
  descarta la respuesta que no es de la última (`Socios.razor`).
- **Formularios repartidos en pestañas.** Si cada pestaña tiene su propio `Form`, el `Form`
  principal no marca los campos de las otras: el aviso al guardar lista los errores de cada
  campo del `Problema` (`FormularioDeSalida`).
- **Mover sin cambiar.** Para trasladar un mapeo o un cálculo grande, un programa fuera del repo
  llena el modelo viejo y el nuevo con valores que dependen solo del nombre de cada propiedad,
  corre las dos versiones y compara lo que producen campo por campo (Socios con el saldo,
  Salidas con los 22 subtipos).
- **Un `Select` que se llena al buscar** (direcciones) muestra vacío un valor que no está entre
  sus opciones. Al editar, la pantalla agrega el valor guardado como opción
  (`FormularioDeSocio`).
- **El estado del primer render** que la página manda al circuito no puede pasar los 32 KB de un
  mensaje del circuito: si los pasa, el circuito se cierra al conectar y la página deja de
  responder. Con listas largas, mandá lo mínimo o no lo mandes y volvé a consultar
  (`CuerpoActivo.razor`).
- **Errores de la base que son reglas.** El servicio comprueba la regla en la base antes de
  guardar y atrapa además la carrera entre la comprobación y el guardado, devolviendo el mismo
  `Problema` que su comprobación. `ErroresDeBase` (`FireForce.Core/Services/Comun`) es el único
  lugar que conoce las excepciones de MySQL:
  - `EsValorRepetido`: un índice único rechazó el valor (`Conflicto`).
  - `EsRegistroEnUso`: otra tabla apunta al registro que se quiere borrar (`Conflicto`, "figura
    en una salida").
  - `EsReferenciaInexistente`: algo a lo que apunta el guardado (la brigada, un bombero elegido)
    se borró mientras tanto. El servicio averigua cuál con un contexto nuevo (el que falló guarda
    las altas rechazadas) y devuelve `NoEncontrado` o un problema con código propio, con el que
    la pantalla recarga la lista (`BrigadaService`).
  - `DbUpdateConcurrencyException`: el registro que se edita o se borra ya no existe; se devuelve
    `NoEncontrado`. Hereda de `DbUpdateException`, así que su `catch` va primero.
- **Concurrencia sin columna de versión.** Cuando una regla depende de un valor que otro puede
  cambiar mientras tanto, hay tres recetas, todas dentro de una transacción:
  - **Un solo valor** (el grado de un bombero): un `ExecuteUpdateAsync` condicionado al valor que
    se leyó. Si no actualiza ninguna fila, no se guarda nada y se devuelve un `Conflicto` con un
    código propio, con el que la pantalla sabe que tiene que recargar
    (`AscensoService.RegistrarAsync`).
  - **Varias operaciones sobre el mismo registro** (aprobar, derivar y cambiar una tarea de un
    incidente): cada una bloquea primero la fila con `SELECT ... FOR UPDATE` y recién después
    comprueba y guarda. Así se hacen de a una, siempre en el mismo orden, y no se trancan entre
    sí (`IncidenteService.BloquearIncidenteAsync`). No depende de cómo cuenta MySQL las filas
    actualizadas.
    El bloqueo es una consulta cruda que devuelve un valor de la fila
    (`context.Database.SqlQuery<int>($"SELECT XId AS Value FROM Tabla WHERE XId = {id} FOR UPDATE")`):
    si no devuelve nada, el registro no existe. Tiene que ser la primera lectura de la
    transacción: con el aislamiento de MySQL, una lectura anterior fija la foto de los datos y
    las siguientes ven valores viejos aunque hayan esperado el bloqueo. Lo que no lee esa fila
    (quién está usando el sistema, por ejemplo) va antes de abrir la transacción. La usan también
    Dependencias, Comunicaciones, Equipos autónomos, Socios, Vehículos y Salidas: antes de
    renombrar una tabla o una columna, buscá `SqlQuery` y `ExecuteSql`, que el compilador no revisa.
  - **Un valor que la pantalla muestra y la persona edita** (el stock de un material): el DTO
    trae el valor leído al abrir el formulario (`StockAlAbrir`) y el `ExecuteUpdateAsync` se
    condiciona a ese valor, así el guardado no pisa un cambio hecho mientras tanto.
- **Selectores compartidos.** Para llenar un `Select` de bomberos, móviles o dependencias se usa
  `ISelectorService` (`FireForce.Shared/Services`), que devuelve DTO. Un filtro propio de un
  módulo se aplica sobre esa lista o va en un método del servicio del módulo.
- **Autoría.** Quién hace una acción sale de `IUsuarioActual` dentro del servicio; nunca llega
  como dato desde la pantalla. Si la entidad no tiene columna de autor, el servicio registra en
  el log quién la hizo (agregar la columna es un cambio de esquema).

**Módulos de referencia**, que ya cumplen el patrón: **Partes de vehículo** (el caso más simple:
alta y edición con un DTO, valor que no se repite con índice único), **Sanciones y Ascensos**
(regla entre campos, advertencia, concurrencia sobre el grado) e **Incidentes** (autoridad del
encargado, máquina de estados, tareas en árbol y concurrencia). De la tanda 2: **Fuerzas intervinientes** (borrar
algo en uso), **Brigadas** (lo elegido se borró mientras tanto), **Dependencias** y
**Comunicaciones** (bloqueo de fila), **Depósito** (stock condicionado al valor leído) y
**Reportes** (solo lectura, filtros en la base). De la tanda 3: **Socios** (formulario único
para dos subtipos, el saldo movido sin cambios), **Vehículos** (foto validada en el servicio),
**Equipos autónomos** (movimiento elegido con un estado viejo) y **Personal**. De la tanda 4:
**Salidas** (una jerarquía TPH con un DTO por subtipo y `[JsonDerivedType]`, un solo formulario
para todos los tipos, y edición que sincroniza las listas hijas). De la tanda de cierre:
**Usuarios** (el `Resultado` común con códigos de error, permisos comprobados en la base).

### Reglas mientras dura el refactor

Varias sesiones trabajan en paralelo, cada una en su worktree. Estas reglas evitan que se rompan
entre sí; el detalle y el orden de las tandas están en
[`docs/refactor-por-modulos.md`](docs/refactor-por-modulos.md).

- **Sin cambios de esquema.** Ninguna migración hasta la tanda de esquema: dos sesiones que
  generan una migración chocan en el snapshot. Antes de cerrar, confirmalo con
  `dotnet ef migrations has-pending-model-changes --project FireForce.Data --startup-project FireForce.Core`.
- **Sin cambios de ruta** ni de entradas del menú.
- **Firmas.** Desde la tanda de cierre ya no hay métodos congelados: todos los servicios
  cumplen el patrón y se usan por sus DTO.
- **Cada sesión toca su módulo.** En los archivos compartidos (`Program.cs`, `abm.css`,
  `_Imports.razor`, `MainLayout.razor`) el cambio se limita a lo que el plan indica.
- **No inventes reglas de negocio.** Las que están sin definir figuran en el plan como preguntas
  para el responsable de producto, con lo que hay que hacer mientras tanto.
- **Los errores de funcionamiento se corrigen al final del módulo**, en sus pruebas de punta a
  punta, no antes de refactorizarlo.
- **Revisión antes del PR.** El diff pasa por una revisión adversarial de otro modelo, en solo
  lectura, y cada hallazgo se reproduce antes de corregirlo.

### Entorno por sesión

Cada sesión trabaja en su worktree, levanta la app en su propio puerto y usa su propia copia de
la base de trabajo `bomberos2`, así varias sesiones prueban a la vez sin pisarse. Todo lo hace
`scripts/sesion.ps1` (PowerShell 5 o 7), que toma servidor, usuario y contraseña del user-secret
`ConnectionString` (el mismo para todos los worktrees), cambia solo el nombre de la base y nunca
muestra la contraseña. El puerto y la cadena de conexión van por variable de entorno
(`ASPNETCORE_URLS`, `ConnectionString`), sin tocar `launchSettings.json` ni el user-secret.
`.claude/launch.json` (puerto 5183) queda para quien trabaja en el checkout principal; una sesión
no lo usa.

1. **Worktree y rama**, dentro del repositorio y sin seguir a `master` (un `git push` sin
   destino no puede ir a `master`):

   ```powershell
   git worktree add --no-track -b <rama> .claude/worktrees/<nombre> <rama-base>
   ```

   `.claude/worktrees/` está en `.gitignore`. El push siempre con destino explícito:
   `git push -u origin <rama>`.
2. **Copia de la base:** `.\scripts\sesion.ps1 crear <nombre>` (solo minúsculas y números) copia `bomberos2` en
   `bomberos2_<nombre>`. Con `-Reemplazar` la vuelve a crear desde cero.
3. **Levantar la app** desde el worktree:
   `.\scripts\sesion.ps1 levantar <nombre> -Puerto <puerto>`. El comando queda corriendo hasta
   que se detiene la app: lanzalo como tarea en segundo plano de tu terminal. Si el puerto está
   ocupado, el script no arranca: no detengas un servidor que no levantaste vos.
4. **Abrir en el navegador `http://<nombre>.localhost:<puerto>`, nunca `http://localhost`.** Las
   cookies no distinguen puertos: con `localhost`, ingresar en una instancia cierra la sesión de
   la otra. Con un subdominio de `localhost` cada instancia tiene su cookie (probado con dos
   instancias a la vez). Se ingresa como siempre en desarrollo (ver "Otros detalles"). Para
   probar con dos personas a la vez en la misma instancia, la segunda entra por
   `http://b.<nombre>.localhost:<puerto>`: cada subdominio guarda su propia sesión.
   `.\scripts\sesion.ps1 sql <nombre> "<consulta>"` consulta la copia, para comprobar lo que
   se guardó o armar un escenario.
5. **Esquema sin cambios:** `.\scripts\sesion.ps1 pendientes <nombre>`.
6. **Al terminar:** detener la app que levantaste y `.\scripts\sesion.ps1 borrar <nombre>`.

`dotnet build` falla si la app del mismo worktree está corriendo (DLL bloqueada): detenela antes.
`.\scripts\sesion.ps1 listar` muestra las copias que existen. `bomberos2` ya tiene todas las
migraciones aplicadas; para rehacerla desde un backup de producción:
`.\scripts\sesion.ps1 restaurar -Archivo <dump.sql> -Reemplazar` (adapta la colación
`utf8mb4_0900_ai_ci`, que MariaDB 10 no conoce; la app migra la copia al arrancar). Los backups y
las bases restauradas tienen datos personales reales: solo se usan en local.

El puerto y el nombre de cada sesión del refactor están en la tabla de la sección 4.5 del plan.

### ⚠️ La app está en producción

La aplicación ya está desplegada y en uso (funciona como un QA, pero esa **misma base de datos se va a
usar / se usa como producción**). Se puede modificar lo que sea necesario, **pero hay que cuidar los
datos existentes**: ante cualquier cambio de esquema que pueda perder o corromper datos (renombrar
columnas, cambiar tipos, cambiar la conversión de un enum int↔string, dividir/unir tablas TPH), hay que
escribir una **migración especial con SQL de transformación de datos** (custom `migrationBuilder.Sql(...)`),
no solo el cambio de esquema autogenerado. Cuando una migración toca datos productivos, conviene
revisar el SQL generado y plantearlo antes de aplicarlo.

## Comandos

Requiere el SDK de **.NET 8**. El proyecto de inicio es `FireForce.Core`.

```bash
# Compilar toda la solución
dotnet build

# Ejecutar (HTTPS https://localhost:7183  ·  HTTP http://localhost:5183)
dotnet run --project FireForce.Core

# Hot reload durante desarrollo
dotnet watch run --project FireForce.Core
```

### Migraciones de Entity Framework

El modelo de datos vive en `FireForce.Data` pero el host es `FireForce.Core`, así que **siempre** hay
que pasar ambos proyectos:

```bash
dotnet ef migrations add <Nombre> --project FireForce.Data --startup-project FireForce.Core
dotnet ef database update      --project FireForce.Data --startup-project FireForce.Core
```

No suele hacer falta `database update`: el servicio `InitData` (hosted service en `FireForce.Core/Services`)
aplica las migraciones pendientes automáticamente al arrancar (`context.Database.MigrateAsync()`).

> **Cuidado con los datos en producción** (ver arriba): como las migraciones se aplican solas al
> arrancar, una migración que pierda datos impacta directo en la base productiva. Si el cambio puede
> afectar datos existentes, agregá el SQL de transformación dentro de la migración y revisalo antes de
> mergear a `master` (el push a `master` despliega a Azure automáticamente).

No hay proyecto de tests.

### Configuración y secretos

- La cadena de conexión MySQL se lee de la clave **plana** `ConnectionString` (no `ConnectionStrings:...`).
- En desarrollo se usa **user secrets** (`FireForce.Core` tiene `UserSecretsId`):
  ```bash
  dotnet user-secrets set "ConnectionString" "Server=...;Database=bomberos;User=...;Password=...;" --project FireForce.Core
  ```
- `appsettings.json` contiene la config de Azure AD (Entra ID), la puerta de contraseña (`Login`) y
  Nominatim (sin secretos).

## Arquitectura

**Blazor Server (.NET 8) + EF Core + MySQL (Pomelo)**, UI con **Ant Design Blazor**, autenticación con
**ASP.NET Core Identity** (ver "Usuarios, fichas e inicio de sesión").

Cuatro proyectos. Flujo de referencias: `Shared` ← `Data` ← `Client` ← `Core`.

- **`FireForce.Core`** (`Sdk.Web`) — host ASP.NET Core y **startup project**. `Program.cs` (DI, auth,
  localización, registro de servicios), controladores, las páginas host de Blazor (`Pages/_Host.cshtml`,
  `_Layout.cshtml`) y servicios propios del host: `InitData` (aplica migraciones), Nominatim (geocoding),
  `CircuitHandlerService`, y las cuentas e inicio de sesión (`Services/Cuentas`, `Pages/Cuenta`).
- **`FireForce.Client`** (`Sdk.Razor`, Razor Class Library) — la UI Blazor (`Pages`, `Components`,
  `Shared` layouts), `Helpers` (Base64, export a Excel con ClosedXML, `MensajesDeResultado`) y
  `UsuarioActual`. Las pantallas no usan EF: piden y reciben DTO de los servicios de
  `FireForce.Core`, que se registran en `Program.cs`.
- **`FireForce.Data`** — capa de datos EF Core: `BomberosDbContext`, `Models/` (dominio rico, agrupado
  por área: Usuarios, Fichas, Personas, Salidas, Vehiculos, Socios, Grupos, Objetos, Imagenes, Otros) y
  `Migrations/`.
- **`FireForce.Shared`** — transversal: `Enums/` (muchísimos, con `[Display(Name=...)]`), `DTOs/`,
  `Extensions/` (`EnumExtensions.GetDisplayName()`) y las interfaces de servicio. No
  referencia a EF ni a `FireForce.Data`: por eso un DTO definido acá no puede exponer una entidad.

### Herencia TPH con discriminadores enum (lo más importante)

El modelo usa intensivamente **Table-Per-Hierarchy** con **enums como discriminador**, todo configurado
en `BomberosDbContext.OnModelCreating`. Jerarquías principales:

- `Ficha` → `Bombero` / `ComisionDirectiva` / `Cobrador` (discriminador `TipoFicha`, tabla `Fichas`)
- `Salida` → decenas de tipos de emergencia: `Incendio*`, `Rescate*`, `Accidente`, `MaterialPeligroso`,
  `FactorClimatico`, `ServicioEspecial*`… (discriminador `TipoDeEmergencia`)
- `Vehiculo` → `Movil` / `Embarcacion` / `VehiculoAfectado` / `VehiculoPersonal` (discriminador `TipoVehiculo`)
- `IncidenteBase` → `IncidenteMovil` / `IncidenteDependencia` (discriminador `TipoDeIncidente`)
- También `Seguro`, `Imagen`, `PagoSocio`.

**Al agregar un subtipo nuevo:** agregá el valor al enum discriminador y registralo con
`.HasValue<NuevoTipo>(Enum.Valor)` en `OnModelCreating`, después generá la migración.

**Dos trampas de EF con estas jerarquías**, las dos ya sufridas:

- Cuando dos subtipos tienen una propiedad con el mismo nombre (`Estado`, `Grado`, `TipoLugar`),
  la columna de uno lleva el nombre del tipo adelante, y **cuál lo lleva lo decide EF según el
  orden de los tipos**. Cambiar la clase base lo puede dar vuelta sin avisar. Por eso esos nombres
  están fijados con `HasColumnName` en `OnModelCreating`: al agregar una propiedad repetida,
  fijá su columna ahí.
- Al renombrar a la vez una entidad y su tabla, **`dotnet ef migrations add` genera un
  `DropTable` + `CreateTable`**, que pierde los datos. Revisá siempre la migración generada: si
  aparece eso, hay que reescribirla con `RenameTable` y `RenameColumn`.

Dos más, de MySQL, vistas en la tanda de esquema:

- **Una migración no es una transacción.** Si falla a mitad de camino, lo anterior queda
  aplicado y la migración no figura en el historial, así que al reintentar repite todo. Dejá en
  cada migración un solo paso que pueda fallar por los datos (un índice único, por ejemplo).
- **MySQL no deja borrar el índice que usa una clave foránea**, y EF genera el `DropIndex` sin
  quitarla. Si una migración cambia ese índice, quitá antes la clave y volvé a ponerla después.

### Convenciones de enums

- Los enums se persisten como **int** (`HasConversion<int>()`) o como **string**
  (`HasConversion<string>().HasMaxLength(255)`). Revisá el mapeo existente en `OnModelCreating` antes
  de cambiar un enum: cambiar la conversión rompe datos existentes.
- Casi todos los valores llevan `[Display(Name = "...")]` con la etiqueta en español; en la UI se leen
  con `EnumExtensions.GetDisplayName()`, no con `.ToString()`.

### Usuarios, fichas e inicio de sesión

**Un usuario es una persona.** `Usuario : IdentityUser<int>` (tablas `AspNet*`) tiene sus datos
personales, que se cargan una sola vez (nombre, documento, nacimiento, contacto, foto, vehículos
particulares), y su acceso. Lo que la persona es dentro de la institución se expresa con sus
**fichas** (`Ficha` → `Bombero`, `Cobrador`, `ComisionDirectiva`), que guardan solo lo propio de
ese rol. Puede tener varias fichas (un ex bombero que integra la comisión) o ninguna (quien
administra el sistema sin ser personal), pero no dos del mismo tipo.

- **Nada se crea ni se enlaza solo.** Los usuarios, sus fichas, sus roles y su acceso los carga un
  administrador en la pantalla **Usuarios** (`/fire-force/usuarios`), con una pestaña para los
  datos personales, otra para el acceso y una por ficha. Las listas de Bomberos, Cobradores y
  Comisión son de consulta: su botón "Gestionar" abre a la persona en Usuarios.
- Todo pasa por `IUsuarioService` (interfaz en `FireForce.Shared/Services`, implementación en
  `FireForce.Core/Services/Cuentas/UsuarioService.cs`). Cada operación comprueba **en la base**
  que quien la pide sea administrador (una pestaña de Blazor abierta conserva los roles con los
  que se abrió) y valida los datos aunque la pantalla ya lo haya hecho. Abre un scope propio por
  operación: desde un componente nunca uses `UserManager` directo.
- `ficha.Usuario` se carga siempre junto con la ficha (`AutoInclude`), así que
  `bombero.Usuario.Nombre` sirve en una consulta y en memoria. Consecuencia: **no hagas
  `Users.Include(u => u.Fichas)`** en una consulta sin seguimiento, porque cierra un ciclo; pedí
  las fichas aparte con `IgnoreAutoIncludes()`. Un `ExecuteUpdateAsync` sobre fichas también lo
  necesita: sin él, el `AutoInclude` agrega un `INNER JOIN AspNetUsers` al `UPDATE`.
- **Tener usuario no da acceso.** Para ingresar hace falta que un administrador le dé una
  contraseña o le cargue el correo institucional. El nombre de usuario de Identity es siempre el
  documento como texto; se muestra el claim `ClaimsDeCuenta.NombreParaMostrar`.
- Solo el rol `administrador` gestiona usuarios. `secretaria` es un rol administrativo (necesita
  segundo factor) pero no entra a Usuarios.

Dos formas de ingresar, que terminan en el mismo usuario:

- **Documento y contraseña.** Se habilita con `Login:ContrasenaHabilitada` (apagada en
  `appsettings.json`). Las contraseñas las entrega un administrador: son temporales
  (`Usuario.DebeCambiarContrasena`) y se cambian en el primer ingreso. No hay autorregistro ni
  recuperación por correo.
- **Ingresar con Microsoft.** Entra ID solo autentica: no se consulta Graph ni se importan sus
  roles. El enlace se guarda por `oid` (inmutable) en `AspNetUserLogins`. El primer ingreso
  enlaza la identidad con el usuario que tenga cargado ese `Usuario.CorreoInstitucional`, y solo
  si ese usuario todavía no tiene otra identidad: un correo se puede reasignar a otra persona.
  Cambiar el correo o "Desenlazar" quita el enlace.

Puntos a respetar:

- **El ingreso es una Razor Page** (`FireForce.Core/Pages/Cuenta/Ingresar`), no un componente:
  iniciar sesión escribe una cookie y eso no se puede hacer dentro de un circuito de Blazor.
- **Usuario administrativo** = tiene rol `administrador`/`secretaria` **o** alguna de sus fichas
  es encargada de una dependencia o de un móvil. "Encargado" no es un rol asignado: sale de los
  datos (`CuentaService.EsAdministrativoAsync`). Los administrativos necesitan **segundo factor**:
  el código de la app de autenticación (TOTP de Identity, páginas `Cuenta/SegundoFactor` y
  `Cuenta/ConfigurarSegundoFactor`) o el de Microsoft, que cuenta solo si el token trae
  `amr = mfa` (claim opcional habilitado en el app registration).
- El orden del ingreso (deshabilitado → contraseña temporal → segundo factor → sesión) está en un
  solo lugar: `FlujoDeIngreso`.
- **Deshabilitar** un usuario es bloquearlo sin vencimiento (`LockoutEnd`,
  `Usuario.EstaDeshabilitado`), que todas las formas de ingresar respetan. El bloqueo por
  intentos fallidos vence solo a los 15 minutos y cierra únicamente la puerta de la contraseña:
  no la de Microsoft, para que nadie pueda dejar afuera a otro tipeando contraseñas al azar.
  Deshabilitar impide volver a ingresar, pero **no corta las pestañas ya abiertas**: el circuito
  de Blazor conserva la identidad con la que se abrió (revalidarla quedó para otra etapa).
- **El primer administrador sale de la configuración** `Login:AdministradorInicial`
  (`Documento`, `Nombre`, `Apellido`, `Correo`, `Contrasena`): al arrancar, si no hay ningún
  administrador, esa persona recibe el rol (se la crea si no existe). Puede entrar con el correo
  institucional, con la contraseña temporal, o con las dos. Con un administrador cargado, esa
  configuración no hace nada.
- Para saber **quién está usando el sistema** (autoría de una acción) usá `IUsuarioActual`
  (`FireForce.Shared/Services`), nunca los claims a mano.

### Otros detalles

- DbContext registrado con `AddDbContextFactory<BomberosDbContext>`. Un servicio nuevo crea un
  contexto por operación con la fábrica (ver "Patrón de un módulo"). `UsuarioService` abre un
  scope propio por operación, porque usa `UserManager`.
- Localización fija a cultura `es-AR`; locale de Ant Design en `es-Es`.
- Autorización por roles de Identity mediante políticas: `AdminOnly` (rol `administrador`) y
  `SecretariaOrAdmin` (`secretaria` o `administrador`). No hay `FallbackPolicy`: **cada página
  interna lleva su `@attribute [Authorize]`**, y una página nueva sin el atributo queda abierta.
- **En desarrollo también se ingresa** (no existe más el modo sin login). `InitData` deja listo
  un administrador (`Login:AdministradorDeDesarrollo` en `appsettings.Development.json`) y les
  pone a todos los usuarios sin contraseña la de `Login:ContrasenaDeDesarrollo`, así se puede
  entrar con el documento de cualquier persona. Eso se hace **solo si el servidor de la cadena de
  conexión figura en `Login:ServidoresDeDesarrollo`** (`localhost` y el `db` de docker-compose):
  apuntar una máquina de desarrollo a la base compartida no siembra nada. `Login:OmitirSegundoFactor` evita pedir la app de
  autenticación y solo vale en entorno Development. Está en `appsettings.Development.json`, que
  **no se publica** (`CopyToPublishDirectory="Never"` en `FireForce.Core.csproj`): la
  configuración de desarrollo no llega a producción aunque alguien ponga la Web App en modo
  Development. Para probar el segundo factor, levantá la app con
  `--Login:OmitirSegundoFactor=false`. El administrador de desarrollo no tiene ficha: para
  lo que exige una (reportar un incidente, por ejemplo) entrá con el documento de un bombero.
- `Nullable` e `ImplicitUsings` habilitados en los cuatro proyectos.

### Sitio público

Las páginas públicas (Inicio, Nuestra historia, Cuerpo activo, Contacto) usan `InicioLayout` y su
propio estilo, documentado en [`docs/design-system-sitio-publico.md`](docs/design-system-sitio-publico.md).
**Leelo antes de crear o modificar cualquier página pública**: colores, tipografía, componentes,
movimiento y la regla de que el 100 se muestra siempre como línea solo para emergencias.

## Despliegue

GitHub Actions (`.github/workflows/master_bomberos.yml`) compila y publica `FireForce.Core` y lo
despliega en la Azure Web App **"bomberos"** ante cada push a `master`.

## Advertencias (remanentes del nombre anterior)

El proyecto se llamaba "Vista" antes. Ya se limpió casi todo (el directorio `Vista/` y las referencias
en `Dockerfile`/`docker-compose.yml`), pero queda un remanente cosmético:

- El perfil de ejecución en `FireForce.Core/Properties/launchSettings.json` todavía se llama **"Vista"**.
  Funciona igual; es solo el nombre del profile. No se renombró para no romper la memoria muscular de
  quienes lo seleccionan en Visual Studio.
