using FireForce.Data.Models.Usuarios;
using Microsoft.AspNetCore.Identity;

namespace FireForce.Core.Services.Cuentas
{
    /// <summary>
    /// Reglas propias de contraseña, además del largo mínimo configurado en Identity.
    /// </summary>
    /// <remarks>
    /// El nombre de usuario es el DNI, que no es secreto, así que la contraseña es lo único que
    /// protege la cuenta. No se exigen mayúsculas ni símbolos (son difíciles de cumplir y no suman
    /// tanto como el largo), pero sí se rechazan las que cualquiera probaría primero.
    /// </remarks>
    public class ValidadorDeContrasena : IPasswordValidator<Usuario>
    {
        private static readonly string[] PalabrasProhibidas =
        {
            "bombero", "chivilcoy", "contraseña", "contrasena", "password", "cuartel", "qwerty"
        };

        public Task<IdentityResult> ValidateAsync(UserManager<Usuario> manager, Usuario user, string? password)
        {
            var errores = new List<IdentityError>();
            var clave = (password ?? string.Empty).ToLowerInvariant();

            if (!string.IsNullOrEmpty(user.UserName) && clave.Contains(user.UserName.ToLowerInvariant()))
                errores.Add(Error("ContrasenaConDocumento", "La contraseña no puede contener tu número de documento."));

            if (PalabrasProhibidas.Any(clave.Contains))
                errores.Add(Error("ContrasenaComun", "La contraseña es demasiado fácil de adivinar. Elegí otra."));

            if (EsSecuencia(clave))
                errores.Add(Error("ContrasenaSecuencia", "La contraseña no puede ser una secuencia ni repetir siempre el mismo carácter."));

            return Task.FromResult(errores.Count == 0 ? IdentityResult.Success : IdentityResult.Failed(errores.ToArray()));
        }

        /// <summary>Detecta "11111111", "12345678", "87654321", "abcdefgh" y similares.</summary>
        private static bool EsSecuencia(string clave)
        {
            if (clave.Length < 2)
                return false;

            var paso = clave[1] - clave[0];
            if (paso is < -1 or > 1)
                return false;

            for (var i = 2; i < clave.Length; i++)
            {
                if (clave[i] - clave[i - 1] != paso)
                    return false;
            }

            return true;
        }

        private static IdentityError Error(string codigo, string descripcion) =>
            new() { Code = codigo, Description = descripcion };
    }
}
