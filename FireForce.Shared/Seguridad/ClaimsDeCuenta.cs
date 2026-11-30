namespace FireForce.Shared.Seguridad
{
    /// <summary>
    /// Nombres de los claims propios que lleva la sesión de un usuario, además de los estándar.
    /// </summary>
    public static class ClaimsDeCuenta
    {
        /// <summary>Nombre que se muestra en pantalla. El nombre de usuario es el DNI y no se muestra.</summary>
        public const string NombreParaMostrar = "fireforce:nombre";

        /// <summary>
        /// Presente (con valor <c>true</c>) cuando la cuenta es administrativa: tiene un rol
        /// administrativo o es encargada de una dependencia o de un móvil.
        /// </summary>
        public const string Administrativo = "fireforce:administrativo";
    }

    /// <summary>
    /// Roles de la aplicación. Los nombres coinciden con los app roles históricos de Entra ID.
    /// </summary>
    public static class RolesDeCuenta
    {
        public const string Administrador = "administrador";
        public const string Secretaria = "secretaria";

        /// <summary>Roles que vuelven administrativa a una cuenta por sí solos.</summary>
        public static readonly string[] Administrativos = { Administrador, Secretaria };
    }
}
