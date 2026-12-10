# Design system · Sitio público

Guía del estilo del sitio público de Bomberos Voluntarios de Chivilcoy (Inicio, Nuestra historia,
Cuerpo activo, Contacto). Está pensada para personas y para agentes: antes de crear o modificar una
página pública, leé este archivo y reutilizá lo que ya existe.

**Alcance:** solo el sitio público, que usa `InicioLayout`. El sistema interno (layout `MainLayout`,
AntDesign y `abm.css`) tiene su propio estilo y **no** debe mezclarse con este.

## Principios

1. **Serio e institucional.** Es el sitio de un cuerpo de bomberos: nada comercial ni infantil. Sin
   degradados decorativos, brillos, emojis ni ilustraciones de relleno.
2. **El 100 es solo para emergencias.** Siempre rotulado como "Línea de emergencias" y separado de los
   teléfonos fijos, que van bajo "Consultas y trámites (no emergencias)". Nunca se muestran juntos sin
   esa distinción.
3. **No inventar contenido.** Fechas, nombres, cargos, teléfonos y textos históricos salen de la
   institución o de la base de datos. Si falta un dato, se deja la pregunta abierta; no se completa.
4. **Texto real, no imágenes de texto.** La información importante va como HTML (accesible, clickeable
   e indexable).
5. **Celular primero en lo urgente.** Todo teléfono es un enlace `tel:` con área táctil de 44 px.
6. **Un solo sistema.** Antes de agregar un color, tamaño o componente nuevo, buscá el existente.

## Archivos

| Qué | Dónde |
| --- | --- |
| Estilos (todo el sitio) | `FireForce.Core/wwwroot/css/sitio-publico.css` |
| Layout (header, nav, footer, fuentes) | `FireForce.Client/Shared/InicioLayout.razor` |
| Datos de contacto (única fuente) | `FireForce.Client/Shared/DatosDeContacto.cs` |
| Íconos | `FireForce.Client/Shared/SpIcono.razor` |
| Banda de emergencias | `FireForce.Client/Shared/BandaEmergencias.razor` |
| Encabezado de página interna | `FireForce.Client/Shared/EncabezadoPagina.razor` |
| Bloque de cierre con CTA | `FireForce.Client/Shared/SiguientePaso.razor` |
| Páginas | `FireForce.Client/Pages/{Inicio,Historia,CuerpoActivo,Contacto}.razor` |
| Imágenes | `FireForce.Core/wwwroot/Imagenes/` (escudo: `Logo.svg`) |

Reglas técnicas:

- Todo el CSS vive bajo `.sp` y usa el prefijo `sp-` en las clases, para no chocar con AntDesign ni
  con el sistema interno. No uses estilos inline salvo paddings de sección puntuales.
- La hoja se enlaza con `IVersionadorEstaticos` (cache-busting). Si agregás otra hoja, hacé lo mismo.
- `site.css` bloquea el scroll de `html`/`body` para el sistema; `sitio-publico.css` lo libera con
  `html:has(.sp)`. No toques esas reglas sin probar el scroll.
- Teléfonos, correo, dirección, mapa y redes se leen **siempre** de `DatosDeContacto`; nunca se
  escriben a mano en una página.

## Color

Variables definidas en `.sp`. Contraste calculado según WCAG 2.

| Token | Valor | Uso | Contraste |
| --- | --- | --- | --- |
| `--sp-rojo` | `#C94848` | Barra de navegación, botón primario, número 100, acentos y líneas | Blanco sobre rojo 4.66:1 |
| `--sp-rojo-hover` | `#B03D3D` | Hover del rojo | Blanco sobre él 5.86:1 |
| `--sp-rojo-texto` | `#B0141C` | Texto rojo sobre fondo claro (antetítulos, cargos) | 6.39:1 sobre fondo |
| `--sp-rojo-borde` | `#A83A3A` | Borde inferior del header | — |
| `--sp-vino` | `#8A1017` | Enlaces de texto | 8.74:1 sobre fondo |
| `--sp-amarillo` | `#FFD700` | Solo acentos: página actual, chip 100 del header, foco, antetítulo del hero | Tinta sobre amarillo 12.43:1 |
| `--sp-tinta` | `#1A1A18` | Títulos, texto principal y fondos oscuros (hero, cita) | 15.72:1 sobre fondo |
| `--sp-texto` | `#3A3833` | Párrafos largos | 10.56:1 |
| `--sp-texto-2` | `#57544E` | Texto secundario, bajadas, etiquetas | 6.8:1 |
| `--sp-texto-3` | `#8A8781` | Solo antetítulos grises decorativos | 3.23:1 — no usar para texto que haya que leer |
| `--sp-fondo` | `#F4F3F1` | Fondo de página | — |
| `--sp-blanco` | `#FFFFFF` | Tarjetas, footer, pestaña de marca | — |
| `--sp-borde` / `--sp-borde-2` | `#E2E0DC` / `#D9D6D1` | Bordes de tarjetas / separadores de listas | — |

Sobre fondos oscuros: texto `#FFFFFF`, secundario `#E2E0DC`, terciario `#BDBAB4`.

Reglas: un solo acento (rojo); el amarillo nunca como fondo grande ni para texto sobre claro.

## Tipografía

Fuentes de Google Fonts, cargadas en `InicioLayout`:

- **Archivo** (500–800): títulos, números grandes, nombres.
- **Public Sans** (400–700): texto, botones, etiquetas. Base 16 px, interlineado 1.5.

| Rol | Estilo | Clase / ejemplo |
| --- | --- | --- |
| Título del hero | Archivo 800, 60 px / 1.02, `-.03em` (40 px en celular) | `.sp-hero-title` |
| Título de sección | Archivo 700, 34 px / 1.1, `-.02em` (27 px en celular) | `.sp-h2` |
| Subtítulo | Archivo 700, 26–28 px | `.sp-em-title`, `.sp-tl-item h2` |
| Título de tarjeta | Archivo 700, 16–20 px | `.sp-tile-title`, `.sp-pc-name` |
| Número destacado | Archivo 800, 56–84 px, `tabular-nums` | `.sp-em-num`, `.sp-tl-year` |
| Antetítulo | Public Sans 600, 12 px, mayúsculas, `.14em` | `.sp-eyebrow` (rojo) / `.sp-eyebrow-gris` |
| Bajada | Public Sans 18 px / 1.6 | `.sp-hero-lead` |
| Párrafo largo | Public Sans 17 px / 1.7, máx. 680 px de ancho | `.sp-tl-item p` |
| Texto secundario | Public Sans 13–15 px, `--sp-texto-2` | `.sp-tile-desc` |

Los números de teléfono y años usan `font-variant-numeric: tabular-nums`.

## Espaciado, forma y profundidad

- **Contenedor:** `.sp-wrap`, ancho máximo 1240 px, margen lateral `--sp-gutter` (`max(16px, 2rem)`).
- **Ritmo vertical de secciones:** 40, 72 u 88 px arriba/abajo; 44–48 px en celular.
- **Separación en grillas:** 16–20 px (12 px en celular).
- **Radios:** 6–8 px en tarjetas, botones y fotos; 999 px solo en chips y contadores; círculos de
  40–48 px para botones de ícono.
- **Bordes antes que sombras.** Las tarjetas tienen borde de 1 px. La sombra aparece solo en hover:
  `0 14px 30px rgba(26,26,24,.10–.12)`, junto con un `translateY(-3px)`.
- **Área táctil mínima:** 44 px de alto en todo enlace o botón.

## Movimiento

Sobrio y con propósito: acompaña, no decora.

- Curva única: `--ease: cubic-bezier(.2, .7, .2, 1)`.
- Duraciones: 0.2 s (color), 0.25–0.35 s (líneas, desplazamientos), 0.6 s (zoom de fotos), 0.7 s
  (entrada del hero, escalonada cada ~0.12 s).
- Keyframes disponibles: `sp-subir` (aparecer subiendo 14 px), `sp-asentar` (foto del hero que se
  acomoda), `sp-velo` (fundido), `sp-trazar` / `sp-trazarV` (línea que se dibuja), `sp-punto`.
- **Aparición al hacer scroll:** agregá la clase `.sp-reveal`. Es solo CSS
  (`animation-timeline: view()` dentro de `@supports`); sin soporte, el contenido se ve igual.
- Patrones de hover: línea que crece desde el centro (nav), subrayado que se traza de izquierda a
  derecha (`.sp-ul`), flecha que avanza 3–4 px, foto que hace zoom de 1.05.
- `prefers-reduced-motion: reduce` desactiva todas las animaciones y transiciones. No lo saltees.
- Prohibido: rebotes, pulsos infinitos, parpadeos, rotaciones, animaciones de carga decorativas.

## Foco y accesibilidad

- Foco visible siempre: contorno amarillo de 3 px (`outline: 3px solid var(--sp-amarillo)`), o anillo
  `0 0 0 3px rgba(255,215,0,.6)` en botones.
- Imágenes con `alt` descriptivo; los íconos decorativos llevan `aria-hidden`.
- Enlaces de teléfono con `aria-label` explícito ("Llamar al 100, línea de emergencias").
- Pestañas con `role="tablist"` / `role="tab"` / `aria-selected`; página actual con
  `aria-current="page"`.
- El visor de fotos retiene el foco, se cierra con Escape, navega con flechas y bloquea el scroll del
  fondo.

## Responsive

| Ancho | Cambios |
| --- | --- |
| ≤ 1100 px | El header pasa a franja blanca con el escudo arriba y la barra roja de navegación debajo (con scroll horizontal) |
| ≤ 900 px | Historia sin índice lateral; personas en 2 columnas; Contacto en una columna |
| ≤ 720 px | Hero apilado (foto arriba, texto abajo); galería en 2 columnas; tipografías más chicas; flechas del visor abajo |

Probar siempre en ~390 px y ~1440 px.

## Componentes Blazor

### `InicioLayout`

Layout de toda página pública (`@layout InicioLayout`). Incluye:

- **Pestaña de marca:** escudo de 64 px y nombre sobre una pestaña blanca que nace en el borde
  izquierdo y termina en diagonal (`.sp-brand`, `.sp-brand-cut`). Así el escudo no se mezcla con el
  rojo.
- **Navegación:** enlaces blancos sin relleno; al pasar el mouse crece una línea blanca de 2 px desde
  el centro; la página actual tiene la línea fija en amarillo (`aria-current="page"`).
- **Acciones:** chip amarillo `100` (`.sp-chip-100`) y botón "Ingresar al sistema" (`.sp-btn-sys`),
  que abre el sistema de gestión (`/fire-force/`) en otra pestaña.
- **Footer:** marca, navegación, teléfonos (el 100 con su rótulo) y redes sociales.

Para sumar una página al menú, agregala al arreglo `secciones` del layout.

### `EncabezadoPagina`

Encabezado de páginas internas: foto con velo oscuro, ruta de navegación, antetítulo, título y bajada.

```razor
<EncabezadoPagina Titulo="Contacto"
                  Antetitulo="Cuartel central"
                  Bajada="Gral. Pueyrredón N° 162, Chivilcoy. Para emergencias, llamá siempre al 100."
                  Imagen="/Imagenes/FondoInicio.jpg"
                  ImagenAlt="Descripción de la foto" />
```

`Titulo` e `Imagen` son obligatorios. Opcionales: `PosicionImagen` (por defecto `50% 58%`) y
`MinAlto` en px (por defecto 400 por CSS).

### `BandaEmergencias`

Tarjeta con el 100 destacado y los fijos de consulta separados. Sin parámetros: lee `DatosDeContacto`.
Va en el inicio justo debajo del hero. No la dupliques con otro diseño: reutilizala.

### `SiguientePaso`

Cierre de página interna con un CTA hacia otra sección.

```razor
<SiguientePaso Titulo="Conocé a quienes salen a cada llamado"
               Texto="El cuerpo activo, la reserva, la comisión directiva y los aspirantes de la institución."
               RutaPrincipal="/cuerpo-activo" TextoPrincipal="Ver el cuerpo activo"
               RutaSecundaria="/contacto" TextoSecundario="Contacto" />
```

### `SpIcono`

Íconos de trazo (24×24, `currentColor`). `Nombre` obligatorio; `Tamano` (16 por defecto) y
`Grosor` (2.2 por defecto).

Nombres: `telefono`, `candado`, `flecha`, `anterior`, `siguiente`, `cerrar`, `ampliar`, `facebook`,
`instagram`, `ubicacion`, `correo`, `compartir`, `externo`, `persona`.

```razor
<SpIcono Nombre="telefono" Tamano="14" Grosor="2.4" />
```

Si falta un ícono, agregalo como un nuevo `case` con el mismo estilo de trazo. No uses emojis ni
otras librerías de íconos.

## Patrones CSS

| Patrón | Clases | Cuándo usarlo |
| --- | --- | --- |
| Botón | `.sp-btn` + `.sp-btn-primary` (rojo) / sin variante (blanco con borde) / `.sp-btn-ghost` (sobre oscuro) | Un solo primario por bloque |
| Enlace "ver más" | `.sp-more` + `.sp-arr` | Acción secundaria con flecha |
| Subrayado animado | `.sp-ul` dentro de un enlace | Texto de enlace sin subrayado fijo |
| Hero | `.sp-hero`, `.sp-hero-img`, `.sp-hero-veil`, `.sp-hero-inner` | Portada; la foto arranca al 30 % del ancho |
| Lema | `.sp-motto` (con `<i>` amarillos como separadores) | "Abnegación – Desinterés – Sacrificio" |
| Encabezado de sección | `.sp-sec-head` + `.sp-eyebrow-gris` + `.sp-h2` | Título con acción a la derecha |
| Galería | `.sp-gal`, `.sp-tile` (`-wide` ocupa 3 de 6 columnas, `-narrow` 2 de 6) | Fotos con epígrafe y visor |
| Visor de fotos | `.sp-lb` y derivados | Pantalla completa, ver `Inicio.razor` |
| Filas de acceso | `.sp-xrows`, `.sp-xrow` | Enlaces grandes a otras páginas (foto, título, bajada, flecha) |
| Pestañas | `.sp-tabs`, `.sp-tab` (con contador `.n`), `.sp-panel` | Categorías dentro de una página |
| Grupo | `.sp-group`, `.sp-group-h` | Subtítulo con conteo sobre una grilla |
| Tarjeta de persona | `.sp-people`, `.sp-pc` (foto 4:5, cargo, nombre, años) | Integrantes |
| Lista de datos | `.sp-dl`, `.sp-dl-row`, `.sp-dl-ic`, `.sp-dl-k`, `.sp-dl-v` | Datos de contacto con ícono |
| Tarjeta de mapa | `.sp-mapcard` | Foto con velo y enlace externo |
| Línea de tiempo | `.sp-hist`, `.sp-tl-index`, `.sp-tl`, `.sp-tl-item`, `.sp-tl-year` | Historia por etapas |
| Autoridades | `.sp-who` | Pares cargo–nombre |
| Cita | `.sp-quote`, `.sp-quote-txt` | Frase institucional sobre fondo oscuro |
| Estado vacío | `.sp-empty` | Sin datos: título, explicación y salida |
| Cargando | `.sp-loading` | Mientras llegan datos |

Toda página que lee datos tiene que contemplar los estados de **carga**, **error** y **vacío**
(ver `CuerpoActivo.razor`).

## Voz y contenido

- Español rioplatense con voseo ("Llamá", "Conocé"), tono formal y directo.
- Etiquetas específicas, no genéricas: "Llamar al 100", "Ver el cuerpo activo", no "Enviar" ni
  "Click aquí".
- Mayúsculas solo en antetítulos (vía CSS); los títulos van en minúscula normal.
- Los grados y enums se muestran con `GetDisplayName()`, nunca con `.ToString()`.
- Textos históricos: fieles al original. Se permiten títulos y epígrafes, pero no se agregan hechos.

## Receta: página pública nueva

1. Crear `FireForce.Client/Pages/MiPagina.razor` con `@page "/mi-pagina"`, `@layout InicioLayout` y
   `@attribute [AllowAnonymous]`.
2. Empezar con `<EncabezadoPagina>` usando una foto real de `wwwroot/Imagenes`.
3. Armar el cuerpo dentro de `<section class="sp-wrap">` con los patrones de arriba; agregar
   `.sp-reveal` a los bloques que deban aparecer al hacer scroll.
4. Si hay datos de la base, delegar la consulta a un servicio y cubrir carga, error y vacío.
5. Cerrar con `<SiguientePaso>` hacia otra sección.
6. Agregar la página al arreglo `secciones` de `InicioLayout` y, si corresponde, una fila
   `.sp-xrow` en "Más sobre el cuartel" del inicio (los CTA del inicio llevan a páginas, no a anclas).
7. Verificar en ~390 px y ~1440 px, con teclado y con movimiento reducido.

## Qué no hacer

- Colores, tipografías, radios o sombras fuera de esta guía.
- Estilos que no estén bajo `.sp` o clases sin prefijo `sp-`.
- Componentes de AntDesign en el sitio público.
- Mostrar el 100 junto a los fijos sin distinguirlos.
- Teléfonos o direcciones escritos a mano en vez de `DatosDeContacto`.
- Texto dentro de imágenes, emojis como íconos, datos o testimonios inventados.
- Fondos con relleno redondeado en los enlaces del menú (se probó y se descartó).
