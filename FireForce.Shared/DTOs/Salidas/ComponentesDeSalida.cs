using System.ComponentModel.DataAnnotations;
using FireForce.Shared.Enums;

namespace FireForce.Shared.DTOs.Salidas
{
    /// <summary>Un departamento o unidad afectada dentro del edificio.</summary>
    public class DepartamentoDeSalida
    {
        public int Id { get; set; }

        [StringLength(50)]
        public string? PisoNumero { get; set; }

        [StringLength(50)]
        public string? Depto { get; set; }
    }

    /// <summary>Una fuerza que intervino en la salida (policía, ambulancia...), con su unidad y su encargado.</summary>
    public class FuerzaEnSalida
    {
        /// <summary>Id de la fila de la salida; 0 si es nueva.</summary>
        public int Id { get; set; }

        [Required(ErrorMessage = "El número de unidad es obligatorio.")]
        public string? NumeroUnidad { get; set; }

        [Required(ErrorMessage = "Debe especificar el apellido y nombre del encargado.")]
        public string? EncargadoApellidoYNombre { get; set; }

        /// <summary>Nombre de la fuerza, para mostrar.</summary>
        public string? NombreFuerza { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar la fuerza interviniente.")]
        public int FuerzaIntervinienteId { get; set; }

        public string NombreCompleto => $"{NombreFuerza} - Unidad {NumeroUnidad}";
    }

    /// <summary>Una persona damnificada.</summary>
    public class DamnificadoEnSalida
    {
        public int Id { get; set; }

        /// <summary>Número de orden en la planilla.</summary>
        public int Numero { get; set; }

        [StringLength(255)]
        public string? Nombre { get; set; }

        [StringLength(255)]
        public string? Apellido { get; set; }

        public string? Dni { get; set; }
        [EnumDataType(typeof(TipoSexo))]
        public TipoSexo? Sexo { get; set; }

        [StringLength(255)]
        public string? LugarDeNacimiento { get; set; }

        public int? Edad { get; set; }
        public DateTime? FechaDeNacimiento { get; set; }
        [EnumDataType(typeof(TipoDamnificado))]
        public TipoDamnificado? Estado { get; set; }
        public int? FuerzaIntervinienteId { get; set; }
        public FuerzaEnSalida? FuerzaInterviniente { get; set; }
        public string? Destino { get; set; }

        public string NombreYApellido
        {
            get
            {
                var partes = new[] { Apellido?.Trim(), Nombre?.Trim() }.Where(p => !string.IsNullOrEmpty(p));
                var nombreCompleto = partes.Any() ? string.Join(", ", partes) : "Sin nombre";
                return $"#{Numero} - {nombreCompleto}";
            }
        }

        public string FuerzaIntervinienteNombre => FuerzaInterviniente != null ? FuerzaInterviniente.NombreCompleto : "Sin asignar";

        public DamnificadoEnSalida Clonar() => (DamnificadoEnSalida)MemberwiseClone();

        public void ActualizarDesde(DamnificadoEnSalida origen)
        {
            Numero = origen.Numero;
            Nombre = origen.Nombre;
            Apellido = origen.Apellido;
            Dni = origen.Dni;
            Sexo = origen.Sexo;
            LugarDeNacimiento = origen.LugarDeNacimiento;
            Edad = origen.Edad;
            FechaDeNacimiento = origen.FechaDeNacimiento;
            Estado = origen.Estado;
            FuerzaIntervinienteId = origen.FuerzaIntervinienteId;
            FuerzaInterviniente = origen.FuerzaInterviniente;
            Destino = origen.Destino;
        }
    }

    /// <summary>Un vehículo afectado, con su conductor y sus pasajeros (que son damnificados de la salida).</summary>
    public class VehiculoDamnificadoEnSalida
    {
        public int Id { get; set; }
        public int Numero { get; set; }

        [StringLength(255)]
        public string? Marca { get; set; }

        [StringLength(255)]
        public string? Modelo { get; set; }

        [Range(1900, 2100, ErrorMessage = "El año debe estar entre 1900 y 2100.")]
        public int? Año { get; set; }

        [StringLength(255)]
        public string? Patente { get; set; }

        [StringLength(255)]
        public string? Tipo { get; set; }

        [StringLength(255)]
        public string? Color { get; set; }

        public bool Airbag { get; set; }
        public string? Observaciones { get; set; }
        public bool SeConoceConductor { get; set; }

        [StringLength(255)]
        public string? Dueño { get; set; }

        [StringLength(255)]
        public string? CompañiaAseguradora { get; set; }

        [StringLength(255)]
        public string? NumeroDePoliza { get; set; }

        public DateTime? FechaDeVencimiento { get; set; }
        public int? ConductorId { get; set; }
        public DamnificadoEnSalida? Conductor { get; set; }
        public List<DamnificadoEnSalida> Pasajeros { get; set; } = new();

        public VehiculoDamnificadoEnSalida Clonar()
        {
            var copia = (VehiculoDamnificadoEnSalida)MemberwiseClone();
            copia.Pasajeros = Pasajeros.ToList();
            return copia;
        }

        public void ActualizarDesde(VehiculoDamnificadoEnSalida origen)
        {
            Id = origen.Id;
            Numero = origen.Numero;
            Marca = origen.Marca;
            Modelo = origen.Modelo;
            Año = origen.Año;
            Patente = origen.Patente;
            Tipo = origen.Tipo;
            Color = origen.Color;
            Airbag = origen.Airbag;
            Observaciones = origen.Observaciones;
            SeConoceConductor = origen.SeConoceConductor;
            Dueño = origen.Dueño;
            CompañiaAseguradora = origen.CompañiaAseguradora;
            NumeroDePoliza = origen.NumeroDePoliza;
            FechaDeVencimiento = origen.FechaDeVencimiento;
            ConductorId = origen.ConductorId;
            Conductor = origen.Conductor;
            Pasajeros = origen.Pasajeros.ToList();
        }
    }

    /// <summary>Un animal afectado.</summary>
    public class AnimalEnSalida
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Por favor, especifique un tipo de animal")]
        [EnumDataType(typeof(TipoAnimal))]
        public TipoAnimal? Tipo { get; set; }

        public string? TipoOtro { get; set; }

        [Required(ErrorMessage = "Debe indicar en qué estado se encuentra el animal")]
        [EnumDataType(typeof(EstadoAnimal))]
        public EstadoAnimal Estado { get; set; }

        public int Cantidad { get; set; }

        [StringLength(255)]
        public string? Nombre { get; set; }

        [StringLength(255)]
        public string? Observaciones { get; set; }

        public int NumeroOrden { get; set; }
        public bool SeConoceResponsable { get; set; }

        [StringLength(255)]
        public string? NombreResponsable { get; set; }

        [StringLength(255)]
        public string? ApellidoResponsable { get; set; }

        [StringLength(255)]
        public string? DniResponsable { get; set; }

        public string NombreYApellidoResponsable
        {
            get
            {
                if (NombreResponsable is null && ApellidoResponsable is null) return "Desconocido";
                if (ApellidoResponsable is null) return NombreResponsable!;
                return $"{ApellidoResponsable}, {NombreResponsable}";
            }
        }

        public AnimalEnSalida Clonar() => (AnimalEnSalida)MemberwiseClone();

        public void ActualizarDesde(AnimalEnSalida origen)
        {
            Tipo = origen.Tipo;
            TipoOtro = origen.TipoOtro;
            Estado = origen.Estado;
            Cantidad = origen.Cantidad;
            Nombre = origen.Nombre;
            Observaciones = origen.Observaciones;
            NumeroOrden = origen.NumeroOrden;
            SeConoceResponsable = origen.SeConoceResponsable;
            NombreResponsable = origen.NombreResponsable;
            ApellidoResponsable = origen.ApellidoResponsable;
            DniResponsable = origen.DniResponsable;
        }
    }

    /// <summary>Un móvil que salió, con su chofer y la carga de combustible si la hubo.</summary>
    public class MovilEnSalida
    {
        /// <summary>Id de la fila de la salida; 0 si es nueva.</summary>
        public int MovilSalidaId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Elegí el móvil.")]
        public int MovilId { get; set; }

        /// <summary>Número del móvil, para mostrar.</summary>
        public string? NumeroMovil { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Elegí el chofer.")]
        public int ChoferId { get; set; }

        /// <summary>Legajo, apellido y nombre del chofer, para mostrar.</summary>
        public int ChoferLegajo { get; set; }
        public string? ChoferApellidoYNombre { get; set; }

        public bool CargoCombustible { get; set; }
        public string? NumeroFactura { get; set; }
        public DateTime? FechaFactura { get; set; }
        public string? TipoCombustible { get; set; }
        public string? CantidadLitros { get; set; }

        /// <summary>Quién cargó el combustible, como texto (apellido y nombre).</summary>
        public string? QuienLleno { get; set; }

        public string? TelefonoQuienLleno { get; set; }
        public int KmLlegada { get; set; }
    }

    /// <summary>Un bombero que participó de la salida, con el móvil en el que fue.</summary>
    public class BomberoEnSalida
    {
        /// <summary>Id de la fila de la salida; 0 si es nueva.</summary>
        public int BomberoSalidaId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Elegí el bombero.")]
        public int BomberoId { get; set; }
        public EscalafonJerarquico Grado { get; set; }
        public int? MovilId { get; set; }

        /// <summary>Para mostrar.</summary>
        public int NumeroLegajo { get; set; }
        public string? ApellidoYNombre { get; set; }
        public string? NumeroMovil { get; set; }
    }
}
