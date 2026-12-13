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

        /// <inheritdoc cref="EsValorRepetido(DbUpdateException)"/>
        public static bool EsValorRepetido(Exception excepcion) =>
            excepcion is DbUpdateException actualizacion && EsValorRepetido(actualizacion);

        /// <summary>
        /// Si la base canceló la operación porque chocó con otra que esperaba lo mismo (un bloqueo
        /// mutuo). Puede pasar cuando dos altas toman a la vez el primer número de un año.
        /// </summary>
        public static bool EsBloqueoMutuo(Exception excepcion) =>
            (excepcion as MySqlException ?? excepcion.InnerException as MySqlException) is { ErrorCode: MySqlErrorCode.LockDeadlock };

        /// <summary>
        /// Si el borrado falló porque otra tabla todavía apunta al registro (una clave foránea que
        /// no permite borrar). Pasa cuando otra operación lo empezó a usar entre la comprobación del
        /// servicio y el borrado: el servicio devuelve el mismo <c>Conflicto</c> que su comprobación.
        /// </summary>
        public static bool EsRegistroEnUso(DbUpdateException excepcion) =>
            excepcion.InnerException is MySqlException { ErrorCode: MySqlErrorCode.RowIsReferenced2 or MySqlErrorCode.RowIsReferenced };

        /// <summary>
        /// Si el guardado falló porque el registro al que apunta una clave foránea ya no existe.
        /// Pasa cuando otra operación lo borró entre la comprobación del servicio y el guardado.
        /// </summary>
        public static bool EsReferenciaInexistente(DbUpdateException excepcion) =>
            excepcion.InnerException is MySqlException { ErrorCode: MySqlErrorCode.NoReferencedRow2 or MySqlErrorCode.NoReferencedRow };
    }
}
