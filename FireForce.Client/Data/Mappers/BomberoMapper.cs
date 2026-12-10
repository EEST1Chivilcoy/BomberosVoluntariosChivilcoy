using FireForce.Client.Data.ViewModels.Personal;
using FireForce.Data.Models.Fichas;

namespace FireForce.Client.Data.Mappers
{
    public static class BomberoMapper
    {
        /// <summary>
        /// Convierte un objeto Bombero a su ViewModel correspondiente.
        /// </summary>
        /// <param name="bombero">El objeto Bombero a convertir</param>
        /// <returns>BomberoViweModel con los datos mapeados</returns>
        public static BomberoViweModel ToBomberoViewModel(this Bombero bombero)
        {
            if (bombero == null)
                return null;

            var viewModel = new BomberoViweModel
            {
                // Propiedades de Persona base
                Id = bombero.FichaId,
                Nombre = bombero.Usuario.Nombre,
                Apellido = bombero.Usuario.Apellido,
                Documento = bombero.Usuario.Documento,
                Sexo = bombero.Usuario.Sexo,
                Direccion = bombero.Usuario.Direccion,

                // Propiedades de Personal
                FechaNacimiento = bombero.Usuario.FechaNacimiento,
                FechaAceptacion = bombero.FechaAceptacion,
                GrupoSanguineo = bombero.Usuario.GrupoSanguineo,
                LugarNacimiento = bombero.Usuario.LugarNacimiento,
                Observaciones = bombero.Observaciones,
                Profesion = bombero.Profesion,
                NivelEstudios = bombero.NivelEstudios,
                NumeroIoma = bombero.NumeroIoma,
                UPN = bombero.Usuario.CorreoInstitucional,

                // Propiedades específicas de Bombero
                NumeroLegajo = bombero.NumeroLegajo,
                Estado = bombero.Estado,
                Dotacion = bombero.Dotacion,
                Grado = bombero.Grado,
                Altura = bombero.Altura,
                Peso = bombero.Peso,
                EsChofer = bombero.Chofer,
                VencimientoRegistro = bombero.VencimientoRegistro,

                // Mapeo de Contacto (si existe)
                TelefonoCel = bombero.Usuario.Contacto?.TelefonoCel,
                TelefonoLaboral = bombero.Usuario.Contacto?.TelefonoLaboral,
                Email = bombero.Usuario.Contacto?.Email,

                FechaAscenso = bombero.Ascensos?
                .OrderByDescending(a => a.FechaAscenso)
                .Select(a => a.FechaAscenso)
                .FirstOrDefault(),

                // Mapeo de Imagen (si existe)
                UrlImagen = bombero.Usuario.Imagen != null ? $"/api/imagenes/{bombero.Usuario.Imagen.ImagenId}" : null,

                // Mapeo de Brigada (hacer que mapee solo los nombres)
            };

            return viewModel;
        }

        /// <summary>
        /// Convierte una lista de Bomberos a una lista de BomberoViewModels.
        /// </summary>
        /// <param name="bomberos">Lista de bomberos a convertir</param>
        /// <returns>Lista de BomberoViweModel</returns>
        public static List<BomberoViweModel> ToBomberoViewModelList(this List<Bombero> bomberos)
        {
            if (bomberos == null || !bomberos.Any())
                return new List<BomberoViweModel>();

            return bomberos.Select(b => b.ToBomberoViewModel()).ToList();
        }
    }
}