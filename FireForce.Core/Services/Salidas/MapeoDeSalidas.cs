using FireForce.Data.Models.Salidas.Componentes;
using FireForce.Data.Models.Salidas.Planillas;
using FireForce.Data.Models.Salidas.Planillas.Incendios;
using FireForce.Data.Models.Salidas.Planillas.Servicios;
using FireForce.Shared.DTOs.Salidas;
using FireForce.Shared.Enums.Salidas;

namespace FireForce.Core.Services.Salidas
{
    /// <summary>
    /// Pasa los datos de una salida entre el DTO de cada tipo de emergencia y su entidad. Es el
    /// <c>SalidasMapper</c> anterior trasladado: copia los mismos campos.
    /// </summary>
    public static class MapeoDeSalidas
    {
        /// <summary>La entidad nueva del tipo que corresponde a los datos, con sus campos copiados.</summary>
        public static Salida AEntidad(DatosDeSalida datos)
        {
            Salida salida = datos switch
            {
                DatosDeRescatePersona d => new RescatePersona { LugarRescatePersona = d.TipoRescatePersona!.Value },
                DatosDeRescateAnimal d => new RescateAnimal { LugarRescateAnimal = d.TipoRescateAnimal!.Value },
                DatosDeIncendioComercio d => new IncendioComercio { TipoLugar = d.TipoLugar },
                DatosDeIncendioEstablecimientoEducativo d => new IncendioEstablecimientoEducativo { TipoLugar = d.TipoLugar },
                DatosDeIncendioEstablecimientoPublico d => new IncendioEstablecimientoPublico { TipoLugar = d.TipoLugar!.Value },
                DatosDeIncendioForestal d => new IncendioForestal { TipoLugar = d.TipoLugar },
                DatosDeIncendioHospitalesYClinicas d => new IncendioHospitalesYClinicas { TipoLugar = d.TipoLugar },
                DatosDeIncendioIndustria d => new IncendioIndustria { TipoLugar = d.TipoLugar },
                DatosDeIncendioVivienda d => new IncendioVivienda { TipoLugar = d.TipoLugar },
                DatosDeIncendioAeronaves d => new IncendioAeronaves { TipoAeronave = d.TipoAeronave },
                DatosDeIncendioOtro d => new IncendioOtro { OtroIncendio = d.OtroIncendio },
                DatosDeMaterialPeligroso d => AMaterialPeligroso(d),
                DatosDeAccidente d => new Accidente { Tipo = d.Tipo!.Value, CondicionesClimaticas = d.CondicionesClimaticas!.Value },
                DatosDeFactorClimatico d => new FactorClimatico
                {
                    Tipo = d.Tipo,
                    Evacuacion = d.Evacuacion!.Value,
                    Superficie = d.Superficie!.Value,
                    CantidadAfectadaFactorClimatico = d.CantidadAfectada!.Value
                },
                DatosDeServicioEspecialRepresentacion d => new ServicioEspecialRepresentacion
                {
                    TipoOrganizacion = d.TipoOrganizacion,
                    TipoRepresentacion = d.TipoServicioRepresentacion
                },
                DatosDeServicioEspecialPrevencion d => new ServicioEspecialPrevencion
                {
                    TipoOrganizacion = d.TipoOrganizacion!.Value,
                    TipoPrevencion = d.TipoPrevencion!.Value
                },
                DatosDeServicioEspecialCapacitacion d => new ServicioEspecialCapacitacion
                {
                    NivelDeCapacitacion = d.NivelDeCapacitacion,
                    TipoCapacitacion = d.TipoCapacitacion,
                    DiaHora = d.DiaHora ?? DateTime.MinValue,
                    TipoCapacitacionOtra = d.TipoCapacitacionOtra!,
                    NivelDeCapacitacionOtro = d.NivelDeCapacitacionOtro!
                },
                DatosDeServicioEspecialColocacionDriza d => new ServicioEspecialColocaciónDriza
                {
                    NombreEstablecimiento = d.NombreEstablecimiento!,
                    Detalles = d.Detalles!
                },
                DatosDeServicioEspecialSuministroAgua => new ServicioEspecialSuministroAgua(),
                DatosDeServicioEspecialFalsaAlarma => new ServicioEspecialFalsaAlarma(),
                DatosDeServicioEspecialRetiradoDeObito => new ServicioEspecialRetiradoDeObito(),
                DatosDeServicioEspecialColaboracionFuerzasSeguridad d => new ServicioEspecialColaboraciónFuerzasSeguridad
                {
                    DetallesColaboFuerzasSeguridad = d.DetallesColaboFuerzasSeguridad
                },
                _ => throw new ArgumentException($"Tipo de salida no soportado: {datos.GetType().Name}")
            };

            if (datos is DatosDeIncendio incendio && salida is Incendio destino)
                CopiarIncendio(incendio, destino);
            CopiarBase(datos, salida);
            return salida;
        }

        private static MaterialPeligroso AMaterialPeligroso(DatosDeMaterialPeligroso d) => new()
        {
            Tipo = d.Tipo!.Value,
            Sustancias = d.Sustancias!,
            Controlada = d.Controlada,
            Venteo = d.Venteo,
            DilucionDeVapores = d.DilucionDeVapores,
            Neutralizacion = d.Neutralizacion,
            Trasvase = d.Trasvase,
            OtraAccionesMateriales = d.OtraAccionesMateriales,
            DetallesAccionesMateriales = d.DetallesAccionesMateriales!,
            Evacuacion = d.Evacuacion!.Value,
            Descontaminacion = d.Descontaminacion,
            Confinamiento = d.Confinamiento,
            SinAccion = d.SinAccion,
            OtraAccionesPersonas = d.OtraAccionesPersonas,
            DetallesAccionesPersonas = d.DetallesAccionesPersonas!,
            TipoSuperficie = d.TipoSuperficie!.Value,
            CantidadAfectadaMaterialPeligroso = d.Cantidad!.Value,
            TipoSituacion = d.TipoSituacion!.Value
        };

        private static void CopiarIncendio(DatosDeIncendio origen, Incendio destino)
        {
            destino.DeteccionAutomatica = origen.DeteccionAutomatica;
            destino.Extintor = origen.Extintor;
            destino.Hidrante = origen.Hidrante;
            destino.TipoEvacuacion = origen.TipoEvacuacion;
            destino.TipoSuperficieAfectada = origen.TipoSuperficieAfectada!.Value;
            destino.DetalleSuperficieAfectadaIncendio = origen.DetalleSuperficieAfectadaIncendio;
            destino.SuperficieAfectadaCausa = origen.SuperficieAfectadaCausa;
            destino.TipoAbertura = origen.TipoAbertura;
            destino.OtraAbertura = origen.OtraAbertura;
            destino.TipoTecho = origen.TipoTecho;
            destino.OtroTecho = origen.OtroTecho;
            destino.NombreEstablecimiento = origen.NombreEstablecimiento;
            destino.CantidadPisos = origen.CantidadPisos;
            destino.PisoAfectado = origen.PisoAfectado;
            destino.CantidadAmbientes = origen.CantidadAmbientes;
        }

        /// <summary>Los campos comunes a todas las salidas y sus listas.</summary>
        private static void CopiarBase(DatosDeSalida origen, Salida destino)
        {
            destino.SalidaId = origen.SalidaId;
            destino.TipoEmergencia = origen.TipoEmergencia;
            destino.NumeroParte = origen.NumeroParte;
            destino.AnioNumeroParte = origen.AnioNumeroParte;
            destino.HoraSalida = origen.HoraSalida;
            destino.HoraLlegada = origen.HoraLLegada;
            destino.Descripcion = origen.Descripcion!;
            destino.Direccion = origen.Direccion;
            destino.PisoNumero = origen.PisoNumero;
            destino.Depto = origen.Depto;
            destino.TipoZona = origen.TipoZona!.Value;
            destino.Latitud = origen.Latitud;
            destino.Longitud = origen.Longitud;
            destino.NombreSolicitante = origen.NombreSolicitante;
            destino.ApellidoSolicitante = origen.ApellidoSolicitante;
            destino.DniSolicitante = origen.DniSolicitante;
            destino.TelefonoSolicitante = origen.TelefonoSolicitante;
            destino.TipoServicio = origen.TipoServicio!.Value;
            destino.EncargadoId = origen.BomberoEncargadoId;
            destino.QuienLlenoId = origen.BomberoPlanillaId;

            destino.Animales = origen.AnimalesDamnificados.Select(a => new AnimalSalida
            {
                AnimalSalidaId = a.Id,
                Tipo = a.Tipo!.Value,
                TipoOtro = a.TipoOtro,
                Estado = a.Estado,
                Cantidad = a.Cantidad,
                Nombre = a.Nombre,
                Observaciones = a.Observaciones,
                NombreResponsable = a.NombreResponsable,
                ApellidoResponsable = a.ApellidoResponsable,
                DocumentoResponsable = a.DniResponsable
            }).ToList();

            destino.Moviles = origen.Moviles.Select(m => new MovilSalida
            {
                MovilSalidaId = m.MovilSalidaId,
                MovilId = m.MovilId,
                ChoferId = m.ChoferId,
                CargoCombustible = m.CargoCombustible,
                NumeroFactura = m.NumeroFactura,
                FechaFactura = m.FechaFactura,
                TipoConbustible = m.TipoConbustible,
                CantidadLitros = m.CantidadLitros,
                QuienLleno = m.QuienLleno,
                TelefonoQuienLleno = m.TelefonoQuienLleno,
                KmLlegada = m.KmLlegada
            }).ToList();

            destino.CuerpoParticipante = origen.CuerpoParticipante.Select(b => new BomberoSalida
            {
                BomberoSalidaId = b.BomberoSalidaId,
                BomberoId = b.BomberoId,
                Grado = b.Grado,
                MovilId = b.MovilId
            }).ToList();

            destino.FuerzasIntervinientes = origen.FuerzasIntervinientes.Select(f => new FuerzaIntervinienteSalida
            {
                Id = f.Id,
                FuerzaIntervinienteId = f.FuerzaIntervinienteId,
                EncargadoApellidoyNombre = f.EncargadoApellidoyNombre!,
                NumeroUnidad = f.NumeroUnidad!
            }).ToList();
        }

        /// <summary>Los datos de una salida para el formulario, en la clase de su tipo de emergencia.</summary>
        public static DatosDeSalida ADatos(Salida salida)
        {
            DatosDeSalida datos = salida switch
            {
                RescatePersona s => new DatosDeRescatePersona { TipoRescatePersona = s.LugarRescatePersona },
                RescateAnimal s => new DatosDeRescateAnimal { TipoRescateAnimal = s.LugarRescateAnimal },
                IncendioComercio s => new DatosDeIncendioComercio { TipoLugar = s.TipoLugar },
                IncendioEstablecimientoEducativo s => new DatosDeIncendioEstablecimientoEducativo { TipoLugar = s.TipoLugar },
                IncendioEstablecimientoPublico s => new DatosDeIncendioEstablecimientoPublico { TipoLugar = s.TipoLugar },
                IncendioForestal s => new DatosDeIncendioForestal { TipoLugar = s.TipoLugar },
                IncendioHospitalesYClinicas s => new DatosDeIncendioHospitalesYClinicas { TipoLugar = s.TipoLugar },
                IncendioIndustria s => new DatosDeIncendioIndustria { TipoLugar = s.TipoLugar },
                IncendioVivienda s => new DatosDeIncendioVivienda { TipoLugar = s.TipoLugar },
                IncendioAeronaves s => new DatosDeIncendioAeronaves { TipoAeronave = s.TipoAeronave },
                IncendioOtro s => new DatosDeIncendioOtro { OtroIncendio = s.OtroIncendio },
                Incendio => new DatosDeIncendio(),
                MaterialPeligroso s => new DatosDeMaterialPeligroso
                {
                    Tipo = s.Tipo,
                    Sustancias = s.Sustancias,
                    Controlada = s.Controlada,
                    Venteo = s.Venteo,
                    DilucionDeVapores = s.DilucionDeVapores,
                    Neutralizacion = s.Neutralizacion,
                    Trasvase = s.Trasvase,
                    OtraAccionesMateriales = s.OtraAccionesMateriales,
                    DetallesAccionesMateriales = s.DetallesAccionesMateriales,
                    Evacuacion = s.Evacuacion,
                    Descontaminacion = s.Descontaminacion,
                    Confinamiento = s.Confinamiento,
                    SinAccion = s.SinAccion,
                    OtraAccionesPersonas = s.OtraAccionesPersonas,
                    DetallesAccionesPersonas = s.DetallesAccionesPersonas,
                    TipoSuperficie = s.TipoSuperficie,
                    Cantidad = s.CantidadAfectadaMaterialPeligroso,
                    TipoSituacion = s.TipoSituacion
                },
                Accidente s => new DatosDeAccidente { Tipo = s.Tipo, CondicionesClimaticas = s.CondicionesClimaticas },
                FactorClimatico s => new DatosDeFactorClimatico
                {
                    Tipo = s.Tipo,
                    Evacuacion = s.Evacuacion,
                    Superficie = s.Superficie,
                    CantidadAfectada = s.CantidadAfectadaFactorClimatico
                },
                ServicioEspecialRepresentacion s => new DatosDeServicioEspecialRepresentacion
                {
                    Tipo = ServicioEspecialTipo.Representacion,
                    TipoOrganizacion = s.TipoOrganizacion,
                    TipoServicioRepresentacion = s.TipoRepresentacion
                },
                ServicioEspecialPrevencion s => new DatosDeServicioEspecialPrevencion
                {
                    Tipo = ServicioEspecialTipo.Prevencion,
                    TipoOrganizacion = s.TipoOrganizacion,
                    TipoPrevencion = s.TipoPrevencion
                },
                ServicioEspecialCapacitacion s => new DatosDeServicioEspecialCapacitacion
                {
                    Tipo = ServicioEspecialTipo.Capacitacion,
                    NivelDeCapacitacion = s.NivelDeCapacitacion,
                    TipoCapacitacion = s.TipoCapacitacion,
                    DiaHora = s.DiaHora == DateTime.MinValue ? null : s.DiaHora,
                    TipoCapacitacionOtra = s.TipoCapacitacionOtra,
                    NivelDeCapacitacionOtro = s.NivelDeCapacitacionOtro
                },
                ServicioEspecialColocaciónDriza s => new DatosDeServicioEspecialColocacionDriza
                {
                    Tipo = ServicioEspecialTipo.ColocacionDriza,
                    NombreEstablecimiento = s.NombreEstablecimiento,
                    Detalles = s.Detalles
                },
                ServicioEspecialSuministroAgua => new DatosDeServicioEspecialSuministroAgua { Tipo = ServicioEspecialTipo.SuministroAgua },
                ServicioEspecialFalsaAlarma => new DatosDeServicioEspecialFalsaAlarma { Tipo = ServicioEspecialTipo.FalsaAlarma },
                ServicioEspecialRetiradoDeObito => new DatosDeServicioEspecialRetiradoDeObito { Tipo = ServicioEspecialTipo.RetiradoDeObito },
                ServicioEspecialColaboraciónFuerzasSeguridad s => new DatosDeServicioEspecialColaboracionFuerzasSeguridad
                {
                    Tipo = ServicioEspecialTipo.ColaboracionFuerzasSeguridad,
                    DetallesColaboFuerzasSeguridad = s.DetallesColaboFuerzasSeguridad
                },
                _ => throw new ArgumentException($"No hay datos para el tipo de salida {salida.GetType().Name}")
            };

            if (salida is Incendio incendio && datos is DatosDeIncendio destino)
            {
                destino.DeteccionAutomatica = incendio.DeteccionAutomatica;
                destino.Extintor = incendio.Extintor;
                destino.Hidrante = incendio.Hidrante;
                destino.TipoEvacuacion = incendio.TipoEvacuacion;
                destino.TipoSuperficieAfectada = incendio.TipoSuperficieAfectada;
                destino.DetalleSuperficieAfectadaIncendio = incendio.DetalleSuperficieAfectadaIncendio;
                destino.SuperficieAfectadaCausa = incendio.SuperficieAfectadaCausa;
                destino.TipoAbertura = incendio.TipoAbertura;
                destino.OtraAbertura = incendio.OtraAbertura;
                destino.TipoTecho = incendio.TipoTecho;
                destino.OtroTecho = incendio.OtroTecho;
                destino.NombreEstablecimiento = incendio.NombreEstablecimiento;
                destino.CantidadPisos = incendio.CantidadPisos;
                destino.PisoAfectado = incendio.PisoAfectado;
                destino.CantidadAmbientes = incendio.CantidadAmbientes;
            }

            CopiarBaseADatos(salida, datos);
            return datos;
        }

        private static void CopiarBaseADatos(Salida salida, DatosDeSalida datos)
        {
            datos.SalidaId = salida.SalidaId;
            datos.TipoEmergencia = salida.TipoEmergencia;
            datos.NumeroParte = salida.NumeroParte;
            datos.AnioNumeroParte = salida.AnioNumeroParte;
            datos.FechaSalida = salida.HoraSalida.Date;
            datos.TimeSalida = TimeOnly.FromDateTime(salida.HoraSalida);
            datos.TimeLlegada = TimeOnly.FromDateTime(salida.HoraLlegada);
            datos.Descripcion = salida.Descripcion;
            datos.Direccion = salida.Direccion;
            datos.PisoNumero = salida.PisoNumero;
            datos.Depto = salida.Depto;
            datos.TipoZona = salida.TipoZona;
            datos.Latitud = salida.Latitud;
            datos.Longitud = salida.Longitud;
            datos.NombreSolicitante = salida.NombreSolicitante;
            datos.ApellidoSolicitante = salida.ApellidoSolicitante;
            datos.DniSolicitante = salida.DniSolicitante;
            datos.TelefonoSolicitante = salida.TelefonoSolicitante;
            datos.NombreReceptor = salida.NombreYApellidoReceptor?.Split(new[] { ',' }, 2).LastOrDefault()?.Trim();
            datos.ApellidoReceptor = salida.NombreYApellidoReceptor?.Split(new[] { ',' }, 2).FirstOrDefault()?.Trim();
            datos.TipoServicio = salida.TipoServicio;

            datos.CuerpoParticipante = salida.CuerpoParticipante.Select(b => new BomberoEnSalida
            {
                BomberoSalidaId = b.BomberoSalidaId,
                BomberoId = b.BomberoId,
                Grado = b.Grado,
                MovilId = b.MovilId,
                NumeroLegajo = b.Bombero?.NumeroLegajo ?? 0,
                ApellidoYNombre = b.Bombero?.Usuario is { } u ? $"{u.Apellido}, {u.Nombre}" : null,
                NumeroMovil = b.MovilAsignado?.NumeroMovil
            }).ToList();

            datos.Moviles = salida.Moviles.Select(m => new MovilEnSalida
            {
                MovilSalidaId = m.MovilSalidaId,
                MovilId = m.MovilId,
                NumeroMovil = m.Movil?.NumeroMovil,
                ChoferId = m.ChoferId,
                ChoferLegajo = m.Chofer?.NumeroLegajo ?? 0,
                ChoferApellidoYNombre = m.Chofer?.Usuario is { } u ? $"{u.Apellido}, {u.Nombre}" : null,
                CargoCombustible = m.CargoCombustible,
                NumeroFactura = m.NumeroFactura,
                FechaFactura = m.FechaFactura,
                TipoConbustible = m.TipoConbustible,
                CantidadLitros = m.CantidadLitros,
                QuienLleno = m.QuienLleno,
                TelefonoQuienLleno = m.TelefonoQuienLleno,
                KmLlegada = m.KmLlegada
            }).ToList();
        }
    }
}
