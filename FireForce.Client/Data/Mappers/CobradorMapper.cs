using FireForce.Client.Data.ViewModels.Personal;
using FireForce.Data.Models.Fichas;

namespace FireForce.Client.Data.Mappers
{
    public static class CobradorMapper
    {
        /// <summary>
        /// Convierte un objeto Cobrador a su ViewModel correspondiente.
        /// </summary>
        /// <param name="cobrador">El objeto Cobrador a convertir</param>
        /// <returns>CobradorViewModel con los datos mapeados</returns>
        public static CobradorViewModel ToCobradorViewModel(this Cobrador cobrador)
        {
            if (cobrador == null)
                return null;

            var viewModel = new CobradorViewModel
            {
                // Propiedades de Persona base
                Id = cobrador.FichaId,
                Nombre = cobrador.Usuario.Nombre,
                Apellido = cobrador.Usuario.Apellido,
                Documento = cobrador.Usuario.Documento,
                Sexo = cobrador.Usuario.Sexo,
                Direccion = cobrador.Usuario.Direccion,

                // Propiedades de Personal
                FechaNacimiento = cobrador.Usuario.FechaNacimiento,
                FechaAceptacion = cobrador.FechaAceptacion,
                GrupoSanguineo = cobrador.Usuario.GrupoSanguineo,
                LugarNacimiento = cobrador.Usuario.LugarNacimiento,
                UPN = cobrador.Usuario.CorreoInstitucional,

                // Mapeo de Contacto (si existe)
                TelefonoCel = cobrador.Usuario.Contacto?.TelefonoCel,
                TelefonoLaboral = cobrador.Usuario.Contacto?.TelefonoLaboral,
                Email = cobrador.Usuario.Contacto?.Email,

                // Mapeo de Imagen (si existe)
                UrlImagen = cobrador.Usuario.Imagen != null ? $"/api/imagenes/{cobrador.Usuario.Imagen.ImagenId}" : null,

                // Propiedades específicas de Cobrador
                ZonasAsignadas = cobrador.ZonasAsignadas,
                Estado = cobrador.Estado
            };

            return viewModel;
        }

        /// <summary>
        /// Convierte una lista de Cobrador a una lista de CobradorViewModel.
        /// </summary>
        /// <param name="cobradores">Lista de cobradores a convertir</param>
        /// <returns>Lista de CobradorViewModel</returns>
        public static List<CobradorViewModel> ToCobradorViewModelList(this List<Cobrador> cobradores)
        {
            if (cobradores == null || !cobradores.Any())
                return new List<CobradorViewModel>();

            return cobradores.Select(c => c.ToCobradorViewModel()).ToList();
        }
    }
}