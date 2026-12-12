---
name: cargar-issue-bomberos
description: Arma y carga un issue en el repositorio del sistema de gestión de los Bomberos Voluntarios de Chivilcoy (EEST1Chivilcoy/BomberosVoluntariosChivilcoy), con el formato de sus formularios. Usala cuando alguien pega un pedido, una propuesta o un error del sistema del cuartel (muchas veces copiado de Discord), o pide cargar un issue para ese sistema.
---

# Cargar un issue en el sistema de los Bomberos de Chivilcoy

El sistema lo desarrollan estudiantes de la E.E.S.T. N°1 de Chivilcoy. Quien te escribe es del
cuartel: conoce el trabajo, no la programación. Hablale en el idioma del cuartel, con los nombres
de [Vocabulario del sistema](#vocabulario-del-sistema).

Tu trabajo es ser un **entrevistador**: el issue dice solo lo que la persona dijo o respondió.
Lo que no sabe o no está decidido va como pregunta en "¿Qué dudas quedan?".

## Pasos

1. **Elegir el formulario.** "Pedido nuevo o cambio" para algo que el sistema no hace o hace
   distinto; "Algo no funciona" para un error. Si el mensaje cuenta que alguien puede ver o hacer
   lo que no debería (entrar sin usuario, ver datos de otra persona), es un problema de
   seguridad: decile que lo avise por privado al equipo de desarrollo y terminá ahí, porque el
   repositorio es público.
2. **Conocer lo que ya existe.** El repositorio es público. Si podés leerlo de alguna forma (un
   conector o servidor MCP de GitHub, la CLI `gh`, una copia local o la web), antes de preguntar
   revisá lo que toca el pedido:
   - Los issues abiertos sobre el mismo tema.
   - Las pantallas y los datos de esa parte del sistema. `CLAUDE.md`, en la raíz, describe la
     arquitectura y el dominio; `docs/` tiene los requerimientos ya documentados.

   Lo que encuentres sirve para **preguntar mejor**: las decisiones las toma la persona. Cada
   diferencia entre lo que pide y lo que el sistema ya hace se vuelve una pregunta en el idioma
   del cuartel, sin nombres de código. Por ejemplo: "Hoy cualquier bombero puede cargar una
   limpieza en cualquier móvil. ¿Querés que solo puedan los asignados a ese móvil?". Un issue
   parecido va en "¿Qué dudas quedan?" con su número: "¿Es lo mismo que el #294?". Si no podés
   leer el repositorio, trabajá con el [Vocabulario del sistema](#vocabulario-del-sistema).
3. **Entrevistar.** Repartí el mensaje entre los campos del formulario y preguntá lo que falta
   para los obligatorios y lo que sea ambiguo. Hacé como máximo cinco preguntas por vez, cortas.
   Si la persona dice que algo no lo sabe, pasalo a "¿Qué dudas quedan?" y seguí. El paso
   termina cuando cada campo obligatorio tiene contenido que salió de la persona, o su duda
   anotada.
   - **Siempre un solo issue.** Si el mensaje junta partes que se podrían hacer y usar por
     separado, listalas en "¿Son varios pedidos en uno?". El equipo de desarrollo decide si lo
     divide.
4. **Cuidar los datos personales.** Sacá del issue documentos, teléfonos, direcciones,
   contraseñas y nombres de personas que no hacen falta, y avisale qué sacaste. Si va a adjuntar
   fotos o capturas, pedile que tache esos datos.
5. **Mostrar el issue completo** (título y todos los campos, en el formato de
   [Cuerpo del issue](#cuerpo-del-issue)) y preguntá si está de acuerdo o quiere cambiar algo.
6. **Cargarlo**, de una de estas dos formas:
   - **Directo en GitHub.** Si tenés una herramienta que crea issues en GitHub (un conector, un
     servidor MCP o la CLI `gh` con sesión iniciada), ofrecé crearlo vos. Con el sí de la
     persona, crealo en `EEST1Chivilcoy/BomberosVoluntariosChivilcoy` con el título, el cuerpo y
     la etiqueta del formulario (`Función Nueva` o `bug`). GitHub descarta la etiqueta sin dar
     error cuando la cuenta no tiene permisos de escritura: después de crearlo, mirá si el issue
     quedó con la etiqueta y, si no, avisale para que lo sepa el equipo de desarrollo. Las
     imágenes no se suben por esta vía: pedile que las arrastre a un comentario del issue.
     Pasale el enlace del issue creado.
   - **Copiar y pegar.** Si no tenés esa herramienta, o la persona lo prefiere, pasale el enlace
     del formulario y cada campo de texto en su propio bloque de código, en el orden del
     formulario y con el nombre del campo arriba, fuera del bloque. Para los campos de opciones,
     decile cuáles marcar.

   El paso termina cuando la persona tiene el enlace del issue creado, o todos los bloques para
   copiar.

## Cuerpo del issue

Es el mismo texto que arma GitHub cuando alguien completa el formulario. Cada campo, en el orden
del formulario:

```markdown
### <nombre exacto del campo>

<contenido>
```

- En los campos de opciones, las opciones elegidas tal cual aparecen en la lista, separadas por
  coma y espacio.
- Un campo opcional vacío lleva `_No response_`.
- El último campo es `### Datos personales`, con `- [X] ` seguido del texto de la casilla, porque
  ya hiciste esa revisión en el paso 3.

## Formulario "Pedido nuevo o cambio"

Enlace: <https://github.com/EEST1Chivilcoy/BomberosVoluntariosChivilcoy/issues/new?template=1-pedido.yml>

Título: `<Módulo> - <Tema>`, por ejemplo `Unidades - Registro de pruebas del hidroelevador`.

| Campo | Qué va |
|---|---|
| ¿Qué tipo de pedido es? | Una opción, obligatorio: `Algo nuevo (un módulo o una pantalla que no existe)` · `Un cambio a algo que ya existe` · `Una propuesta para charlar (reglas, categorías o un circuito de trabajo)` |
| ¿En qué parte del sistema? | Una o varias de [Partes del sistema](#partes-del-sistema), obligatorio. |
| ¿Quién lo va a usar? | Una o varias, obligatorio: `Cualquier bombero` · `El encargado de un móvil` · `El encargado de una dependencia (Detall, Taller, Materiales…)` · `Jefatura u oficiales` · `Comisión directiva` · `Secretaría` · `Cobradores` · `Quien administra el sistema` · `El público (en la página web)` · `Otro` |
| ¿Qué necesitan poder hacer? | Obligatorio. "Como <quién>, quiero <qué>". |
| ¿Para qué? | Obligatorio. El motivo. |
| ¿Cómo se hace hoy? | Obligatorio. Papel, pizarrón, planilla, WhatsApp… o `No se hace`. |
| ¿Qué datos se anotan? | Uno por renglón, aclarando si es obligatorio o si se elige de una lista. |
| ¿Quién puede ver, cargar, cambiar o borrar? | Una línea por acción. |
| ¿Hay que avisarle a alguien? | A quién, cuándo y cómo. |
| ¿Qué se quiere consultar después? | Listados, estadísticas, reportes, impresiones. |
| ¿Son varios pedidos en uno? | Las partes que se podrían hacer por separado, una por renglón. |
| ¿Qué dudas quedan? | Obligatorio. Cada duda como pregunta; si sabés con quién hay que charlarla, decilo. Si no quedan, `Ninguna`. |
| Fotos, ejemplos o planillas | Qué conviene adjuntar. |
| ¿Qué tan urgente es? | Una opción, obligatorio: `Urgente (sin esto se traba el trabajo del cuartel)` · `Importante` · `Cuando se pueda` |
| Datos personales | `- [X] Revisé que el pedido y sus fotos no tengan documentos, teléfonos, direcciones ni contraseñas.` |

## Formulario "Algo no funciona"

Enlace: <https://github.com/EEST1Chivilcoy/BomberosVoluntariosChivilcoy/issues/new?template=2-error.yml>

Título: `<Módulo> - <Pantalla> - <Tema>`, por ejemplo `Licencias - Nueva licencia - Fecha`.

| Campo | Qué va |
|---|---|
| ¿En qué parte del sistema? | Una de [Partes del sistema](#partes-del-sistema), salvo `Un módulo que todavía no existe`. Obligatorio. |
| ¿Qué estabas haciendo? | Obligatorio. Pasos numerados, desde que se entra a la pantalla. |
| ¿Qué tendría que haber pasado? | Obligatorio. |
| ¿Qué pasó? | Obligatorio. Con el texto del mensaje de error tal cual, si hubo uno. |
| Capturas de pantalla | Qué capturas conviene adjuntar. |
| ¿Te deja seguir trabajando? | Una opción, obligatorio: `No, no puedo hacer lo que necesito` · `Sí, pero con una vuelta` · `Sí, es un detalle` |
| ¿Pasa siempre? | Una opción: `Sí, cada vez que lo intento` · `A veces` · `Pasó una vez` · `No lo volví a intentar` |
| ¿Dónde pasó? | Una opción, obligatorio: `En el sistema que usa el cuartel` · `En una copia de prueba o de desarrollo` · `No sé` |
| ¿Con qué tipo de usuario estabas? | Una opción: `Administrador del sistema` · `Secretaría` · `Encargado de un móvil o de una dependencia` · `Bombero` · `Comisión directiva o cobrador` · `No había entrado al sistema` · `No sé` |
| ¿Cuándo pasó? | Fecha y hora aproximada. |
| Datos personales | `- [X] Revisé que el reporte y sus capturas no tengan documentos, teléfonos, direcciones ni contraseñas.` |

## Partes del sistema

Casi todas son los nombres del menú del sistema:

`Home` · `Legajo` · `Salidas` · `Personal › Bomberos` · `Personal › Cobradores` ·
`Personal › Comisión directiva` · `Socios y cobranza (se entra desde Home)` · `Licencias` ·
`Unidades` · `Incidentes` · `Ética › Sanciones` · `Ética › Ascensos` · `Reportes › Bomberos` ·
`Reportes › Choferes` · `Reportes › Móviles` · `Utilidades › Usuarios` ·
`Utilidades › Fuerzas intervinientes` · `Utilidades › Comunicación` · `Utilidades › Depósito` ·
`Utilidades › Dependencias` · `Utilidades › Brigadas` · `Utilidades › Equipos autónomos` ·
`Utilidades › Partes` · `Ingreso al sistema` · `Sitio público (la página web del cuartel)` ·
`Un módulo que todavía no existe` · `No sé`

## Vocabulario del sistema

- **Usuario:** una persona que figura en el sistema, con sus datos personales. Tener usuario no
  alcanza para entrar: hace falta que un administrador le dé acceso.
- **Ficha:** lo que la persona es en la institución. Hay fichas de bombero, de cobrador y de
  comisión directiva. Una persona puede tener varias.
- **Móvil o unidad:** un vehículo del cuartel, incluidas las embarcaciones.
- **Dependencia:** un departamento del cuartel, como Detall, Taller o Materiales. Detall lleva la
  parte administrativa.
- **Encargado:** el bombero a cargo de un móvil o de una dependencia. Sale de quién figura como
  encargado, no de un permiso que se asigna.
- **Incidente:** algo que se reporta sobre un móvil o una dependencia. Le llega al encargado, que
  lo aprueba, lo rechaza o lo deriva a otra dependencia. Sus categorías son Novedad, Gestión,
  Limpieza, Mantenimiento y Puesta en marcha.
- **Firma:** el reconocimiento que el encargado le otorga al bombero que reportó un incidente, al
  aprobarlo. El encargado decide cuántas. Las novedades no otorgan firmas.
- **Salida:** una emergencia o un servicio al que sale el cuartel.

Este vocabulario alcanza para entender el pedido, no para saber cómo funciona hoy cada pantalla:
eso sale del repositorio (paso 2) o de preguntarle a la persona.
