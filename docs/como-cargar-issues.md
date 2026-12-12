# Cómo cargar un issue

Los pedidos y los errores del sistema se cargan como *issues* en GitHub, con un formulario que
ordena la información. Así el equipo de desarrollo, y el asistente de IA cuando ayuda, entienden
lo mismo que quiso decir quien lo cargó.

Hay dos formularios:

| Formulario | Cuándo usarlo |
|---|---|
| **Pedido nuevo o cambio** | El sistema no hace algo que el cuartel necesita, lo hace distinto, o hay una propuesta para charlar (reglas, categorías, un circuito de trabajo). |
| **Algo no funciona** | Aparece un error, un mensaje raro, o el sistema hace mal algo que ya debería hacer bien. |

> **Importante:** el repositorio es público. Nunca pongas documentos, teléfonos, direcciones ni
> contraseñas, y tachá esos datos en las fotos. Si un error deja ver o hacer algo a quien no
> debería, no lo cargues como issue: avisale por privado al equipo de desarrollo.

## Cargar un issue

Para cargar un issue necesitás una cuenta de GitHub.

1. Abrí la página de
   [issues nuevos](https://github.com/EEST1Chivilcoy/BomberosVoluntariosChivilcoy/issues/new/choose).
   GitHub muestra los dos formularios.
2. Elegí el formulario y tocá **Get started**.
3. Escribí el título: el módulo y el tema, por ejemplo
   `Unidades - Registro de pruebas del hidroelevador`.
4. Completá los campos. Los que tienen asterisco son obligatorios.
5. Tocá **Create**. El issue queda publicado con su número.

No hace falta poner etiquetas. Al abrirse el issue, el repositorio le pone las que corresponden
según lo que elegiste en el formulario:

| Etiqueta | Cuándo |
|---|---|
| `Módulo: …` | Una por cada parte del sistema elegida, agrupadas como en el menú (todas las de Personal van a `Módulo: Personal`, por ejemplo). |
| `Función Nueva`, `Mejora` o `Pregunta` | Según el tipo de pedido: algo nuevo, un cambio o una propuesta para charlar. |
| `bug` | Los errores. |
| `Prioritario` | Un pedido urgente, o un error que no deja seguir trabajando. |

El equipo de desarrollo agrega después las que necesitan conocer el sistema por dentro, como
`Frontend`, `Backend` o `Migración de datos`.

## Escribir un buen pedido

Un pedido sirve cuando alguien que no estuvo en la charla lo puede leer y hacer. Lo que más ayuda:

- **El para qué.** "Quiero anotar las pruebas" se puede hacer de muchas formas; "para saber si la
  unidad está en condiciones sin preguntarle a nadie" dice cuál conviene.
- **Cómo se hace hoy.** Si hoy se usa un pizarrón o un cuaderno, una foto vale más que una
  descripción: muestra qué datos se anotan de verdad.
- **Las dudas, escritas.** No hace falta tener todo resuelto. Una duda escrita en
  **¿Qué dudas quedan?** se charla antes de programar; una duda que nadie escribió la termina
  resolviendo quien programa, a su criterio.
- **Todo en un solo pedido.** Si ves partes que se podrían hacer por separado, anotalas en
  **¿Son varios pedidos en uno?**. El equipo de desarrollo decide si lo divide.

## Cargar el issue con un asistente de IA

Un asistente de IA puede ordenar un mensaje suelto (lo que se escribe en Discord, por ejemplo) en
el formato del formulario. Te hace preguntas sobre lo que falta y, al final, crea el issue o te
da cada campo listo para copiar. Si puede leer el repositorio, antes de preguntar mira cómo
funciona hoy esa parte del sistema y si ya hay issues parecidos, para preguntarte por las
diferencias.

Las instrucciones para el asistente están en la skill
[`cargar-issue-bomberos`](skills/cargar-issue-bomberos/SKILL.md). Una skill es una carpeta con un
archivo `SKILL.md`, en el formato abierto *Agent Skills*, que entienden varios asistentes.

### Instalar la skill

Si cargás issues seguido, instalá la skill una vez y después pedile al asistente, en cualquier
conversación, que cargue tu pedido. La instalación tiene varios pasos manuales, porque GitHub no
permite descargar una carpeta sola:

1. Abrí [`SKILL.md`](skills/cargar-issue-bomberos/SKILL.md) en GitHub y descargalo con el botón
   **Download raw file**.
2. Creá una carpeta llamada exactamente `cargar-issue-bomberos` y guardá el archivo adentro, con
   el nombre `SKILL.md`. El nombre de la carpeta tiene que coincidir con el `name` que figura al
   principio del archivo.
3. Instalá la carpeta en tu asistente. Cada asistente lo hace a su manera: buscá "skills" en su
   configuración o en su documentación. Si te pide un ZIP, comprimí la carpeta.
4. Abrí una conversación nueva, pegá tu mensaje y pedile que cargue el issue.

Si tu asistente está conectado con GitHub, la skill te ofrece crear el issue directamente. Si no,
te da el enlace del formulario y cada campo en un recuadro para copiar: copiá solo el contenido
del recuadro en el campo del formulario que tiene ese nombre.

### Usarla sin instalar nada

Abrí el archivo [`SKILL.md`](skills/cargar-issue-bomberos/SKILL.md), copiá todo su contenido y
pegalo al principio de una conversación nueva con el asistente. Después pegá tu mensaje y
respondé sus preguntas.

## Ejemplo

Este mensaje llegó por Discord:

> Agregar un módulo exclusivo para el hidroelevador que sirva para que cuando hacen pruebas se
> pueda anotar libremente las cosas que se hicieron o novedades que hubo en esa prueba, fecha,
> hora, personal que hizo la prueba, agregar un control de mantenimiento de la unidad (esto último
> está en el módulo de mantenimiento de unidades). Cuando hubo una prueba, que le avise al
> encargado.

El asistente pregunta, entre otras cosas, quién puede cargar una prueba, cómo se anota hoy y cómo
se imaginan el aviso al encargado. Con las respuestas, el issue queda así (las respuestas de este
ejemplo son inventadas):

```markdown
### ¿Qué tipo de pedido es?

Algo nuevo (un módulo o una pantalla que no existe)

### ¿En qué parte del sistema?

Unidades, Un módulo que todavía no existe

### ¿Quién lo va a usar?

Cualquier bombero, El encargado de un móvil

### ¿Qué necesitan poder hacer?

Como bombero que prueba el hidroelevador, quiero anotar cada prueba: cuándo fue, quiénes la
hicieron y qué se hizo o qué novedades hubo, escrito con mis palabras. Como encargado, quiero
llevar el control de mantenimiento de la unidad.

### ¿Para qué?

Para que el encargado sepa siempre en qué estado está la unidad y haya un historial de pruebas.

### ¿Cómo se hace hoy?

Se anota en un cuaderno que queda en la unidad.

### ¿Qué datos se anotan?

- Fecha y hora de la prueba (obligatorio)
- Bomberos que hicieron la prueba (uno o varios, obligatorio)
- Lo que se hizo y las novedades (texto libre, obligatorio)

### ¿Quién puede ver, cargar, cambiar o borrar?

- Cargar una prueba: cualquier bombero.
- Ver el historial: cualquier bombero.

### ¿Hay que avisarle a alguien?

Al encargado del hidroelevador, cada vez que se carga una prueba.

### ¿Qué se quiere consultar después?

El historial de pruebas de la unidad, de la más nueva a la más vieja.

### ¿Son varios pedidos en uno?

- El registro de pruebas del hidroelevador.
- El control de mantenimiento de la unidad, que según el mensaje ya existe en otro módulo.

### ¿Qué dudas quedan?

- ¿Quién puede corregir o borrar una prueba ya cargada?
- ¿Cómo se entera el encargado: un aviso al entrar al sistema, un correo, otra forma?
- ¿Sirve solo para el hidroelevador o también para otras unidades con equipos que se prueban?
- ¿Cuál es el "módulo de mantenimiento de unidades" que menciona el mensaje?

### Fotos, ejemplos o planillas

Una foto de una hoja del cuaderno de pruebas, con los nombres tachados.

### ¿Qué tan urgente es?

Importante

### Datos personales

- [X] Revisé que el pedido y sus fotos no tengan documentos, teléfonos, direcciones ni contraseñas.
```

## Para quien mantiene los formularios

Los formularios están en `.github/ISSUE_TEMPLATE/`. Dos archivos dependen del texto exacto de sus
campos y opciones:

- [`SKILL.md`](skills/cargar-issue-bomberos/SKILL.md), para que el asistente arme un cuerpo
  idéntico al del formulario.
- `.github/scripts/etiquetar-issue.js`, que usa el workflow `.github/workflows/etiquetar-issues.yml`
  para poner las etiquetas.

Si cambiás un campo o una opción en un formulario, cambiala también en esos dos archivos. Si
agregás una parte del sistema, creá su etiqueta `Módulo: …` en GitHub y sumala al script.
