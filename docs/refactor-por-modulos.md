# Refactor por módulos

Plan para llevar todos los módulos del sistema al patrón descrito en [`CLAUDE.md`](../CLAUDE.md), con una sesión de trabajo por módulo, cada una en su propio worktree. Resume el análisis del código hecho sobre `master` en `46e16510` y las decisiones tomadas el 13 de diciembre de 2026.

Una sesión de módulo lee primero las secciones 2, 4 y 7. En este documento, "PO" es el responsable de producto por parte de los bomberos.

## 1. Orden y piloto

El piloto son dos módulos chicos en paralelo: **Partes de vehículo** y **Sanciones y Ascensos**. Representan las dos brechas que se repiten en todo el sistema: un servicio que existe pero no cumple el patrón, y pantallas que consultan la base sin servicio. Antes del piloto hace falta una tanda 0 corta, en una sola sesión, que fija decisiones de arquitectura y deja listos unos pocos cambios compartidos. Después vienen siete módulos chicos en paralelo, luego cuatro bloques medianos o grandes en paralelo, y Salidas queda para el final, en serie, porque es el módulo más grande y consume los servicios de casi todos los demás. El refactor no necesita ningún cambio de esquema: las tandas 0 a 5 van sin migraciones, y los renombres e índices se hacen en una tanda 6, al final.

| Piloto | Por qué | Qué ejercita |
|---|---|---|
| **Partes de vehículo** (3 pantallas, 387 líneas, servicio de 107) | Ningún otro módulo lo usa, no toca esquema y ya tiene `Form` con DataAnnotations | Pasar un servicio de contexto scoped a factory, compartir el DTO entre formulario y servicio, y validar una regla contra la base (nombre y tipo duplicados). Corrige además que editar una parte no guarda nada |
| **Sanciones y Ascensos** (4 pantallas, 875 líneas, sin servicio propio) | Caso opuesto: EF directo en el `.razor`. Entidades propias (`Sancion`, `AscensoBombero`) | Crear el servicio desde cero, sacar `IDbContextFactory` de la pantalla y mover reglas al servicio (grado superior, fechas). Toca `BomberoService` para quitar dos métodos que ningún otro módulo usa, y Usuarios para quitar la edición del grado |

Los dos pilotos comparten únicamente las líneas de registro de `Program.cs`, así que también sirven para probar el flujo de worktrees en paralelo.

| Tanda | Qué | Cómo |
|---|---|---|
| **0. Base compartida** | Decisiones de arquitectura (sección 2) y cambios comunes (sección 4.1) | Una sesión; se mergea antes de abrir worktrees |
| **1. Piloto** | Partes de vehículo · Sanciones y Ascensos | Dos sesiones en paralelo. Al cerrar: actualizar `CLAUDE.md` con lo aprendido y alinear Incidentes |
| **2. Chicos y aislados** | Fuerzas intervinientes · Brigadas · Dependencias ABM · Comunicaciones · Depósito · Reportes · Licencias | Hasta siete sesiones en paralelo |
| **3. Medianos y grandes** | Socios (bloque completo) · Vehículos · Equipos autónomos · Personal y sitio público | Cuatro sesiones en paralelo |
| **4. Salidas** | Base → componentes → tipos de salida → impresión | Una sesión por vez |
| **5. Cierre** | Quitar los métodos viejos de los servicios compartidos y `ValidationHelper.Validar`, limpiar `_Imports.razor`, Usuarios (que adopta el `Resultado` común en lugar de `ResultadoDeUsuarios`), tablero y menú; mover `IUsuarioActual` y sus DTO a `FireForce.Shared`, porque los servicios de `FireForce.Core` todavía lo toman de `FireForce.Client.Services` | Una sesión |
| **6. Esquema** | Renombres e índices (sección 2.1) | Una sesión, en serie, cada cambio con su migración |

El piloto y el orden de las tandas están aprobados. La migración a PostgreSQL queda fuera de este plan.

**Tanda 6 cerrada.** Una migración por cambio, todas probadas sobre una copia local del backup, con datos sembrados en cada tabla tocada y comparados antes y después: renombres de columnas mal escritas (`NombresBienEscritos`), tres índices únicos (uno por migración), la autoría de los pagos (`AutorDeLaResolucionDelPago`) y los vehículos afectados con su salida (`SalidaDeLosVehiculosAfectados`, `ElSeguroApuntaAlVehiculo` y `UnSoloEnlaceEntreVehiculoYSeguro`). Cada migración que puede fallar por los datos controla antes, sin tocar nada, que los datos la admitan; si no, corta y el log dice qué corregir. Los servicios especiales que no se podían guardar no necesitaron migración: las columnas ya admitían vacío y lo que frenaba era el `[Required]` de las entidades. Quedan afuera, para que decida el responsable del proyecto: los nombres de tabla en singular (`Comunicacion`, `Imagen`, `Seguro`, `Vehiculo`, `PagoSocio`), las abreviaturas (`DetallesColaboFuerzasSeguridad`, `NroEquipo`, `FechaUltCambioBateria`) y los enums.

**Tanda 5 cerrada.** Todos los módulos cumplen el patrón. Se borraron los servicios anteriores sin llamadores, `ValidationHelper.Validar`, los ViewModels y mappers que quedaban en `FireForce.Client/Data` y los `using` de EF de `_Imports.razor`; `IUsuarioActual`, `IUsuarioService` e `IImagenService` están en `FireForce.Shared`, y Usuarios devuelve el `Resultado` común. Los paquetes se actualizaron (Microsoft.Identity.Web 4.19.0, y MySqlConnector y Microsoft.Bcl.Cryptography fijados en versiones más nuevas). Lo que sigue es la tanda 6, de esquema.

**Tanda 1 cerrada.** Los dos pilotos e Incidentes cumplen el patrón. Lo que se aprendió (nombres de DTO, `EnumDataType`, reglas entre campos, errores inesperados en la pantalla, valores que no se repiten, concurrencia) está en "Patrón de un módulo" de `CLAUDE.md`, que es lo que lee cada sesión.

## 2. Decisiones de la tanda 0

La tanda 0 deja el código base que estas decisiones necesitan.

| Tema | Decisión |
|---|---|
| Interfaces y DTO | En `FireForce.Shared` |
| Implementación de los servicios | En `FireForce.Core` |
| Qué devuelve el servicio | DTO, nunca entidades de EF |
| Contexto | `IDbContextFactory`, un contexto por operación, en todos los servicios. |
| Meta de la migración | .NET 10, Blazor Web App en modo Auto, probablemente solo WebAssembly, con cada servicio expuesto como Minimal API |
| Errores de los servicios | Un `Resultado` basado en RFC 9457 (Problem Details), con extensiones propias. Un error corta la operación y se devuelve como Problem Details. Una advertencia no corta: va en una lista dentro del resultado exitoso, con código y mensaje |
| Autorización | `[Authorize]` en las páginas. Al pasar a Minimal API, la autorización va por endpoint |
| Alcance de la UI | El refactor es sobre la UI actual y puede modificar todo: `Form`, validaciones, estilos. Hay un rediseño visual propuesto, sin aprobar; el refactor no lo espera |
| Errores de funcionamiento (sección 6) | No se corrigen antes. Cada módulo se refactoriza y después se corrigen los errores que salen en sus pruebas de punta a punta |
| Esquema | Sin migraciones en las tandas 0 a 5 |
| Entorno por sesión | Cada worktree levanta la app en su propio puerto, por variable de entorno y sin tocar `launchSettings.json`, y usa su propia copia de `bomberos2` (por ejemplo, `bomberos2_partes`), con la cadena de conexión por variable de entorno. Resuelto en la tanda 0 con `scripts/sesion.ps1`: ver "Entorno por sesión" en `CLAUDE.md` y la tabla de la sección 4.5 |

Regla que se desprende del contexto por operación: los métodos nuevos reciben ids o DTO, nunca entidades de otro servicio, y ninguna transacción cruza servicios. Hay tres lugares que dependen del contexto compartido: `PagoService` llama a `SocioService` y `CobradorService` dentro de una transacción, `MovimientoEquipoAutonomoService` llama a cuatro servicios, y `DependenciasABM` y `BrigadasABM` piden un `Bombero` y lo asignan como encargado. Si un lado pasa a factory y el otro no, falla al ejecutar, sin conflicto de merge que avise.

### 2.1 Tanda 6: esquema

Una sola sesión, después del cierre, en serie, cada cambio con su migración y su SQL de transformación de datos:

- **Columnas obligatorias de Salidas que el formulario no pide:** `Detalles` (falsa alarma), `DetallesObito` (retirado de óbito), `NombreEstablecimientoSuministroAgua` (suministro de agua), `TipoLugar` y `NombreEstablecimiento` (colocación de driza), los detalles de otras acciones de materiales peligrosos y los "otro" de capacitación. Pasarlas a nulables (con su migración) o agregar los campos, según lo que defina el PO.
- **Vehículos afectados de una salida:** `VehiculoAfectado` no tiene `SalidaId`, así que un vehículo sin ocupantes no queda asociado a la salida. El formulario los carga pero no se guardan (sección 6). Hace falta la columna, o una tabla que los una, antes de guardarlos.
- **Renombres:** `NumeroLibero`, `SacionArea` y los demás que aparezcan al revisar que tablas y columnas estén bien escritas, en español y en PascalCase.
- **Índices:** los nuevos y el ajuste de los existentes. Candidatos de esta lectura: único en `(AnioNumeroParte, NumeroParte)` de Salidas, `Material.Codigo` y `FuerzaInterviniente.NombreFuerza`; cada uno exige revisar antes los duplicados en producción.
  Los tres candidatos están aprobados. Revisados contra el backup de producción del 10 de diciembre de 2026: **sin duplicados y sin valores vacíos** en los tres. Producción tenía 1 salida, 22 materiales (todos con código) y 10 fuerzas (todas con nombre). Los datos cambian hasta la tanda 6, así que esa sesión repite estas consultas, todas de solo lectura, antes de crear cada índice:

  ```sql
  SELECT AnioNumeroParte, NumeroParte, COUNT(*) AS Veces FROM Salidas GROUP BY AnioNumeroParte, NumeroParte HAVING COUNT(*) > 1;
  SELECT Codigo, COUNT(*) AS Veces FROM Materiales GROUP BY Codigo HAVING COUNT(*) > 1;
  SELECT LOWER(TRIM(NombreFuerza)) AS Nombre, COUNT(*) AS Veces FROM Fuerzas GROUP BY LOWER(TRIM(NombreFuerza)) HAVING COUNT(*) > 1;
  SELECT (SELECT COUNT(*) FROM Materiales WHERE Codigo IS NULL OR Codigo = '') AS MaterialesSinCodigo, (SELECT COUNT(*) FROM Fuerzas WHERE NombreFuerza IS NULL OR TRIM(NombreFuerza) = '') AS FuerzasSinNombre;
  ```

- **Autoría de los pagos:** agregar a `PagoSocio` una columna que apunte al usuario que aprueba o rechaza, y llenarla desde `IUsuarioActual`. El registro arranca completo desde ese momento. Es la única columna de autoría que agrega este plan: la auditoría general del sistema queda para un plan aparte. Los demás servicios dejan quién hizo cada acción en el registro (log), como pide el patrón.
- **SQL escrito a mano:** los bloqueos `SELECT ... FOR UPDATE` de Incidentes, Dependencias, Comunicaciones, Equipos autónomos, Socios, Vehículos y Salidas, y el `UPDATE` del discriminador de Vehículos, nombran tablas y columnas en texto. Un renombre de cualquiera de ellas tiene que cambiarlos también: se buscan con `SqlQuery` y `ExecuteSql`. La tanda 6 no renombró ninguna de esas.
- **Enums: no se tocan.** `TipoDotaciones`, `Apercebimiento` y las conversiones de enum quedan fuera de este plan. Si algún día se migra a PostgreSQL, se guardan como entero con un número fijo en cada valor.

## 3. Módulos: distancia al patrón y tamaño

**Lógica:** reglas o EF en el `.razor`. **Servicio:** si existe y cómo recibe el contexto. **Valid.:** el servicio valida el DTO. **UI:** Ant Design con `Form`.

| Módulo | Líneas `.razor` | Lógica en `.razor` | Servicio | Valid. | UI | Tamaño |
|---|---|---|---|---|---|---|
| Incidentes | 1.040 | Limpia | Factory | Sí | Sí | **Hecho** (cierre de la tanda 1) |
| Usuarios | 771 | Limpia | Scope propio | Sí | Sí | **Hecho** (tanda 5) |
| Partes de vehículo | 387 | Poca | Scoped; falta `Editar` | Solo alta, sobre la entidad | Sí | **Hecho** (tanda 1) |
| Fuerzas intervinientes | 250 | Validación manual | Scoped | No | Sí; editar sin `OnFinish` | **Hecho** (tanda 2) |
| Sanciones | 359 | **EF directo** | No tiene (`SancionService` está sin registrar ni usar) | No | Parcial | **Hecho** (tanda 1) |
| Ascensos | 516 | **EF directo** y reglas de grado | No tiene | No | Parcial | **Hecho** (tanda 1) |
| Dependencias ABM | 643 | Validaciones y armado de entidad | Scoped | Solo al borrar | Sí | **Hecho** (tanda 2) |
| Brigadas | 589 | Reglas de encargado y candidatos | Scoped | No | Sí; validación manual | **Hecho** (tanda 2) |
| Reportes | 481 | **EF directo**, consultas N+1 | No tiene | — | Parcial | **Hecho** (tanda 2) |
| Comunicaciones | 973 | **EF directo**, contexto guardado en un campo | No tiene | No | Parcial | **Hecho** (tanda 2) |
| Depósito | 1.025 | **EF directo** en dos pantallas; regla de stock duplicada | Scoped, incompleto | No | Parcial | **Hecho** (tanda 2) |
| Equipos autónomos | 1.213 | Reglas duplicadas en pantalla y servicio | Scoped, dos servicios; uno inyecta otros cuatro | Mínima | Sí | **Hecho** (tanda 3) |
| Licencias | 1.074 | Reglas de fechas y de bombero en `@code` | Scoped | No | Parcial | **Hecho** (tanda 2) |
| Personal (listas) y sitio público | 1.353 | Filtro, orden y agrupación en `@code` | Scoped, tres servicios | No | Sí | **Hecho** (tanda 3) |
| Socios ABM | 2.235 | Arma entidades; ViewModels en tres copias dentro de los `.razor` | Scoped | Sobre la entidad | Sí | **Hecho** (tanda 3) |
| Pagos | 1.063 | Filtros en el cliente; mapper duplicado | Scoped | Sobre la entidad | Parcial | **Hecho** (tanda 3) |
| Imprimibles de socios | 2.046 | Reglas de bonos y zonas repetidas en tres páginas | Usan `ISocioService` | — | HTML propio (documentos de impresión) | **Hecho** (tanda 3) |
| Cobranza | 849 | Reglas, saldo y un componente táctil propio | Scoped | — | **No**: `<label>`, sin `Form` | **Hecho** (tanda 3) |
| Vehículos | 1.593 | Arma entidades por reflexión; unicidad en la pantalla | Scoped; el más usado desde otros módulos | Solo alta | Parcial | **Hecho** (tanda 3) |
| Salidas e impresión | ~5.600 | En todo: seis code-behind casi iguales, mapper con dos `switch` gigantes, `ImprimirCC` con EF directo | Scoped | Solo alta, sobre la entidad | Parcial; `Form` anidados | **Hecho** (tanda 4) |
| Tablero (`Index`) y menú | 834 | Solo navegación | — | — | `style` en línea | **Hecho** (tanda 5) |
| Legajo | 126 | Maqueta con datos fijos | — | — | — | Tanda 0: quitar los datos fijos. El resto espera la definición del PO |

Ningún servicio depende de Ant Design, `IJSRuntime` ni `NavigationManager`. La única dependencia de UI es `UsuarioActual`, que usa `AuthenticationStateProvider`; al migrar se reemplaza por otra implementación de `IUsuarioActual`.

## 4. Partes compartidas que se pisan

### 4.1 Cambios de la tanda 0

Hechos en la tanda 0. Cada punto dice qué quedó.

- **Selectores compartidos.** Casi todos los módulos leen bomberos, móviles y dependencias solo para llenar un `Select`, con `BomberoViweModel` (nombre con error de tipeo) o con EF directo. **Quedó:** `ISelectorService` (`FireForce.Shared/Services`), implementado en `FireForce.Core/Services/Selectores` con un contexto por operación, con `ObtenerBomberosAsync`, `ObtenerMovilesAsync` (móviles y embarcaciones, con su tipo y estado) y `ObtenerDependenciasAsync`. Los DTO (`BomberoParaSelector`, `MovilParaSelector`, `DependenciaParaSelector`) están en `FireForce.Shared/DTOs/Selectores` y traen solo lo que muestran los `Select` de hoy. Devuelven todo, sin filtros de un módulo: el que necesita solo los bomberos en actividad o los móviles sin equipo de comunicación filtra la lista o lo pide a su servicio. Ninguna pantalla los usa todavía: cada módulo cambia los suyos en su sesión.
- **`ValidationHelper`.** Lo usan ocho servicios y tres pantallas. **Quedó** en `FireForce.Shared/Validacion`, con `ProblemaDeValidacion(dto)`, que devuelve el `Problema` con los mensajes por campo, para los servicios del patrón. `Validar`, que lanza una excepción, conserva su comportamiento para los servicios sin migrar y se quita en la tanda 5.
- **`Resultado`.** **Quedó** en `FireForce.Shared/Resultados`: `Resultado`, `Resultado<T>`, `Problema` (Problem Details, con las extensiones `codigo` y `errores`) y `Advertencia`. En la pantalla, `ErroresDelServicio` marca los campos dentro del `Form` y `MensajesDeResultado.Mostrar` avisa el error o el éxito con sus advertencias. Cómo se usa está en "Patrón de un módulo" de `CLAUDE.md`. El `record Resultado` de Usuarios pasó a llamarse `ResultadoDeUsuarios`, para que no choque con el nuevo en las pantallas que usan los dos; Usuarios adopta el tipo común en la tanda 5.
- **Legajo.** **Quedó** sin los datos fijos de la maqueta, con un aviso de que la pantalla está en definición. La ruta, la autorización y la entrada del menú no cambian. Qué muestra lo define el PO (sección 6.1).
- **Entorno por sesión.** `.claude/launch.json` fija el puerto 5183 y los user-secrets son los mismos para todos los worktrees. **Quedó** `scripts/sesion.ps1`, que crea, levanta y borra la copia de cada sesión con el puerto y la cadena por variable de entorno, documentado en "Entorno por sesión" de `CLAUDE.md`. Probado con dos instancias a la vez, desde dos worktrees y contra dos copias: con `localhost` las dos se pisan la sesión, porque las cookies no distinguen puertos; con `http://<nombre>.localhost:<puerto>` cada una conserva la suya, y lo que se hace en una solo cambia su copia.
- **Fotos del sitio público.** La página pública Cuerpo activo pide las fotos a `/api/Imagenes/publica/{id}`, que solo sirve las de las personas que esa página muestra (bomberos del cuerpo activo o de la reserva y miembros activos de la comisión), con el mismo criterio que sus consultas: si una cambia, la otra también.
- **PR abierto 312, "Imprimir Salida"** (`GG/fix/Imprimir_Salida`, del 26 de junio). Está 97 commits atrás, usa nombres que ya no existen y toca 24 archivos de Salidas, ocho de ellos modificados después en `master`. Al empezar la tanda 4, la sesión de Salidas revisa el PR y rescata a mano lo que sirva, reconociendo en el commit el trabajo del alumno que lo hizo. Si no hay nada útil, se cierra. No se mergea tal cual. **Revisado en la tanda 4:** se rescataron a mano la sección de rescates de los datos específicos, el botón de imprimir de la lista y tres arreglos de la planilla impresa (el graduado a cargo con su apellido y su grado, y el aviso sin solicitante ni receptor). El resto ya no aplica o cambiaba el esquema (columnas que pasaban a admitir nulos). El PR se puede cerrar.

### 4.2 Contratos congelados hasta la tanda 5

**Cerrado en la tanda 5.** Ninguno de estos métodos tenía ya llamadores: se borraron `IBomberoService`, `ICobradorService`, `IDependenciaService`, `IFuerzaIntervinienteService` e `IVehiculoSalidaService` con sus implementaciones, y `IImagenService` pasó a `FireForce.Shared` con su implementación en `FireForce.Core/Services/Imagenes` (las tres operaciones que se usan). La tabla queda como registro de cómo se fueron liberando.

Las sesiones agregaban métodos nuevos con DTO al lado de estos, sin cambiarlos ni borrarlos. Los métodos congelados conservaban el contexto scoped y el seguimiento de entidades, porque sus consumidores dependían de eso.

| Servicio | Método que usan otros módulos | Quién lo usa |
|---|---|---|
| `IBomberoService` | `ObtenerTodosLosBomberosAsync()` | Sin llamadores desde la tanda 4: Salidas toma los bomberos de `ISalidaService` |
| | `ObtenerBomberoPorIdAsync` | Vehículos, Licencias, `VehiculoSalidaService` |
| | `ObtenerBomberoObjetoPorLegajoAsync` | Dependencias ABM, Brigadas |
| `IVehiculoSalidaService` | `ObtenerVehiculosSalidasPorEstadoAsync` | Sin llamadores desde la tanda 4: Salidas toma los móviles activos de `ISalidaService` |
| | `ObtenerTodosLosVehiculosSalidasAsync`, `ObtenerVehiculoSalidaPorIdAsync` | Sin llamadores desde la tanda 3: Equipos autónomos toma las unidades de `ISelectorService`. Con el método de arriba, son los tres que le quedan a la interfaz vieja: el alta, la edición y el estado de las unidades pasaron a `IVehiculoService`. Desde la tanda 4 ninguno de los tres tiene llamadores: la interfaz vieja se borra entera en la tanda 5 |
| `IFuerzaIntervinienteService` | `ObtenerTodasLasFuerzasAsync` | Sin llamadores desde la tanda 4: Salidas toma las fuerzas de `ISalidaService`. Es lo único que le queda a la interfaz vieja, que se borra en la tanda 5 |
| `ICobradorService` | `ObtenerCobradorPorIdAsync` y el listado | `PagoService`, Pagos, Personal. Dueño: la sesión de Personal |
| `IDependenciaService` | `ObtenerDependenciaPorIdAsync`, `ObtenerTodasLasDependenciasAsync` | Sin llamadores desde la tanda 3: Equipos autónomos toma las dependencias de `ISelectorService`. Es lo único que queda del servicio anterior y se borra en la tanda 5; Dependencias usa `IDependenciaAbmService` |
| `IImagenService` | Guardar y editar imagen | Vehículos, `UsuarioService`, `ImagenesController` |
| | `ObtenerImagenAsync`, `ObtenerFotoDelSitioPublicoAsync` | `ImagenesController` |

**Nombre de la interfaz nueva.** Cuando el dueño de un servicio congelado lo lleva al patrón, la interfaz vieja queda en `FireForce.Client.Services` con los métodos congelados, porque devuelven entidades, y la nueva va en `FireForce.Shared.Services` **con otro nombre**: si se llaman igual, todo archivo que importa los dos namespaces deja de compilar por una referencia ambigua (CS0104). En Fuerzas, la nueva es `IFuerzaService`. La vieja se borra en la tanda 5.

### 4.3 Archivos que toca más de una sesión

| Archivo | Riesgo | Regla |
|---|---|---|
| `FireForce.Core/Program.cs`, registros (líneas 169 a 189) | Conflicto de líneas vecinas, de resolución directa | Conservar las dos líneas, o crear un método de registro por módulo |
| `FireForce.Core/wwwroot/css/abm.css` (5.046 líneas, secciones por módulo) | Bajo en la sección propia; medio en `modal-abm` y en el encabezado | Cada sesión toca solo su sección |
| `Shared/MainLayout.razor` | Alto si se renombran rutas: el menú está duplicado (escritorio y móvil) y el título sale de un `if` por URL | No cambiar rutas en el refactor |
| `_Imports.razor` | Les daba a todos los `.razor` los `using` de EF, de `FireForce.Data` y de ViewModels de Salidas | **Limpio desde la tanda 5:** ninguna pantalla los necesita y se quitaron |
| `BomberosDbContext.cs` y migraciones | Choque seguro en el snapshot | Sin cambios de esquema hasta la tanda 6 |
| `SalidasMapper.cs`, `TipoDeServicio.razor`, `SalidasViewModels.cs` | Los seis tipos de salida pasan por ahí | Salidas va en serie |
| `BomberoService.cs` | Lo tocan Sanciones y Ascensos (quitan dos métodos) y Personal | Van en tandas distintas: 1 y 3 |

### 4.4 Dependencias de orden

- **Socios, Pagos, Cobranza e Imprimibles forman un bloque.** Comparten `ISocioService`, `IPagoService` e `ISaldoSocioService`, y ningún otro módulo los usa. Van en un worktree, por pasos: servicios y DTO, ABM, Pagos, Cobranza, Imprimibles.
- **Dependencias ABM va antes que Equipos autónomos** (tandas 2 y 3).
- **Salidas va al final:** consume los servicios de Bomberos, Vehículos y Fuerzas, que para entonces ya ofrecen DTO.
- **Fuerzas intervinientes** no puede hacer obligatorio ni único el nombre sin una migración con SQL de datos. Queda como validación en el servicio hasta la tanda 6.

### 4.5 Puerto y base de cada sesión

Cada sesión usa su nombre en la base (`bomberos2_<nombre>`), en el worktree (`.claude/worktrees/<nombre>`) y en el navegador (`http://<nombre>.localhost:<puerto>`). Así no hace falta negociar puertos entre sesiones en paralelo.

| Tanda | Sesión | Nombre | Puerto |
|---|---|---|---|
| 0 | Base compartida | `tanda0` | 5200 |
| 1 | Partes de vehículo | `partes` | 5201 |
| 1 | Sanciones y Ascensos | `sanciones` | 5202 |
| 1 | Cierre del piloto e Incidentes | `tanda1` | 5203 |
| 2 | Fuerzas intervinientes | `fuerzas` | 5211 |
| 2 | Brigadas | `brigadas` | 5212 |
| 2 | Dependencias ABM | `dependencias` | 5213 |
| 2 | Comunicaciones | `comunicaciones` | 5214 |
| 2 | Depósito | `deposito` | 5215 |
| 2 | Reportes | `reportes` | 5216 |
| 2 | Licencias | `licencias` | 5217 |
| 2 | Cierre de la tanda 2 | `tanda2` | 5210 |
| 3 | Socios (bloque completo) | `socios` | 5221 |
| 3 | Vehículos | `vehiculos` | 5222 |
| 3 | Equipos autónomos | `equipos` | 5223 |
| 3 | Personal y sitio público | `personal` | 5224 |
| 3 | Cierre de la tanda 3 | `tanda3` | 5220 |
| 4 | Salidas | `salidas` | 5231 |
| 5 | Cierre | `cierre` | 5241 |
| 6 | Esquema | `esquema` | 5251 |

## 5. Código sin uso, a borrar en la sesión de su módulo

Al cierre de la tanda 5 no queda nada de esta lista: se borró en la sesión de cada módulo o en el cierre.

- `SancionService` y `AnimalService`: sin registrar y sin referencias.
- `Salidas/Components/Seguro.razor` y `Deposito/MaterialesVista.razor` (ruta que nadie enlaza).
- `Data/ViewModels/Personal/ComunicacionViewModel.cs` (borrado en la tanda 2).
- `IImagenService` inyectado sin uso en `BomberoService`, `CobradorService` y `ComisionDirectivaService`.
- Métodos sin llamadores en `PagoService`, `SaldoSocioService`, `EquipoAutonomoService` y `BomberoService` (`CambiarEstado`, `BorrarBombero`).

## 6. Errores de funcionamiento encontrados

Todos están leídos en el código y verificados contra el archivo, salvo el de Vehículos. **Ninguno está reproducido en el navegador.** No se corrigen antes del refactor: sirven de lista de control para las pruebas de punta a punta de cada módulo, y se corrigen ahí.

| Dónde | Qué pasa |
|---|---|
| Cobranza | `RegistrarPago.razor:116` crea el pago sin cobrador, y `PagoService.cs:150` busca el cobrador con id 0, que lanza una excepción: registrar un pago falla siempre. Las observaciones tampoco se envían |
| Salidas, al editar | `SalidasMapper.cs:621` no carga las fuerzas intervinientes (línea comentada) y `SalidaService.cs:313` borra las que no llegan: editar una salida las elimina |
| Salidas | Damnificados y vehículos afectados no se guardan (mapeo y sincronización comentados). Al editar móviles se guardan solo chofer, móvil y kilómetros de llegada (`SalidaService.cs:160`) |
| Partes de vehículo | `EditarParteVehiculo.razor:339` avisa "editada exitosamente" sin llamar al servicio |
| Equipos autónomos | Editar descarta las fechas de prueba hidráulica (`EquipoAutonomoService.cs:47`) |
| Reportes | Los filtros de fecha son `static` (`InfoChoferes.razor:103`): se comparten entre todos los usuarios |
| Socios | Dos métodos de `SaldoSocioService` calculan el saldo con el signo opuesto (`:88` y `:187`). **Decisión:** no se toca en este plan. El cálculo del saldo se hizo de apuro y sin revisión, y se revisa completo en otra etapa. La sesión de Socios lo lleva al patrón sin cambiar lo que calcula |
| Pagos | Aprobar o rechazar un pago no registra quién lo hizo (`PagoService.cs:285`). **Decisión:** se registra, pero recién en la tanda 6. `ConfirmadoPor` apunta a una ficha de comisión directiva, y la pantalla la usan secretaría y administrador, que pueden no tener esa ficha |
| Personal | Buscar por número de legajo o de documento no devuelve nada: filtra primero por nombre y después por número sobre ese resultado (`Personal.razor:480`) |
| Ascensos | `UsuarioService.cs:262` cambia el grado sin generar un ascenso. **Regla decidida:** el grado no se edita desde Usuarios; un ascenso se hace solo por el módulo de Ascensos. Toda ficha de bombero nace con el grado más bajo (`Aspirante`) y cada cambio se carga como un ascenso, que funciona como bitácora. La sesión del piloto quita el grado del alta y de la edición de la ficha en Usuarios (`UsuarioEditar.razor` y `UsuarioService.GuardarFichaDeBomberoAsync`). Un ascenso sube un grado por vez, como en la realidad. Los bomberos ya cargados también arrancan en el grado más bajo y cargan sus ascensos a mano. En el backup de producción del 10 de diciembre de 2026 los 77 bomberos ya están en `Aspirante` y no hay ningún ascenso cargado, así que no hace falta migración de datos. Si antes del piloto alguien cambia un grado desde Usuarios, hay que decidir si se vuelve atrás con una migración de datos |
| Incidentes | Si cambia el encargado de un móvil o de una dependencia, el anterior conserva la autoridad sobre los incidentes sin resolver y el nuevo no la tiene. **Regla decidida:** los pendientes pasan al encargado nuevo. Se resuelve al alinear Incidentes, al cierre de la tanda 1: la autoridad se comprueba contra el encargado actual del móvil o de la dependencia, sin cambio de esquema. Lo mismo vale para las tareas derivadas a una dependencia: las pendientes pasan a su encargado nuevo |
| Incidentes | Se puede aprobar o rechazar un incidente con tareas derivadas sin terminar, y esas tareas quedan congeladas. **Regla decidida:** el servicio no deja resolver un incidente mientras tenga tareas abiertas; cada encargado cierra las suyas. Se resuelve al alinear Incidentes, al cierre de la tanda 1 |
| Sanciones | Una sanción de tipo baja no cambia el estado del bombero. **Regla decidida:** al registrarla, el servicio pasa al bombero a estado `Baja` en la misma operación. La sanción no toca el acceso: deshabilitar al usuario queda a decisión del administrador en Usuarios, hasta que el PO defina otra cosa |
| Vehículos | Editar una embarcación la convertía en móvil (`VehiculoEditar.razor:277`): reproducido en la tanda 3. Además, cambiar el tipo borraba la unidad y la creaba de nuevo, lo que se llevaba sus salidas por el borrado en cascada |

Ya conocidos, anotados el 13 de agosto y sin corregir: Enter en un DatePicker envía el formulario, y un cobrador no admite más de una zona. (El rescate de persona y la grilla de Pagos se corrigieron en las tandas 4 y 3.)

**Corregidos en la tanda 1:** Partes de vehículo (editar guarda), Ascensos (el grado no se edita desde Usuarios y un ascenso sube un grado por vez), Sanciones (una baja pasa al bombero a estado Baja) y las dos reglas de Incidentes (la autoridad es del encargado actual; no se resuelve con tareas abiertas, entendidas como las que están sin revisar o en proceso).

**Corregidos en Vehículos (tanda 3):** editar una embarcación ya no la convierte en móvil, y el tipo de una unidad cambia en la misma fila, sin borrarla: conserva su id, su foto, su encargado y su historia. Un móvil que figura en salidas, movimientos de materiales o tiene un equipo de comunicación no pasa a ser embarcación. También se puede vaciar un campo y quitar el encargado, que antes se conservaban.

**Corregidos en Fuerzas intervinientes (tanda 2):** borrar una fuerza que figura en una salida tiraba una excepción sin aviso y la pantalla dejaba de responder hasta recargar; ahora el servicio lo rechaza con un mensaje. Se aceptaban nombres repetidos (" eden " con "Eden" cargada); ahora el servicio los rechaza sin distinguir mayúsculas ni espacios en los extremos.

**Corregidos en Brigadas (tanda 2):** un alta con nombre repetido mostraba el error crudo de EF y después ninguna brigada se podía guardar, ni con un nombre válido, hasta recargar la página (el contexto compartido conservaba la entidad que falló). Ahora el servicio lo rechaza con un mensaje y cada operación usa su propio contexto.

**Corregidos en Reportes y Depósito (tanda 2):** los filtros de fecha de Choferes dejaron de ser `static`: cada persona tiene los suyos. En Depósito, editar un material ya no pisa un stock que cambió mientras el formulario estaba abierto.

**Corregidos en Equipos autónomos (tanda 3):** editar un equipo descartaba las fechas de prueba hidráulica; ahora las guarda, sin pisar las que un movimiento cambió mientras el formulario estaba abierto.

**Corregidos en Personal y sitio público (tanda 3):** buscar por legajo o por documento encuentra a la persona. La página pública Cuerpo activo dejó de cortar la conexión al abrirse: con los 77 bomberos de la copia de producción, el estado que la página manda del primer render al circuito pasaba los 32 KB que admite un mensaje del circuito, y las pestañas Reserva, Comisión directiva y Aspirantes no respondían.

**Corregidos en Salidas (tanda 4):** editar una salida fallaba siempre: al abrirla no se cargaban el encargado ni quien llenó la planilla, y guardar rompía la clave del encargado (las fuerzas intervinientes no llegaban a borrarse porque la edición se deshacía). Ahora la edición carga y sincroniza todas las listas, y conserva el seguro. El alta no guardaba los damnificados, el receptor, el piso y departamento, ni el móvil en el que fue cada bombero; ahora se guardan. La lista abría todo rescate como rescate de persona, y un rescate de persona no se podía guardar porque la pestaña de datos específicos no tenía sus campos. La lista abría la edición de incendios, rescates y servicios especiales en una ruta que no existía. **Siguen como antes**, porque la base exige columnas que el formulario no pide: los servicios especiales de falsa alarma, retirado de óbito, suministro de agua y colocación de driza no se pueden guardar; materiales peligrosos exige los detalles de "otras acciones" aunque no se marque "otra", y capacitación, los campos "otro" aunque no se elija "otro". Se resuelve en la tanda 6, con las columnas que admitan vacío, o con los campos en el formulario. **Sigue sin guardarse:** los vehículos afectados. El modelo no tiene cómo asociar a la salida un vehículo sin ocupantes (`VehiculoAfectado` no tiene `SalidaId`): va a la tanda 6.

**Corregidos en Socios (tanda 3):** registrar un pago en Cobranza fallaba siempre (salía sin cobrador); ahora el pago es de la ficha de cobrador de quien tiene la sesión, y las observaciones se guardan. La grilla de Pagos muestra el estado y el tipo en español (`EstadoPago` y `TipoPagoSocio` no tenían `Display`). Los imprimibles ya no muestran un documento vacío sin aviso si falla la carga. Editar un socio muestra la dirección guardada, que antes se veía vacía, y la tabla de pagos pendientes pagina cuando hay más de cinco: antes escondía el paginador y no se llegaba a los demás. El cálculo del saldo se movió sin cambios: el de los 1100 socios de la copia de trabajo dio igual antes y después. Para la revisión del saldo: el primer movimiento de cuota y de estado de un alta usa la hora local (`DateTime.Now`) y los siguientes, UTC (`DateTime.UtcNow`), como antes; de los dos métodos con el signo opuesto de la fila de Socios, el de `ObtenerResumenSaldoAsync` no tenía llamadores y se borró (sección 5).

### 6.1 Preguntas para el PO

Reglas de negocio sin definir. Una sesión de módulo no las inventa: aplica lo indicado y deja la pregunta abierta.

- **Sanciones:** ¿una baja por sanción le quita el acceso al usuario? Mientras tanto, lo decide el administrador en Usuarios.
- **Sanciones y Ascensos:** ¿se puede sancionar o ascender a un bombero que está de baja, en reserva o fallecido? Mientras tanto, los formularios muestran a todos los bomberos.
- **Sanciones:** ¿una sanción de tipo Baja sobre un bombero fallecido tiene sentido, o se rechaza? Mientras tanto, se registra sin cambiar su estado.
- **Ascensos:** ¿la fecha de un ascenso puede ser anterior a la del ascenso anterior del mismo bombero? Mientras tanto, no se controla.
- **Dependencias:** ¿el encargado tiene que ser un bombero en actividad, y puede haber dos dependencias con el mismo nombre? Mientras tanto, el encargado puede ser cualquier bombero y el nombre no se controla, como antes.
- **Comunicaciones:** ¿un equipo que no está activo (en reparación, de baja o en stock) puede seguir asignado a un bombero o a un móvil? Hay equipos en reparación asignados. Mientras tanto, la pantalla ofrece asignar solo un equipo activo, pero conserva y muestra la asignación de los demás.
- **Vehículos:** ¿una unidad puede cambiar de móvil a embarcación, o al revés? El formulario lo permitía. Mientras tanto se permite sin borrar la unidad, salvo un móvil que figura en salidas, movimientos de materiales o tiene un equipo de comunicación.
- **Depósito:** ¿qué movimientos descuentan stock? Hay materiales que no se descuentan. La pantalla anterior trataba el movimiento de entrada y salida como una salida, y el servicio no le movía el stock. Mientras tanto se conserva lo del servicio: `RegistrarMovimientoAsync` de `FireForce.Core/Services/Deposito/DepositoService.cs` no mueve el stock en una entrada y salida.
- **Listados impresos de socios:** ¿qué socios salen en cada uno, según su estado? La lista de socios excluye a los inactivos e incluye a los suspendidos, aunque el botón dice "Solo activos" (`ListaDeSocios.razor:707`). La lista de cobranza anual no excluye a nadie (`ListaCobranzaAnualSocios.razor:317`). Los bonos excluyen a los inactivos (`BonosSocio.razor:393`). Mientras tanto, la sesión conserva cada filtro como está.
- **Incidentes:** ¿el encargado puede aprobar un incidente que reportó él mismo y otorgarse firmas? Mientras tanto, el servicio lo permite.
- **Incidentes:** si un móvil se queda sin encargado, ¿quién resuelve sus incidentes pendientes? Mientras tanto, conserva la autoridad el encargado que tenía el incidente.
- **Legajo:** ¿qué tiene que mostrar la pantalla?
- **Brigadas:** ¿el encargado de una brigada puede figurar también como integrante? La pantalla nunca lo ofreció como candidato, y el servicio ahora rechaza agregarlo, pero cambiar el encargado a alguien que ya la integra se permite, como antes. Mientras tanto, queda así.
- **Brigadas:** ¿un bombero de baja, en reserva o fallecido puede ser encargado o integrante? Mientras tanto, los selectores muestran a todos los bomberos, como antes.
- **Cobranza:** ¿quién usa la pantalla y a qué cobrador se le atribuye el pago? La pantalla es solo para administradores, pero un pago en efectivo necesita un cobrador. Mientras tanto, el pago es de la ficha de cobrador de quien tiene la sesión, y si no tiene una, el servicio lo rechaza con un aviso.
- **Licencias:** ¿hay que adjuntar un certificado médico a una licencia por razones de salud, y es obligatorio? El formulario mostraba un adjunto que no guardaba nada y se quitó. Mientras tanto, no se adjunta nada.
- **Licencias:** ¿una licencia pendiente que no se aprobó antes de su primer día se rechaza sola, y con qué motivo? Mientras tanto, se rechaza sin motivo, como hacía el servicio anterior.
- **Licencias:** ¿un bombero puede tener dos licencias que se superponen? Mientras tanto, no se controla.
- **Licencias:** ¿qué bomberos pueden pedir licencia según su estado (de baja, en reserva, fallecido)? Mientras tanto, el formulario muestra a todos.
- **Licencias:** ¿hay una duración máxima por tipo de licencia? Mientras tanto, no se controla.
- **Equipos autónomos:** ¿un equipo dado de baja puede volver a moverse? Mientras tanto, se permite cualquier movimiento salvo desde prueba hidráulica, que solo admite la baja o la vuelta al stock, como antes.
- **Equipos autónomos:** ¿el número de serie se puede repetir? Mientras tanto, no se controla.
- **Salidas:** ¿la falsa alarma, el retirado de óbito, el suministro de agua y la colocación de driza piden datos propios (los detalles, el establecimiento, el lugar)? ¿Los detalles de "otra" acción en materiales peligrosos y los "otro" de capacitación son obligatorios cuando se elige esa opción? Mientras tanto, todos son opcionales y el formulario no los pide en esos cuatro servicios.
- **Depósito:** el código de un material nuevo se genera con su número, y uno editado a mano puede coincidir con el que toca. ¿Se renumera, se saltea o se prohíbe editar el código con ese formato? Mientras tanto, el alta avisa y no guarda; la siguiente genera otro código.
- **Sitio público:** ¿los aspirantes se muestran también en la pestaña Cuerpo activo, además de en la suya? Hoy aparecen en las dos, y el número de cada pestaña los cuenta dos veces. Mientras tanto, queda así.

### 6.2 Fuera de este plan

Temas que quedan para etapas propias. Las sesiones del refactor no los resuelven.

- **Migración a PostgreSQL**, y con ella la forma de guardar los enums.
- **Auditoría general del sistema:** una tabla con quién hizo cada acción. De este plan solo entra la columna de autoría de los pagos, en la tanda 6; los demás servicios lo dejan en el registro (log).
- **Cálculo del saldo de los socios:** revisión completa.
- **Configuración del sistema:** no existe una tabla de configuraciones. El tope de firmas de un incidente varía y va ahí; hasta entonces queda fijo en 100, en el DTO de la resolución (lo validan la pantalla y el servicio).

## 7. Verificación de cada sesión

El proyecto no tiene tests. Cada sesión cierra con estos pasos:

1. Compilar con `dotnet build`, sin advertencias nuevas.
2. Buscar en el módulo: en los `.razor`, ningún `IDbContextFactory`, `DbContext`, `FireForce.Data`, `ToListAsync`, `.Include(` (desde la tanda 5, `_Imports.razor` ya no da los `using` de EF ni de `FireForce.Data`, así que una pantalla que los necesite no compila); cada `catch` de una pantalla usa `ErrorInesperado`; en el servicio, la interfaz y los DTO, ningún `using` de UI ni de `FireForce.Client` (`IUsuarioActual` está en `FireForce.Shared.Services`).
3. Probar el módulo de punta a punta en el navegador integrado, con la app en el puerto de la sesión y contra su copia de `bomberos2`: un alta, una edición, un envío inválido que frene el formulario y otro que frene el servicio. Corregir los errores que salgan, incluidos los de la sección 6 que correspondan al módulo.
4. Confirmar que el esquema no cambió con `dotnet ef migrations has-pending-model-changes --project FireForce.Data --startup-project FireForce.Core` (`.\scripts\sesion.ps1 pendientes <nombre>` lo corre contra la copia de la sesión).
5. Pedir una revisión adversarial del diff antes del PR a Gemini 4 Neon (High), con el conector Gemini Sidekick (`gemini-4-neon-high`), en modo de solo lectura. El encargo lleva el diff y los requisitos con su texto original, porque Gemini no ve la conversación. Reproducir cada hallazgo antes de corregirlo.

## Origen de los datos

El análisis leyó completos `CLAUDE.md`, `Program.cs` e Incidentes, y los demás módulos (24.500 líneas de `.razor` y 6.200 de servicios) con una rúbrica fija y evidencia por archivo y línea. Los tamaños son estimaciones por lectura. Los números de línea corresponden a `master` en `46e16510`.
