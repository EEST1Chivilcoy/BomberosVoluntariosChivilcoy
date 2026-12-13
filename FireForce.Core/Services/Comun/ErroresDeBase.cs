using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace FireForce.Core.Services.Comun
{
    /// <summary>
    /// Reconoce los errores de la base que un servicio convierte en un <c>Problema</c>. Es el
    /// único lugar que conoce las excepciones de MySQL: si cambia el motor, cambia acá.
    /// </summary>
    public static class ErroresDeBase
    {
        /// <summary>
        /// Si el guardado falló porque un índice único rechazó un valor repetido. Pasa cuando otra
        /// operación guardó el mismo valor entre la comprobación del servicio y el guardado: el
        /// servicio devuelve el mismo <c>Conflicto</c> que su comprobación.
        /// </summary>
        public static bool EsValorRepetido(DbUpdateException excepcion) =>
            excepcion.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry };

        /// <summary>
        /// Si el borrado falló porque otra tabla todavía apunta al registro (una clave foránea que
        /// no permite borrar). Pasa cuando otra operación lo empezó a usar entre la comprobación del
        /// servicio y el borrado: el servicio devuelve el mismo <c>Conflicto</c> que su comprobación.
        /// </summary>
        public static bool EsRegistroEnUso(DbUpdateException excepcion) =>
            excepcion.InnerException is MySqlException { ErrorCode: MySqlErrorCode.RowIsReferenced2 or MySqlErrorCode.RowIsReferenced };
    }
}
