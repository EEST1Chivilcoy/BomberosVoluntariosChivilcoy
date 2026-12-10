using FireForce.Client.Data.ViewModels.Personal;
using FireForce.Data.Models.Fichas;

namespace FireForce.Client.Data.Mappers
{
    public static class ComisionDirectivaMapper
    {
        /// <summary>
        /// Convierte un objeto ComisionDirectiva a su ViewModel correspondiente.
        /// </summary>
        /// <param name="comisionDirectiva">El objeto ComisionDirectiva a convertir</param>
        /// <returns>ComisionDirectivaViewModel con los datos mapeados</returns>
        public static ComisionDirectivaViewModel ToComisionDirectivaViewModel(this ComisionDirectiva comisionDirectiva)
        {
            if (comisionDirectiva == null)
                return null;

            var viewModel = new ComisionDirectivaViewModel
            {
                // Propiedades de Persona base
                Id = comisionDirectiva.FichaId,
                Nombre = comisionDirectiva.Usuario.Nombre,
                Apellido = comisionDirectiva.Usuario.Apellido,
                Documento = comisionDirectiva.Usuario.Documento,
                Sexo = comisionDirectiva.Usuario.Sexo,
                Direccion = comisionDirectiva.Usuario.Direccion,

                // Propiedades de Personal
                FechaNacimiento = comisionDirectiva.Usuario.FechaNacimiento,
                FechaAceptacion = comisionDirectiva.FechaAceptacion,
                GrupoSanguineo = comisionDirectiva.Usuario.GrupoSanguineo,
                LugarNacimiento = comisionDirectiva.Usuario.LugarNacimiento,
                UPN = comisionDirectiva.Usuario.CorreoInstitucional,

                // Mapeo de Contacto (si existe)
                TelefonoCel = comisionDirectiva.Usuario.Contacto?.TelefonoCel,
                TelefonoLaboral = comisionDirectiva.Usuario.Contacto?.TelefonoLaboral,
                Email = comisionDirectiva.Usuario.Contacto?.Email,

                // Mapeo de Imagen (si existe)
                UrlImagen = comisionDirectiva.Usuario.Imagen != null ? $"/api/imagenes/{comisionDirectiva.Usuario.Imagen.ImagenId}" : null,

                // Propiedades específicas de ComisionDirectiva
                Grado = comisionDirectiva.Grado,
                Estado = comisionDirectiva.Estado
            };

            return viewModel;
        }

        /// <summary>
        /// Convierte una lista de ComisionDirectiva a una lista de ComisionDirectivaViewModel.
        /// </summary>
        /// <param name="comisionesDirectivas">Lista de comisiones directivas a convertir</param>
        /// <returns>Lista de ComisionDirectivaViewModel</returns>
        public static List<ComisionDirectivaViewModel> ToComisionDirectivaViewModelList(this List<ComisionDirectiva> comisionesDirectivas)
        {
            if (comisionesDirectivas == null || !comisionesDirectivas.Any())
                return new List<ComisionDirectivaViewModel>();

            return comisionesDirectivas.Select(cd => cd.ToComisionDirectivaViewModel()).ToList();
        }
    }
}