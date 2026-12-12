<img align="right" width="100" height="100" src="https://i.imgur.com/FfLsdB7.png" alt="Escudo de los Bomberos Voluntarios de Chivilcoy">

# Bomberos Voluntarios de Chivilcoy 🚒

Sistema de gestión de los Bomberos Voluntarios de Chivilcoy, desarrollado como práctica
profesionalizante por estudiantes de la **Escuela de Educación Secundaria Técnica N°1 "Mariano
Moreno" de Chivilcoy**.

![Despliegue](https://github.com/EEST1Chivilcoy/BomberosVoluntariosChivilcoy/actions/workflows/master_bomberos.yml/badge.svg)
![Sitio](https://img.shields.io/website-up-down-green-red/https/bomberos.azurewebsites.net)
![Issues abiertos](https://img.shields.io/github/issues/EEST1Chivilcoy/BomberosVoluntariosChivilcoy.svg)

El sistema está en uso en el cuartel. Cubre:

- **Salidas:** las emergencias y los servicios, con su planilla de intervención para imprimir.
- **Personal:** bomberos, comisión directiva y cobradores, con su legajo, licencias, sanciones y
  ascensos.
- **Socios y cobranza:** socios, pagos, zonas de cobro y los listados para imprimir.
- **Unidades:** la flota del cuartel (móviles y embarcaciones) y los vehículos afectados en las
  salidas.
- **Incidentes:** novedades, limpiezas, mantenimientos y puestas en marcha de móviles y
  dependencias, con las firmas que otorga cada encargado.
- **Reportes:** historial de bomberos, de choferes y de móviles.
- **Utilidades:** dependencias, depósito, brigadas, comunicaciones, equipos autónomos, fuerzas
  intervinientes y partes.
- **Usuarios:** cada persona tiene un usuario y una ficha por cada rol que cumple. Se ingresa con
  el documento y una contraseña, o con la cuenta institucional de Microsoft, y los usuarios
  administrativos usan segundo factor.
- **Sitio público:** la página del cuartel, con su historia, el cuerpo activo y los datos de
  contacto.

## Pedidos y errores

Los pedidos de funciones nuevas y los errores se cargan como
[issues](https://github.com/EEST1Chivilcoy/BomberosVoluntariosChivilcoy/issues/new/choose), con
uno de estos formularios:

- **Pedido nuevo o cambio:** algo que el sistema no hace, o que hace distinto de como lo necesita
  el cuartel.
- **Algo no funciona:** un error, un mensaje raro o algo que el sistema hace mal.

La [guía para cargar issues](docs/como-cargar-issues.md) explica cómo completarlos y qué hace
bueno a un pedido. Para ordenar un mensaje suelto (por ejemplo, uno copiado de Discord) con un
asistente de IA, usá la skill [`cargar-issue-bomberos`](docs/skills/cargar-issue-bomberos/SKILL.md):
el asistente hace las preguntas que faltan y crea el issue, o te da cada campo para copiar en el
formulario. Las etiquetas de módulo, tipo y urgencia se ponen solas al abrir el issue.

> **Importante:** el repositorio es público. No cargues documentos, teléfonos, direcciones ni
> contraseñas. Si encontrás un problema de seguridad, avisale por privado al equipo de desarrollo
> en lugar de abrir un issue.

## Tecnologías

- **.NET 8** con **Blazor Server** y **Ant Design Blazor** para la interfaz.
- **Entity Framework Core** con **MySQL** (proveedor Pomelo).
- **ASP.NET Core Identity** para usuarios y contraseñas, y **Microsoft Entra ID** para el ingreso
  con la cuenta institucional.
- **Azure App Service** para producción, con despliegue desde GitHub Actions.

La solución tiene cuatro proyectos:

| Proyecto | Contenido |
|---|---|
| `FireForce.Core` | El host web y proyecto de inicio: configuración, ingreso al sistema y servicios propios del host. |
| `FireForce.Client` | La interfaz (páginas y componentes de Blazor) y la mayoría de los servicios de dominio. |
| `FireForce.Data` | El modelo de datos, el `DbContext` y las migraciones. |
| `FireForce.Shared` | Enums, DTOs y extensiones que usan los demás proyectos. |

## Ejecutar en desarrollo

Para levantar el sistema necesitás el [SDK de .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0)
y una base MySQL 8.

1. Guardá la cadena de conexión en los *user secrets* del proyecto de inicio:

   ```bash
   dotnet user-secrets set "ConnectionString" "Server=localhost;Database=bomberos;User=USUARIO;Password=CONTRASENA;" --project FireForce.Core
   ```

   Reemplazá `USUARIO` y `CONTRASENA` por los de tu base local.

2. Ejecutá el sistema:

   ```bash
   dotnet run --project FireForce.Core
   ```

   La aplicación queda en `https://localhost:7183`. Al arrancar aplica sola las migraciones
   pendientes. Para recargar los cambios mientras programás, usá
   `dotnet watch run --project FireForce.Core`.

3. Ingresá con el documento `10000000`, el administrador de desarrollo, y la contraseña que
   figura en `Login:ContrasenaDeDesarrollo` de `FireForce.Core/appsettings.Development.json`. Con
   esa misma contraseña podés entrar con el documento de cualquier persona de la base que no
   tenga una contraseña propia.

El administrador y las contraseñas de desarrollo se crean solo cuando la base está en `localhost`
o en el contenedor de Docker. Si apuntás a una base compartida, no se siembra nada.

Si tenés Docker, `docker compose up` levanta la base y el sistema juntos, en
`http://localhost:5000`.

## Cambiar el modelo de datos

El modelo vive en `FireForce.Data`, pero el proyecto de inicio es `FireForce.Core`, así que los
comandos de Entity Framework llevan los dos:

```bash
dotnet ef migrations add NOMBRE_DE_LA_MIGRACION --project FireForce.Data --startup-project FireForce.Core
```

> **Cuidado:** la base de producción tiene datos reales y las migraciones se aplican solas al
> desplegar. Revisá siempre la migración generada. Si renombra, cambia tipos o mueve datos,
> agregale el SQL que transforma los datos existentes antes de mergear.

## Contribuir

1. Trabajá en una rama propia y abrí un pull request contra `master`.
2. Antes de programar, leé [`CLAUDE.md`](CLAUDE.md): describe la arquitectura, las convenciones de
   código (en español, PascalCase, la lógica en los servicios, validación en el formulario y en el
   servicio) y las trampas conocidas del modelo.
3. Para tocar el sitio público, seguí el
   [sistema de diseño del sitio público](docs/design-system-sitio-publico.md).

> **Importante:** cada merge a `master` se despliega solo en producción.

## Documentación

- [`CLAUDE.md`](CLAUDE.md): arquitectura, convenciones y cómo está armado el ingreso al sistema.
- [Cómo cargar un issue](docs/como-cargar-issues.md) y la skill
  [`cargar-issue-bomberos`](docs/skills/cargar-issue-bomberos/SKILL.md).
- [Sistema de diseño del sitio público](docs/design-system-sitio-publico.md).
- [Requerimiento del módulo de Incidentes](docs/incidentes-requerimiento.md).
