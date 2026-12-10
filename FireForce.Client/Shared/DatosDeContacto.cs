namespace FireForce.Client.Shared
{
    /// <summary>
    /// Datos de contacto de la institución que muestra el sitio público. Están en un solo lugar
    /// para que un cambio de teléfono o de red social no haya que repetirlo en cada página.
    /// </summary>
    public static class DatosDeContacto
    {
        /// <summary>Línea de emergencias. Solo para emergencias, nunca para consultas.</summary>
        public const string Emergencias = "100";

        /// <summary>Teléfonos fijos para consultas y trámites (no emergencias).</summary>
        public static readonly Telefono[] Telefonos =
        {
            new("+542346424319", "(02346)", "42-4319"),
            new("+542346426066", "(02346)", "42-6066")
        };

        public const string Correo = "bomberosvoluntarioschivilcoy@gmail.com";

        public const string Direccion = "Gral. Pueyrredón N° 162";
        public const string Localidad = "Chivilcoy, Buenos Aires, Argentina";

        /// <summary>Búsqueda de la dirección del cuartel en Google Maps.</summary>
        public const string Mapa = "https://www.google.com/maps/search/?api=1&query=Gral.+Pueyrredon+162,+Chivilcoy,+Buenos+Aires";

        public const string Facebook = "https://www.facebook.com/share/19yaF9vtHA/?mibextid=wwXIfr";
        public const string Instagram = "https://www.instagram.com/bomberoschivilcoy";
    }

    /// <summary>Un teléfono fijo de la institución.</summary>
    /// <param name="Internacional">Número en formato internacional, para armar el enlace <c>tel:</c>.</param>
    /// <param name="CodigoDeArea">Característica, como se escribe localmente: <c>(02346)</c>.</param>
    /// <param name="Numero">Número local, como se muestra: <c>42-4319</c>.</param>
    public record Telefono(string Internacional, string CodigoDeArea, string Numero)
    {
        /// <summary>Destino para un enlace: <c>tel:+54...</c>.</summary>
        public string Enlace => $"tel:{Internacional}";

        /// <summary>Número completo para mostrar: <c>(02346) 42-4319</c>.</summary>
        public string Completo => $"{CodigoDeArea} {Numero}";
    }
}
