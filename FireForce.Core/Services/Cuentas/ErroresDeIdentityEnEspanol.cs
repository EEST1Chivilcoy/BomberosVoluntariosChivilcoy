using Microsoft.AspNetCore.Identity;

namespace FireForce.Core.Services.Cuentas
{
    /// <summary>
    /// Mensajes de error de Identity en español, para los que puede llegar a ver una persona al
    /// elegir su contraseña. El resto conserva el texto original.
    /// </summary>
    public class ErroresDeIdentityEnEspanol : IdentityErrorDescriber
    {
        public override IdentityError PasswordTooShort(int length) => new()
        {
            Code = nameof(PasswordTooShort),
            Description = $"La contraseña tiene que tener al menos {length} caracteres."
        };

        public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => new()
        {
            Code = nameof(PasswordRequiresUniqueChars),
            Description = $"La contraseña tiene que usar al menos {uniqueChars} caracteres distintos."
        };

        public override IdentityError PasswordMismatch() => new()
        {
            Code = nameof(PasswordMismatch),
            Description = "La contraseña actual no es correcta."
        };

        public override IdentityError DefaultError() => new()
        {
            Code = nameof(DefaultError),
            Description = "Ocurrió un error inesperado."
        };
    }
}
