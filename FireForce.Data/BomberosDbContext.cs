using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using FireForce.Shared.Enums.Discriminadores;
using FireForce.Data.Models.Fichas;
using FireForce.Data.Models.Salidas.Planillas.Servicios;
using FireForce.Data.Models.Personas;
using FireForce.Data.Models.Salidas.Planillas;
using FireForce.Data.Models.Grupos.Dependencias.Comunicaciones;
using FireForce.Data.Models.Grupos.Dependencias;
using FireForce.Data.Models.Objetos.Componentes;
using FireForce.Data.Models.Fichas.Componentes;
using FireForce.Data.Models.Objetos;
using FireForce.Data.Models.Imagenes;
using FireForce.Data.Models.Salidas.Planillas.Incendios;
using FireForce.Data.Models.Grupos.FuerzasIntervinientes;
using FireForce.Data.Models.Salidas.Componentes;
using FireForce.Data.Models.Socios.Componentes;
using FireForce.Data.Models.Grupos.Brigadas;
using FireForce.Data.Models.Grupos.Dependencias.EquiposAutonomos;
using FireForce.Data.Models.Socios.Componentes.Pagos;
using FireForce.Data.Models.Socios;
using FireForce.Data.Models.Vehiculos;
using FireForce.Data.Models.Vehiculos.Flota;
using FireForce.Data.Models.Otros.Partes;
using FireForce.Data.Models.Otros.Firmas;
using FireForce.Data.Models.Usuarios;

namespace FireForce.Data
{
    /// <remarks>
    /// Hereda de <see cref=\"IdentityDbContext{TUser, TRole, TKey}\"/> para que las cuentas de usuario
    /// (ASP.NET Core Identity) vivan en la misma base y puedan relacionarse con las fichas de personal.
    /// </remarks>
    public class BomberosDbContext : IdentityDbContext<Usuario, IdentityRole<int>, int>
    {
        // Fichas de personal (una tabla, discriminada por Tipo). Los datos de la persona están en Usuario.
        public DbSet<Ficha> Fichas { get; set; }

        public DbSet<Bombero> Bomberos { get; set; }
        public DbSet<DamnificadoSalida> Damnificados { get; set; }
        public DbSet<ComisionDirectiva> ComisionDirectivas { get; set; }
        public DbSet<Cobrador> Cobradores { get; set; }

        // Personas Assets

        public DbSet<Contacto> Contactos { get; set; }
        public DbSet<OcupanteVehiculo> OcupantesVehiculos { get; set; }

        // Socios

        public DbSet<Socio> Socios { get; set; }

        // Socios Assets

        public DbSet<MovimientoSocio> HistorialSocios { get; set; }
        public DbSet<PagoSocio> PagoSocio { get; set; }
        public DbSet<PagoEfectivo> PagosEfectivo { get; set; }

        // Dependencias (Departamentos)

        public DbSet<Dependencia> Dependencias { get; set; }

        // Equipos Autonomos

        public DbSet<EquipoAutonomo> EquiposAutonomos { get; set; }
        public DbSet<MovimientoEquipoAutonomo> MovimientosEquiposAutonomos { get; set; }
        // Vehiculos

        public DbSet<Movil> Moviles { get; set; }
        public DbSet<VehiculoPersonal> VehiculosPersonales { get; set; }

        // Imagenes

        public DbSet<Imagen> Imagen { get; set; }
        public DbSet<ImagenPersonal> ImagenesBomberos { get; set; }
        public DbSet<ImagenVehiculoSalida> ImagenesVehiculo { get; set; }

        // Seguros

        public DbSet<SeguroVivienda> SegurosSalidas { get; set; }
        public DbSet<SeguroVehiculo> SeguroVehiculos { get; set; }

        public DbSet<EmbarcacionAfectada> EmbarcacionesAfectadas { get; set; }
        public DbSet<VehiculoAfectado> VehiculosDamnificados { get; set; }

        // Salidas 
        public DbSet<Accidente> Accidentes { get; set; }
        public DbSet<FactorClimatico> FactoresClimaticos { get; set; }
        public DbSet<RescatePersona> RescatePersonas { get; set; }
        public DbSet<RescateAnimal> RescateAnimales { get; set; }
        public DbSet<IncendioComercio> IncendiosComercios { get; set; }
        public DbSet<IncendioEstablecimientoEducativo> IncendiosEstablecimientosEducativos { get; set; }
        public DbSet<IncendioEstablecimientoPublico> IncendiosEstablecimientosPublicos { get; set; }
        public DbSet<IncendioForestal> IncendiosForestales { get; set; }
        public DbSet<IncendioHospitalesYClinicas> IncendiosHospitalesYClinicas { get; set; }
        public DbSet<IncendioIndustria> IncendiosIndustrias { get; set; }
        public DbSet<IncendioVivienda> IncendiosViviendas { get; set; }
        public DbSet<ServicioEspecialRetiradoDeObito> ServicioEspecialRetiradoDeObito { get; set; }
        public DbSet<MaterialPeligroso> MaterialesPeligrosos { get; set; }
        public DbSet<ServicioEspecialRepresentacion> ServicioEspecialesRespresentaciones { get; set; }
        public DbSet<ServicioEspecialPrevencion> ServicioEspecialPrevenciones { get; set; }
        public DbSet<ServicioEspecialCapacitacion> ServicioEspecialCapacitacion { get; set; }
        public DbSet<ServicioEspecialColocacionDriza> ServicioEspecialColocacionDriza { get; set; }
        public DbSet<ServicioEspecialSuministroAgua> ServicioEspecialSuministroAgua { get; set; }
        public DbSet<ServicioEspecialFalsaAlarma> ServicioEspecialFalsaAlarma { get; set; }
        public DbSet<ServicioEspecialColaboracionFuerzasSeguridad> ServicioEspecialColaboracionFuerzasSeguridad { get; set; }
        public DbSet<MovilSalida> MovilesSalida { get; set; }
        public DbSet<BomberoSalida> BomberosSalida { get; set; }
        public DbSet<AnimalSalida> AnimalesSalida { get; set; }
        public DbSet<Material> Materiales { get; set; }

        public DbSet<MovimientoMaterial> Movimientos { get; set; }
        public DbSet<Embarcacion> Embarcacion { get; set; }
        public DbSet<Comunicacion> Comunicacion { get; set; }
        public DbSet<AscensoBombero> AscensoBomberos { get; set; }
        public DbSet<Licencia> Licencias { get; set; }
        public DbSet<Sancion> Sanciones { get; set; }

        // Fuerzas

        public DbSet<FuerzaInterviniente> Fuerzas { get; set; }
        public DbSet<FuerzaIntervinienteSalida> FuerzasIntervinientesPorSalida { get; set; }

        // Brigada

        public DbSet<Brigada> Brigadas { get; set; }

        // Tablas para Relacion Muchos a Muchos

        public DbSet<BomberoDependencia> BomberosPorDependencia { get; set; }
        public DbSet<BomberoBrigada> BomberosPorBrigada { get; set; }

        // Propiedad experimental
        public DbSet<Salida> Salidas { get; set; }

        // Otra Propiedad experimental para el servicio de VehiculoSalida
        public DbSet<VehiculoSalida> VehiculoSalidas { get; set; }

        // Partes de Vehiculo
        public DbSet<ParteVehiculo> PartesVehiculo { get; set; }

        // Incidentes (Firmas)

        public DbSet<IncidenteBase> Incidentes { get; set; }
        public DbSet<IncidenteMovil> IncidentesMoviles { get; set; }
        public DbSet<IncidenteDependencia> IncidentesDependencias { get; set; }
        public DbSet<Tarea> Tareas { get; set; }
        public DbSet<MovimientoIncidente> MovimientosIncidente { get; set; }

        public BomberosDbContext(DbContextOptions<BomberosDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Obligatorio: configura las tablas de Identity (usuarios, roles, logins externos).
            base.OnModelCreating(modelBuilder);

            // --- Usuario: la persona, con sus datos comunes ---
            modelBuilder.Entity<Usuario>(usuario =>
            {
                // El documento identifica a la persona y es con lo que ingresa.
                usuario.HasIndex(u => u.Documento).IsUnique();

                // El correo institucional habilita el ingreso con Microsoft: no puede repetirse.
                usuario.HasIndex(u => u.CorreoInstitucional).IsUnique();

                usuario.Property(u => u.Sexo).HasConversion<string>().HasMaxLength(255);
                usuario.Property(u => u.GrupoSanguineo).HasConversion<string>().HasMaxLength(255);

                usuario.HasOne(u => u.Contacto)
                    .WithOne(c => c.Usuario)
                    .HasForeignKey<Contacto>(c => c.UsuarioId)
                    .OnDelete(DeleteBehavior.Cascade);

                usuario.HasOne(u => u.Imagen)
                    .WithOne(i => i.Usuario)
                    .HasForeignKey<ImagenPersonal>(i => i.UsuarioId)
                    .OnDelete(DeleteBehavior.Cascade);

                usuario.HasMany(u => u.VehiculosPersonales)
                    .WithOne(v => v.Usuario)
                    .HasForeignKey(v => v.UsuarioId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // --- Fichas de personal ---
            modelBuilder.Entity<Ficha>(ficha =>
            {
                // Una sola tabla para todas las fichas (TPH), discriminada por Tipo.
                ficha.ToTable("Fichas");
                ficha.HasKey(p => p.FichaId);

                // Una persona puede tener varias fichas (ex bombero que integra la comisión),
                // pero no dos del mismo tipo. No se puede borrar un usuario que tiene fichas.
                ficha.HasOne(p => p.Usuario)
                    .WithMany(u => u.Fichas)
                    .HasForeignKey(p => p.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                ficha.HasIndex(p => new { p.UsuarioId, p.Tipo }).IsUnique();

                // La persona se carga siempre con su ficha: ficha.Usuario nunca es null.
                ficha.Navigation(p => p.Usuario).AutoInclude();
            });

            // Todas las fichas comparten tabla, y Bombero, Cobrador y Comisión tienen cada uno su
            // Estado y su Grado. El nombre de esas columnas se fija acá: si se deja a la convención,
            // EF decide cuál lleva prefijo según el orden de los tipos y puede cambiarlo solo.
            modelBuilder.Entity<Bombero>(bombero =>
            {
                bombero.Property(b => b.Estado).HasColumnName("BomberoEstado");
                bombero.Property(b => b.Grado).HasColumnName("BomberoGrado");
            });
            modelBuilder.Entity<Cobrador>()
                .Property(c => c.Estado).HasColumnName("CobradorEstado");
            modelBuilder.Entity<ComisionDirectiva>(comision =>
            {
                comision.Property(c => c.Estado).HasColumnName("ComisionEstado");
                comision.Property(c => c.Grado).HasColumnName("ComisionGrado");
            });

            // Lo mismo en las otras jerarquías de una sola tabla (salidas y vehículos): cuando dos
            // tipos tienen una propiedad con el mismo nombre, la columna lleva el tipo adelante.
            // Se fija el nombre, en PascalCase, para que no dependa de la convención de EF.
            modelBuilder.Entity<Accidente>().Property(x => x.Tipo).HasColumnName("AccidenteTipo");
            modelBuilder.Entity<FactorClimatico>().Property(x => x.Evacuacion).HasColumnName("FactorClimaticoEvacuacion");
            modelBuilder.Entity<FactorClimatico>().Property(x => x.Tipo).HasColumnName("FactorClimaticoTipo");
            modelBuilder.Entity<VehiculoAfectado>().Property(x => x.Observaciones).HasColumnName("VehiculoAfectadoObservaciones");
            modelBuilder.Entity<IncendioEstablecimientoEducativo>().Property(x => x.TipoLugar).HasColumnName("IncendioEstablecimientoEducativoTipoLugar");
            modelBuilder.Entity<IncendioEstablecimientoPublico>().Property(x => x.TipoLugar).HasColumnName("IncendioEstablecimientoPublicoTipoLugar");
            modelBuilder.Entity<IncendioForestal>().Property(x => x.TipoLugar).HasColumnName("IncendioForestalTipoLugar");
            modelBuilder.Entity<IncendioHospitalesYClinicas>().Property(x => x.TipoLugar).HasColumnName("IncendioHospitalesYClinicasTipoLugar");
            modelBuilder.Entity<IncendioIndustria>().Property(x => x.TipoLugar).HasColumnName("IncendioIndustriaTipoLugar");
            modelBuilder.Entity<IncendioVivienda>().Property(x => x.TipoLugar).HasColumnName("IncendioViviendaTipoLugar");
            modelBuilder.Entity<ServicioEspecialColocacionDriza>().Property(x => x.NombreEstablecimiento).HasColumnName("ServicioEspecialColocacionDrizaNombreEstablecimiento");
            modelBuilder.Entity<ServicioEspecialColocacionDriza>().Property(x => x.TipoLugar).HasColumnName("ServicioEspecialColocacionDrizaTipoLugar");
            modelBuilder.Entity<ServicioEspecialFalsaAlarma>().Property(x => x.Detalles).HasColumnName("ServicioEspecialFalsaAlarmaDetalles");

            // Relaciónes 1:1


            // --- Configuración para VehiculoAfectado ---
            modelBuilder.Entity<VehiculoAfectado>(entity =>
            {
                // Uno a uno: un vehículo afectado puede tener un seguro, que apunta a él y se borra
                // con él. Antes había además una clave del vehículo al seguro, con la que EF no
                // podía guardar los dos juntos.
                entity.HasOne(va => va.Seguro)
                      .WithOne(s => s.Vehiculo)
                      .HasForeignKey<SeguroVehiculo>("VehiculoId")
                      .OnDelete(DeleteBehavior.Cascade);

                // Muchos a uno: la salida en la que se registró. Se borra con la salida, como sus
                // damnificados.
                entity.HasOne(va => va.Salida)
                      .WithMany(s => s.VehiculosAfectados)
                      .HasForeignKey(va => va.SalidaId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Relaciónes 1:N (uno a muchos)

            // Relación uno a muchos entre EquipoAutonomo y MovimientoEquipoAutonomo
            modelBuilder.Entity<MovimientoEquipoAutonomo>()
                .HasOne(me => me.EquipoAutonomo)      // Un movimiento tiene un equipo autónomo
                .WithMany(e => e.Movimientos)         // Un equipo autónomo tiene muchos movimientos
                .HasForeignKey(me => me.EquipoAutonomoId) // Clave foránea en MovimientoEquipoAutonomo
                .OnDelete(DeleteBehavior.Cascade);    // Borrado en cascada si se borra el equipo autónomo

            // Relación uno a muchos entre Bombero y Licencia
            modelBuilder.Entity<Licencia>()
                .HasOne(l => l.BomberoAfectado)       // Una licencia tiene un bombero
                .WithMany(b => b.Licencias)           // Un bombero tiene muchas licencias
                .HasForeignKey(l => l.BomberoId)      // Clave foránea en Licencia
                .OnDelete(DeleteBehavior.Restrict);   // Esto evita borrado en cascada

            // Índices únicos. Los servicios comprueban antes cada valor y devuelven un conflicto;
            // el índice cubre lo que pasa entre la comprobación y el guardado.
            modelBuilder.Entity<Salida>().HasIndex(s => new { s.AnioNumeroParte, s.NumeroParte }).IsUnique();
            modelBuilder.Entity<Material>().HasIndex(m => m.Codigo).IsUnique();
            modelBuilder.Entity<FuerzaInterviniente>().Property(f => f.NombreFuerza).HasMaxLength(255);
            modelBuilder.Entity<FuerzaInterviniente>().HasIndex(f => f.NombreFuerza).IsUnique();

            // Quién confirmó o rechazó un pago. Un usuario con pagos resueltos no se puede borrar:
            // la autoría no se pierde.
            modelBuilder.Entity<PagoSocio>()
                .HasOne(p => p.ResueltoPor)
                .WithMany()
                .HasForeignKey(p => p.ResueltoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            // El historial de un socio es una jerarquía de una sola tabla. El discriminador se
            // llama Tipo, como en las demás; sus valores son los nombres de las clases.
            modelBuilder.Entity<MovimientoSocio>().HasDiscriminator<string>("Tipo");

            // El material de un movimiento del depósito, con su clave a la vista.
            modelBuilder.Entity<MovimientoMaterial>()
                .HasOne(m => m.Material)
                .WithMany()
                .HasForeignKey(m => m.MaterialId);

            // Relación uno a muchos entre Socio y HistorialSocio
            modelBuilder.Entity<MovimientoSocio>()
                .HasOne(hs => hs.Socio)               // Un historial pertenece a un socio
                .WithMany(s => s.Historial)         // Un socio tiene muchos movimientos en su historial
                .HasForeignKey(hs => hs.SocioId)      // Clave foránea en HistorialSocio
                .OnDelete(DeleteBehavior.Restrict); // Impide borrar el socio si tiene movimientos

            // Relación uno a muchos entre Socio y PagoSocio

            modelBuilder.Entity<PagoSocio>()
                .HasOne(ps => ps.Socio)               // Un pago pertenece a un socio
                .WithMany(s => s.Pagos)               // Un socio tiene muchos pagos
                .HasForeignKey(ps => ps.SocioId)      // Clave foránea en PagoSocio
                .OnDelete(DeleteBehavior.Restrict);    // Impide borrar el socio si tiene pagos

            // --- Configuración para FuerzaIntervinienteSalida ---
            modelBuilder.Entity<FuerzaIntervinienteSalida>(entity =>
            {
                // Relación Muchos a Uno: Muchas intervenciones pertenecen a UNA Salida.
                entity.HasOne(fis => fis.Salida)
                      .WithMany(s => s.FuerzasIntervinientes)
                      .HasForeignKey(fis => fis.SalidaId)
                      .OnDelete(DeleteBehavior.Cascade); // Si se borra la Salida, se borra la intervención.

                // Relación Muchos a Uno: Muchas intervenciones son de UNA FuerzaInterviniente.
                entity.HasOne(fis => fis.Fuerzainterviniente)
                      .WithMany() // Asumiendo que FuerzaInterviniente no tiene lista de intervenciones
                      .HasForeignKey(fis => fis.FuerzaIntervinienteId)
                      .OnDelete(DeleteBehavior.Restrict); // No permitir borrar una Fuerza si tiene intervenciones.
            });

            // --- Configuración para DamnificadoSalida ---
            modelBuilder.Entity<DamnificadoSalida>(entity =>
            {
                // Relación Muchos a Uno: Muchos damnificados pertenecen a UNA Salida.
                entity.HasOne(d => d.Salida)
                      .WithMany(s => s.Damnificados)
                      .HasForeignKey(d => d.SalidaId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Relación Muchos a Uno (Opcional): Un damnificado PUEDE ser atendido por UNA FuerzaIntervinienteSalida.
                entity.HasOne(d => d.FuerzaInterviniente)
                      .WithMany(fis => fis.Damnificados)
                      .HasForeignKey(d => d.FuerzaIntervinienteId)
                      .IsRequired(false) // Indica que la relación es opcional (FK puede ser NULL).
                      .OnDelete(DeleteBehavior.SetNull); // Si se borra la intervención, el FK en damnificado se pone a NULL.
            });

            // --- Incidentes (Firmas) ---

            modelBuilder.Entity<IncidenteBase>(entity =>
            {
                // Quien reporta: cualquier Persona, no solo bomberos.
                entity.HasOne(i => i.Solicitante)
                      .WithMany()
                      .HasForeignKey(i => i.SolicitanteId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Encargado del móvil o de la dependencia. Se asigna al crear y no cambia:
                // derivar a otro departamento se hace creando una Tarea.
                entity.HasOne(i => i.Encargado)
                      .WithMany()
                      .HasForeignKey(i => i.EncargadoId)
                      .OnDelete(DeleteBehavior.Restrict);

                // La bitácora muere con el incidente.
                entity.HasMany(i => i.Movimientos)
                      .WithOne(m => m.Incidente)
                      .HasForeignKey(m => m.IncidenteId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Las tareas no: no se borra un incidente que ya derivó trabajo a otro departamento.
                entity.HasMany(i => i.Tareas)
                      .WithOne(t => t.Incidente)
                      .HasForeignKey(t => t.IncidenteId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<IncidenteMovil>()
                .HasOne(i => i.Vehiculo)
                .WithMany()
                .HasForeignKey(i => i.VehiculoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<IncidenteDependencia>()
                .HasOne(i => i.Dependencia)
                .WithMany()
                .HasForeignKey(i => i.DependenciaId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Tarea>(entity =>
            {
                // Departamento destino de la derivación.
                entity.HasOne(t => t.Dependencia)
                      .WithMany()
                      .HasForeignKey(t => t.DependenciaId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(t => t.Encargado)
                      .WithMany()
                      .HasForeignKey(t => t.EncargadoId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Encadenamiento de derivaciones sucesivas (subtareas).
                entity.HasOne(t => t.TareaPadre)
                      .WithMany(t => t.Tareas)
                      .HasForeignKey(t => t.TareaPadreId)
                      .IsRequired(false)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MovimientoIncidente>()
                .HasOne(m => m.Autor)
                .WithMany()
                .HasForeignKey(m => m.AutorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relaciones mucho a muchos

            //Dependencia

            modelBuilder.Entity<BomberoDependencia>()
                .HasKey(bd => new { bd.BomberoId, bd.DependenciaId });

            modelBuilder.Entity<BomberoDependencia>()
                .HasOne(bd => bd.Bombero)
                .WithMany(b => b.Dependencias)
                .HasForeignKey(bd => bd.BomberoId);

            modelBuilder.Entity<BomberoDependencia>()
                .HasOne(bd => bd.Dependencia)
                .WithMany(d => d.Bomberos)
                .HasForeignKey(bd => bd.DependenciaId);

            //Brigadas

            modelBuilder.Entity<BomberoBrigada>()
            .HasKey(bb => new { bb.BomberoId, bb.BrigadaId }); // Configura la clave primaria compuesta

            modelBuilder.Entity<BomberoBrigada>()
                .HasOne(bb => bb.Bombero)
                .WithMany(b => b.Brigadas)
                .HasForeignKey(bb => bb.BomberoId);

            modelBuilder.Entity<BomberoBrigada>()
                .HasOne(bb => bb.Brigada)
                .WithMany(b => b.Bomberos) // Asegúrate de que en Brigada tienes una colección de BomberoBrigada
                .HasForeignKey(bb => bb.BrigadaId);

            // --- Configuración para OcupanteVehiculo (la tabla intermedia) ---
            modelBuilder.Entity<OcupanteVehiculo>(entity =>
            {
                // Relación Muchos a Uno: Muchos registros de "Ocupante" pertenecen a UN VehiculoAfectado.
                entity.HasOne(ov => ov.VehiculoAfectado)
                      .WithMany(va => va.Ocupantes) // La lista en VehiculoAfectado
                      .HasForeignKey(ov => ov.VehiculoAfectadoId)
                      .OnDelete(DeleteBehavior.Cascade); // Si se borra el vehículo, se borran sus ocupantes.

                // Relación Uno a Uno: Un registro de "Ocupante" corresponde a UN Damnificado.
                entity.HasOne(ov => ov.Damnificado)
                      .WithOne(d => d.OcupanteInfo) // La propiedad de navegación en DamnificadoSalida
                      .HasForeignKey<OcupanteVehiculo>(ov => ov.DamnificadoSalidaId)
                      .OnDelete(DeleteBehavior.Cascade); // Si se borra el damnificado, se borra su registro como ocupante.
            });

            //Unique

            //Brigadas

            modelBuilder.Entity<Brigada>()
                .HasIndex(b => b.NombreBrigada)
                .IsUnique();

            //Movil

            modelBuilder.Entity<Movil>()
            .HasIndex(m => m.NumeroMovil)
            .IsUnique();

            //Embarcacion

            modelBuilder.Entity<Embarcacion>()
            .HasIndex(e => e.NumeroMovil)
            .IsUnique();

            //Bombero

            modelBuilder.Entity<Bombero>()
                .HasIndex(b => b.NumeroLegajo)
                .IsUnique();

            // ParteVehiculo
            modelBuilder.Entity<ParteVehiculo>()
                .HasIndex(pv => new { pv.Nombre, pv.Tipo })
                .IsUnique();

            // Enum Discriminadores

            modelBuilder.Entity<Ficha>()
                .Property(p => p.Tipo)
                .HasConversion<int>();

            modelBuilder.Entity<Seguro>()
                .Property(s => s.Tipo)
                .HasConversion<int>();

            modelBuilder.Entity<Imagen>()
                .Property(i => i.Tipo)
                .HasConversion<int>();

            modelBuilder.Entity<Vehiculo>()
                .Property(v => v.Discriminador)
                .HasConversion<int>();

            modelBuilder.Entity<Salida>()
                .Property(s => s.TipoEmergencia)
                .HasConversion<int>();

            modelBuilder.Entity<PagoSocio>()
            .Property(p => p.Tipo)
            .HasConversion<int>();

            modelBuilder.Entity<IncidenteBase>()
                .Property(i => i.Tipo)
                .HasConversion<int>();

            //Discriminacion (Pasada a ENUM)

            modelBuilder.Entity<Ficha>()
                .HasDiscriminator(p => p.Tipo)
                .HasValue<Bombero>(TipoFicha.Bombero)
                .HasValue<ComisionDirectiva>(TipoFicha.ComisionDirectiva)
                .HasValue<Cobrador>(TipoFicha.Cobrador);

            modelBuilder.Entity<Seguro>()
                .HasDiscriminator(s => s.Tipo)
                .HasValue<SeguroVivienda>(TipoSeguro.SeguroSalida)
                .HasValue<SeguroVehiculo>(TipoSeguro.SeguroVehiculo);

            modelBuilder.Entity<Imagen>()
                .HasDiscriminator(i => i.Tipo)
                .HasValue<ImagenPersonal>(TipoImagen.ImagenPersonal)
                .HasValue<ImagenVehiculoSalida>(TipoImagen.ImagenVehiculoSalida)
                .HasValue<CertificadoMedico>(TipoImagen.ImagenCertificadoMedico);

            modelBuilder.Entity<Salida>()
                .HasDiscriminator(s => s.TipoEmergencia)
                .HasValue<Accidente>(TipoDeEmergencia.Accidente)
                .HasValue<FactorClimatico>(TipoDeEmergencia.FactorClimatico)
                .HasValue<MaterialPeligroso>(TipoDeEmergencia.MaterialPeligroso)
                .HasValue<ServicioEspecialRepresentacion>(TipoDeEmergencia.ServicioEspecialRepresentacion)
                .HasValue<RescateAnimal>(TipoDeEmergencia.RescateAnimal)
                .HasValue<RescatePersona>(TipoDeEmergencia.RescatePersona)
                .HasValue<IncendioComercio>(TipoDeEmergencia.IncendioComercio)
                .HasValue<IncendioEstablecimientoEducativo>(TipoDeEmergencia.IncendioEstablecimientoEducativo)
                .HasValue<IncendioEstablecimientoPublico>(TipoDeEmergencia.IncendioEstablecimientoPublico)
                .HasValue<IncendioForestal>(TipoDeEmergencia.IncendioForestal)
                .HasValue<IncendioHospitalesYClinicas>(TipoDeEmergencia.IncendioHospitalesYClinicas)
                .HasValue<IncendioIndustria>(TipoDeEmergencia.IncendioIndustria)
                .HasValue<IncendioVivienda>(TipoDeEmergencia.IncendioVivienda)
                .HasValue<ServicioEspecialPrevencion>(TipoDeEmergencia.ServicioEspecialPrevencion)
                .HasValue<Incendio>(TipoDeEmergencia.Incendio)
                .HasValue<IncendioAeronaves>(TipoDeEmergencia.IncendioAeronaves)
                .HasValue<ServicioEspecialCapacitacion>(TipoDeEmergencia.ServicioEspecialCapacitacion)
                .HasValue<ServicioEspecialColocacionDriza>(TipoDeEmergencia.ServicioEspecialColocacionDriza)
                .HasValue<ServicioEspecialSuministroAgua>(TipoDeEmergencia.ServicioEspecialSuministroAgua)
                .HasValue<ServicioEspecialFalsaAlarma>(TipoDeEmergencia.ServicioEspecialFalsaAlarma)
                .HasValue<ServicioEspecialRetiradoDeObito>(TipoDeEmergencia.ServicioEspecialRetiradoDeObito)
                .HasValue<ServicioEspecialColaboracionFuerzasSeguridad>(TipoDeEmergencia.ServicioEspecialColaboracionFuerzasSeguridad);

            modelBuilder.Entity<Vehiculo>()
                .HasDiscriminator(v => v.Discriminador)
                .HasValue<VehiculoAfectado>(TipoVehiculo.VehiculoDamnificado)
                .HasValue<VehiculoPersonal>(TipoVehiculo.VehiculoPersonal)
                .HasValue<Movil>(TipoVehiculo.Movil)
                .HasValue<VehiculoAfectado>(TipoVehiculo.VehiculoAfectado)
                .HasValue<Embarcacion>(TipoVehiculo.Embarcacion);

            modelBuilder.Entity<PagoSocio>()
                .HasDiscriminator(p => p.Tipo)
                .HasValue<PagoEfectivo>(TipoPagoSocio.Efectivo);

            modelBuilder.Entity<IncidenteBase>()
                .HasDiscriminator(i => i.Tipo)
                .HasValue<IncidenteMovil>(TipoDeIncidente.Movil)
                .HasValue<IncidenteDependencia>(TipoDeIncidente.Dependencia);

            // Configuracion de Realaciones al Borrarse

            modelBuilder.Entity<Comunicacion>()
                .HasOne(c => c.Bombero)
                .WithOne(b => b.Handie)
                .HasForeignKey<Bombero>(ei => ei.EquipoId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            modelBuilder.Entity<ImagenVehiculoSalida>()
                .HasOne(i => i.Vehiculo)
                .WithOne(v => v.Imagen)
                .HasForeignKey<VehiculoSalida>(v => v.ImagenId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            modelBuilder.Entity<Bombero>()
                .HasMany(bo => bo.VehiculosEncargado)
                .WithOne(ve => ve.Encargado)
                .HasForeignKey(ve => ve.EncargadoId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            modelBuilder.Entity<Comunicacion>()
                .HasOne(c => c.Movil)
                .WithOne(b => b.HandieMovil)
                .HasForeignKey<Movil>(ei => ei.EquipoId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // Configuración de la relación uno a muchos entre Salida y MovilSalida
            modelBuilder.Entity<MovilSalida>()
                .HasOne(ms => ms.Salida)
                .WithMany(s => s.Moviles)
                .HasForeignKey(ms => ms.SalidaId);

            // Configuración de la relación uno a muchos entre Salida y BomberoSalida
            modelBuilder.Entity<BomberoSalida>()
                .HasOne(bs => bs.Salida)
                .WithMany(s => s.CuerpoParticipante) // Asegúrate de que Salida tenga una colección BomberosSalidas
                .HasForeignKey(bs => bs.SalidaId);

            // Enum Conversiones a INT (Enteros)

            // ParteVehiculo - Enum TipoParteVehiculo
            modelBuilder.Entity<ParteVehiculo>()
                .Property(pv => pv.Tipo)
                .HasConversion<int>();

            // Bombero - Enum EscalafonJerarquico (Grado)

            modelBuilder
                .Entity<Bombero>()
                .Property(b => b.Grado)
                .HasConversion<int>();

            // Comision Directiva - Enum GradoComisionDirectiva (Grado)

            modelBuilder
                .Entity<ComisionDirectiva>()
                .Property(b => b.Grado)
                .HasConversion<int>();

            // Licencia - Enum TipoLicencia

            modelBuilder
                .Entity<Licencia>()
                .Property(p => p.TipoLicencia)
                .HasConversion<int>();

            // Sancion - Enum AreaSancion

            modelBuilder
                .Entity<Sancion>()
                .Property(S => S.SancionArea)
                .HasConversion<int>();

            // Cobrador - Enum ZonasAsignadas

            modelBuilder
                .Entity<Cobrador>()
                .Property(c => c.ZonasAsignadas)
                .HasConversion<int>();

            // Cobrador - Enum EstadoCobrador

            modelBuilder
                .Entity<Cobrador>()
                .Property(c => c.Estado)
                .HasConversion<int>();

            // PagoSocio - Enum EstadoPago

            modelBuilder
                .Entity<PagoSocio>()
                .Property(ps => ps.Estado)
                .HasConversion<int>();

            // Socio - Enum EstadoSocio

            modelBuilder
                .Entity<Socio>()
                .Property(s => s.EstadoSocio)
                .HasConversion<int>();

            // Socio - Enum TipoSocio

            modelBuilder.Entity<Socio>()
                .Property(s => s.Tipo)
                .HasConversion<int>();

            // Socio - Enum FrecuenciaDePago

            modelBuilder
                .Entity<Socio>()
                .Property(s => s.FrecuenciaDePago)
                .HasConversion<int>();

            // Socio - Enum FormaDePago
            modelBuilder
                .Entity<Socio>()
                .Property(s => s.FormaPago)
                .HasConversion<int>();

            // MovimientoCambioCuota - Enum TipoEstadoSocio

            modelBuilder
                .Entity<MovimientoCambioEstado>()
                .Property(he => he.Estado)
                .HasConversion<int>();

            // MovimientoCambioCuota - Enum FrecuenciaDePago

            modelBuilder
                .Entity<MovimientoCambioCuota>()
                .Property(hc => hc.FrecuenciaDePago)
                .HasConversion<int>();

            // MovimientoCambioCuota - Enum FormaDePago

            modelBuilder
                .Entity<MovimientoCambioCuota>()
                .Property(mc => mc.FormaDePago)
                .HasConversion<int>();

            // Enum Conversiones a String (Texto)

            // Movil - Enum TipoDireccion

            modelBuilder
                .Entity<Movil>()
                .Property(m => m.TipoDireccion)
                .HasConversion<string>()
                .HasMaxLength(255);

            // Movil - Enum TipoTension

            modelBuilder
                .Entity<Movil>()
                .Property(m => m.TensionCElectrico)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Movil>()
                .Property(m => m.CajaVelocidades)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<ComisionDirectiva>()
                .Property(c => c.Grado)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
               .Entity<MovimientoMaterial>()
               .Property(m => m.TipoMovimiento)
               .HasConversion<string>()
               .HasMaxLength(255);

            modelBuilder
                .Entity<Licencia>()
                .Property(p => p.EstadoLicencia)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Bombero>()
                .Property(b => b.Dotacion)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<ComisionDirectiva>()
                .Property(c => c.Estado)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Bombero>()
                .Property(b => b.Estado)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<ServicioEspecialRepresentacion>()
                .Property(s => s.TipoRepresentacion)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<ServicioEspecialPrevencion>()
                .Property(s => s.TipoPrevencion)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<ServicioEspecial>()
                .Property(s => s.TipoOrganizacion)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<RescateAnimal>()
                .Property(r => r.LugarRescateAnimal)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Salida>()
                .Property(s => s.TipoZona)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<RescatePersona>()
                .Property(r => r.LugarRescatePersona)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<IncendioVivienda>()
                .Property(i => i.TipoLugar)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
            .Entity<AscensoBombero>()
            .Property(b => b.GradoAntiguo)
            .HasConversion<string>()
            .HasMaxLength(255);

            modelBuilder
            .Entity<AscensoBombero>()
            .Property(b => b.GradoAscenso)
            .HasConversion<string>()
            .HasMaxLength(255);


            modelBuilder
                .Entity<IncendioIndustria>()
                .Property(i => i.TipoLugar)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<IncendioHospitalesYClinicas>()
                .Property(i => i.TipoLugar)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<IncendioForestal>()
                .Property(i => i.TipoLugar)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Sancion>()
                .Property(S => S.TipoSancion)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<IncendioEstablecimientoPublico>()
                .Property(i => i.TipoLugar)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<IncendioEstablecimientoEducativo>()
                .Property(i => i.TipoLugar)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<IncendioComercio>()
                .Property(i => i.TipoLugar)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<IncendioVivienda>()
                .Property(i => i.TipoLugar)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Incendio>()
                .Property(i => i.TipoEvacuacion)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Incendio>()
                .Property(i => i.TipoSuperficieAfectada)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Incendio>()
                .Property(i => i.SuperficieAfectadaCausa)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Incendio>()
                .Property(i => i.TipoAbertura)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Incendio>()
                .Property(i => i.TipoTecho)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<FactorClimatico>()
                .Property(f => f.Tipo)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<FactorClimatico>()
                .Property(f => f.Evacuacion)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<FactorClimatico>()
                .Property(f => f.Superficie)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Accidente>()
                .Property(a => a.Tipo)
                .HasConversion<string>()
                .HasMaxLength(255);


            modelBuilder
                .Entity<BomberoSalida>()
                .Property(b => b.Grado)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<DamnificadoSalida>()
                .Property(d => d.Sexo)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<VehiculoSalida>()
                .Property(m => m.Estado)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<MaterialPeligroso>()
                .Property(m => m.Tipo)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Accidente>()
                .Property(a => a.CondicionesClimaticas)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Comunicacion>()
                .Property(c => c.Estado)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<MovilSalida>()
                .Property(d => d.DotacionSalida)
                .HasConversion<string>()
                .HasMaxLength(255);

            // Incidentes (Firmas). Se guardan como string y no como int para que renumerar los
            // enums no corrompa los datos: CategoriaIncidente ya fue renumerado una vez.

            modelBuilder
                .Entity<IncidenteBase>()
                .Property(i => i.Categoria)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<IncidenteBase>()
                .Property(i => i.Estado)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<Tarea>()
                .Property(t => t.Estado)
                .HasConversion<string>()
                .HasMaxLength(255);

            modelBuilder
                .Entity<MovimientoIncidente>()
                .Property(m => m.Tipo)
                .HasConversion<string>()
                .HasMaxLength(255);
        }
    }
}
