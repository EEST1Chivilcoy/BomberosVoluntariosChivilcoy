// Decide las etiquetas de un issue a partir del cuerpo que arman los formularios de
// .github/ISSUE_TEMPLATE (o la skill docs/skills/cargar-issue-bomberos, que escribe el mismo
// cuerpo). Depende de los nombres de los campos y del texto de las opciones: si cambian en un
// formulario, hay que cambiarlos acá también.

const CAMPO_TIPO = '¿Qué tipo de pedido es?';
const CAMPO_MODULOS = '¿En qué parte del sistema?';
const CAMPO_URGENCIA = '¿Qué tan urgente es?';
const CAMPO_BLOQUEA = '¿Te deja seguir trabajando?';
const CAMPO_PASOS = '¿Qué estabas haciendo?';

// Prefijo de la opción del formulario → etiqueta de módulo.
const MODULOS = [
  ['Home', 'Módulo: Home'],
  ['Legajo', 'Módulo: Legajo'],
  ['Salidas', 'Módulo: Salidas'],
  ['Personal ›', 'Módulo: Personal'],
  ['Socios y cobranza', 'Módulo: Socios'],
  ['Licencias', 'Módulo: Licencias'],
  ['Unidades', 'Módulo: Unidades'],
  ['Incidentes', 'Módulo: Incidentes'],
  ['Ética ›', 'Módulo: Ética'],
  ['Reportes ›', 'Módulo: Reportes'],
  ['Utilidades ›', 'Módulo: Utilidades'],
  ['Ingreso al sistema', 'Módulo: Ingreso'],
  ['Sitio público', 'Módulo: Sitio público'],
];

const TIPOS = [
  ['Algo nuevo', 'Función Nueva'],
  ['Un cambio', 'Mejora'],
  ['Una propuesta para charlar', 'Pregunta'],
];

/** Devuelve un mapa de nombre de campo → contenido, a partir de los encabezados `### `. */
function leerCampos(cuerpo) {
  const campos = new Map();
  const partes = (cuerpo || '').replace(/\r/g, '').split(/^### /m).slice(1);
  for (const parte of partes) {
    const salto = parte.indexOf('\n');
    const nombre = (salto === -1 ? parte : parte.slice(0, salto)).trim();
    const contenido = salto === -1 ? '' : parte.slice(salto + 1).trim();
    campos.set(nombre, contenido);
  }
  return campos;
}

/** Devuelve las etiquetas que hay que agregar y las que hay que quitar. */
function decidirEtiquetas(cuerpo) {
  const campos = leerCampos(cuerpo);
  const agregar = new Set();
  const quitar = new Set();

  const modulos = (campos.get(CAMPO_MODULOS) || '').split(',').map((m) => m.trim());
  for (const modulo of modulos) {
    const encontrado = MODULOS.find(([prefijo]) => modulo.startsWith(prefijo));
    if (encontrado) agregar.add(encontrado[1]);
  }

  if (campos.has(CAMPO_TIPO)) {
    // Formulario de pedido. La plantilla pone siempre "Función Nueva"; se cambia por la del tipo.
    const tipo = TIPOS.find(([prefijo]) => campos.get(CAMPO_TIPO).startsWith(prefijo));
    if (tipo) {
      agregar.add(tipo[1]);
      for (const [, etiqueta] of TIPOS) if (etiqueta !== tipo[1]) quitar.add(etiqueta);
    }
    if ((campos.get(CAMPO_URGENCIA) || '').startsWith('Urgente')) agregar.add('Prioritario');
  } else if (campos.has(CAMPO_PASOS)) {
    // Formulario de error.
    agregar.add('bug');
    if ((campos.get(CAMPO_BLOQUEA) || '').startsWith('No,')) agregar.add('Prioritario');
  }

  return { agregar: [...agregar], quitar: [...quitar] };
}

module.exports = { leerCampos, decidirEtiquetas };
