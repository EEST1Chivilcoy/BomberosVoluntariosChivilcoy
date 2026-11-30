namespace FireForce.Shared.Seguridad
{
    /// <summary>
    /// Correo institucional de una persona (su cuenta de Microsoft de la institución). Es opcional:
    /// sirve para enlazar la cuenta del sistema con Microsoft la primera vez que ingresa por ahí.
    /// </summary>
    public static class CorreoInstitucional
    {
        public const string Dominio = "@bomberoschivilcoy.org.ar";

        /// <summary>
        /// Normaliza lo que se tipeó en el formulario: acepta el correo completo o solo la parte
        /// anterior a la arroba, y devuelve el correo completo en minúsculas. Devuelve
        /// <c>null</c> si está vacío, porque el correo es opcional.
        /// </summary>
        public static string? Normalizar(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return null;

            var correo = texto.Trim().ToLowerInvariant();
            return correo.Contains('@') ? correo : correo + Dominio;
        }
    }
}
