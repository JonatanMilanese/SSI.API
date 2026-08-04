// ============================================================
//  SsiContext.cs
//  Es el DbContext principal de la aplicación.
//  Hereda de IdentityDbContext<ApplicationUser> para integrar
//  ASP.NET Core Identity (tablas de usuarios, roles, claims, etc.)
//  más las tablas de negocio propias del sistema SSI.
//
//  Responsabilidades:
//  - Declarar los DbSet (tablas) que usa EF Core
//  - Configurar relaciones, índices y reglas en OnModelCreating
//  - Cargar los datos iniciales (seeds) con HasData
// ============================================================

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SSI.API.Models;

namespace SSI.API.Data
{
    // IdentityDbContext<ApplicationUser> ya incluye las tablas de Identity:
    //   AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetUserClaims, etc.
    // Nosotros extendemos ese contexto con nuestras tablas de negocio.
    public class SsiContext: IdentityDbContext<ApplicationUser>

    {
        // El constructor recibe las opciones configuradas en Program.cs
        // (cadena de conexión, proveedor SQL Server, etc.)
        public SsiContext(DbContextOptions<SsiContext> options) : base(options)
        {
        }

        // == Tablas de negocio ======================================
        // Cada DbSet<T> corresponde a una tabla en la base de datos.
        // EF Core usa el nombre de la propiedad como nombre de tabla por defecto.

        public DbSet<Plan> Planes { get; set; }

        public DbSet<Afiliado> Afiliados { get; set; }

        // Tabla intermedia de la relación N a N entre Afiliado y Plan
        public DbSet<AfiliadoPlan> AfiliadosPlanes { get; set; }

        public DbSet<Cie10> Cie10 { get; set; } = null!;

        public DbSet<Prestador> Prestadores { get; set; }

        public DbSet<Prestacion> Prestaciones { get; set; }

        public DbSet<Institucion> Instituciones { get; set; }

        // Tabla intermedia N a N: Prestador trabaja en Institución
        public DbSet<PrestadorInstitucion> PrestadoresInstituciones { get; set; }

        // Tabla intermedia N a N: Prestador puede realizar Prestación
        public DbSet<PrestadorPrestacion> PrestadoresPrestaciones { get; set; }

        public DbSet<Autorizacion> Autorizaciones { get; set; }

        public DbSet<AfiliadoPrestacionUso> AfiliadosPrestacionesUsos { get; set; }

        public DbSet<AutorizacionRequerimiento> AutorizacionesRequerimientos { get; set; }



        // ============================================================
        //  OnModelCreating
        //  Se ejecuta una sola vez al iniciar la app.
        //  Acá configuramos todo lo que no se puede expresar
        //  solo con Data Annotations en los modelos:
        //   - Índices únicos
        //   - Relaciones con comportamiento de borrado
        //   - Precisión de tipos decimales
        //   - Seeds (datos iniciales)
        // ============================================================
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Importante: llamamos al base PRIMERO para que Identity
            // configure sus propias tablas antes de agregar las nuestras
            base.OnModelCreating(modelBuilder);

            // == Plan =================================================
            // El código de plan debe ser único (no puede haber dos planes con mismo código)
            modelBuilder.Entity<Plan>(
                entity =>
                {
                  entity
                    .HasIndex(p => p.Codigo)
                    .IsUnique();

                    entity
                        .Property(p =>
                            p.PorcentajeCoseguroAfiliado)
                        .HasDefaultValue(0);
                });


            // == CIE10 ================================================
            // El código CIE10 también debe ser único en la tabla
            modelBuilder.Entity<Cie10>()
             .HasIndex(c => c.Codigo)
             .IsUnique();


            // == Afiliado =============================================
            // El número de afiliado es el identificador externo único (ej: "0001-01")
            modelBuilder.Entity<Afiliado>()
                .HasIndex(a =>
                    a.NumeroAfiliado)
                .IsUnique();


            // == AfiliadoPlan (N a N) ==================================
            // Un afiliado no puede tener el mismo plan más de una vez
            modelBuilder.Entity<AfiliadoPlan>()
                .HasIndex(ap => new
                {
                    ap.IdAfiliado,
                    ap.IdPlan
                })
                .IsUnique();

            // Restrict: no se puede borrar un Afiliado si tiene planes asignados
            modelBuilder.Entity<AfiliadoPlan>()
                .HasOne(ap => ap.Afiliado)
                .WithMany(a =>
                    a.PlanesAfiliado)
                .HasForeignKey(ap =>
                    ap.IdAfiliado)
                .OnDelete(
                    DeleteBehavior.Restrict);

            // Restrict: no se puede borrar un Plan si tiene afiliados asignados
            modelBuilder.Entity<AfiliadoPlan>()
                .HasOne(ap => ap.Plan)
                .WithMany(p =>
                    p.AfiliadosPlanes)
                .HasForeignKey(ap =>
                    ap.IdPlan)
                .OnDelete(
                    DeleteBehavior.Restrict);

            // == Prestador =============================================
            // El código de prestador debe ser único
            modelBuilder.Entity<Prestador>()
                .HasIndex(p => p.Codigo)
                .IsUnique();

            // == Prestacion ============================================
            modelBuilder.Entity<Prestacion>(
                entity =>
                {
                    entity
                        .HasIndex(p => p.Codigo)
                        .IsUnique();

                    entity
                        .Property(p => p.Codigo)
                        .IsRequired()
                        .HasMaxLength(20);

                    entity
                        .Property(p =>
                            p.Descripcion)
                        .IsRequired()
                        .HasMaxLength(200);

                    entity
                        .Property(p => p.Tipo)
                        .HasMaxLength(50);

                    // Todos los importes del nomenclador
                    // se guardan en pesos enteros.
                    entity
                        .Property(p =>
                            p.ImporteBase)
                        .HasColumnType(
                            "decimal(18,0)");

                    entity
                        .Property(p =>
                            p.EsPorPresupuesto)
                        .HasDefaultValue(false);
                });

            // == Institución ===========================================
            modelBuilder.Entity<Institucion>()
                .HasIndex(i => i.Codigo)
                .IsUnique();

            // == PrestadorInstitucion (N a N) ==========================
            // Un prestador no puede estar dos veces en la misma institución
            modelBuilder
                .Entity<PrestadorInstitucion>(
                    entity =>
                    {
                        entity.ToTable(
                            "PrestadorInstitucion");

                        entity
                            .HasIndex(pi => new
                            {
                                pi.IdPrestador,
                                pi.IdInstitucion
                            })
                            .IsUnique();

                        entity
                            .HasOne(pi =>
                                pi.Prestador)
                            .WithMany()
                            .HasForeignKey(pi =>
                                pi.IdPrestador)
                            .OnDelete(
                                DeleteBehavior
                                    .Restrict);

                        entity
                            .HasOne(pi =>
                                pi.Institucion)
                            .WithMany()
                            .HasForeignKey(pi =>
                                pi.IdInstitucion)
                            .OnDelete(
                                DeleteBehavior
                                    .Restrict);
                    });

            // == PrestadorPrestacion (N a N) ===========================
            // Configuración por convención de EF (sin cambios adicionales necesarios)

            // == Autorización ==========================================
            modelBuilder.Entity<Autorizacion>(
                entity =>
                {
                    entity
                        .HasIndex(a =>
                            a.NumeroAutorizacion)
                        .IsUnique();

                    entity
                        .HasIndex(a =>
                            a.NumeroSolicitud);

                    entity
                        .Property(a =>
                            a.NumeroSolicitud)
                        .IsRequired()
                        .HasMaxLength(30);

                    entity
                        .Property(a =>
                            a.NumeroAutorizacion)
                        .IsRequired()
                        .HasMaxLength(30);

                    entity
                        .Property(a =>
                            a.Cantidad)
                        .HasDefaultValue(1);

                    entity
                        .Property(a =>
                            a.ImportePresupuesto)
                        .HasColumnType(
                            "decimal(18,0)");

                    entity
                        .Property(a =>
                            a.ValorPrestacion)
                        .HasColumnType(
                            "decimal(18,0)");

                    entity
                        .Property(a =>
                            a.CoseguroAfiliado)
                        .HasColumnType(
                            "decimal(18,0)");

                    entity
                        .Property(a =>
                            a.CoseguroObraSocial)
                        .HasColumnType(
                            "decimal(18,0)");
                });

            // == Uso Anual/Mensual. AfiliadoPrestacionUso ================================
            modelBuilder
                .Entity<AfiliadoPrestacionUso>(
                    entity =>
                    {
                        entity
                            .HasIndex(apu => new
                            {
                                apu.IdAfiliado,
                                apu.IdPrestacion,
                                apu.Anio,
                                apu.Mes
                            })
                            .IsUnique();

                        entity
                            .HasOne(apu =>
                                apu.Afiliado)
                            .WithMany()
                            .HasForeignKey(apu =>
                                apu.IdAfiliado)
                            .OnDelete(
                                DeleteBehavior
                                    .Restrict);

                        entity
                            .HasOne(apu =>
                                apu.Prestacion)
                            .WithMany()
                            .HasForeignKey(apu =>
                                apu.IdPrestacion)
                            .OnDelete(
                                DeleteBehavior
                                    .Restrict);
                    });

            // =================================================
            // AUTORIZACIÓN - REQUERIMIENTO

            modelBuilder
                .Entity<AutorizacionRequerimiento>(
                    entity =>
                    {
                        entity
                            .HasOne(ar =>
                                ar.Autorizacion)
                            .WithMany()
                            .HasForeignKey(ar =>
                                ar.IdAutorizacion)
                            .OnDelete(
                                DeleteBehavior.Restrict);

                        entity
                            .HasOne(ar =>
                                ar.Cie10)
                            .WithMany()
                            .HasForeignKey(ar =>
                                ar.IdCie10)
                            .OnDelete(
                                DeleteBehavior.Restrict);

                        entity
                            .HasOne(ar =>
                                ar.UsuarioRequirente)
                            .WithMany()
                            .HasForeignKey(ar =>
                                ar.IdUsuarioRequirente)
                            .OnDelete(
                                DeleteBehavior.Restrict);

                        entity
                            .HasOne(ar =>
                                ar.UsuarioRespondedor)
                            .WithMany()
                            .HasForeignKey(ar =>
                                ar.IdUsuarioRespondedor)
                            .OnDelete(
                                DeleteBehavior.Restrict);
                    });

            // ============================================================
            //  SEEDS: Datos iniciales que se cargan con dotnet ef database update
            //  Esto garantiza que la app tenga datos mínimos para funcionar
            //  desde el primer deploy sin tener que cargar datos manualmente.
            // ============================================================

            // 1) Roles del sistema (los 5 roles que usa la app)
            modelBuilder
                .Entity<IdentityRole>()
                .HasData(
                    new IdentityRole
                    {
                        Id = "ROLE_ADMIN",
                        Name = "Administrador",
                        NormalizedName =
                            "ADMINISTRADOR"
                    },
                    new IdentityRole
                    {
                        Id = "ROLE_EMPLEADO",
                        Name = "Empleado",
                        NormalizedName =
                            "EMPLEADO"
                    },
                    new IdentityRole
                    {
                        Id = "ROLE_AUDITOR",
                        Name = "Auditor",
                        NormalizedName =
                            "AUDITOR"
                    },
                    new IdentityRole
                    {
                        Id = "ROLE_AFILIADO",
                        Name = "Afiliado",
                        NormalizedName =
                            "AFILIADO"
                    },
                    new IdentityRole
                    {
                        Id = "ROLE_PRESTADOR",
                        Name = "Prestador",
                        NormalizedName =
                            "PRESTADOR"
                    });

            // 2) Planes base del sistema
            modelBuilder.Entity<Plan>()
               .HasData(
                   new Plan
                   {
                       IdPlan = 1,
                       Codigo = "PLN100",
                       Nombre = "Plan 100%",
                       Descripcion =
                           "Cobertura completa en prestaciones médicas básicas.",
                       EsActivo = true,
                       FechaVigenciaDesde =
                           new DateTime(
                               2020,
                               1,
                               1),
                       FechaVigenciaHasta =
                           null,
                       PorcentajeCoseguroAfiliado =
                           0
                   },
                   new Plan
                   {
                       IdPlan = 2,
                       Codigo = "PLN8020",
                       Nombre = "Plan 80/20",
                       Descripcion =
                           "Plan con coseguro 20% en la mayoría de las prestaciones.",
                       EsActivo = true,
                       FechaVigenciaDesde =
                           new DateTime(
                               2020,
                               1,
                               1),
                       FechaVigenciaHasta =
                           null,
                       PorcentajeCoseguroAfiliado =
                           20
                   });


            // 3) Afiliado de prueba para demostración
            modelBuilder.Entity<Afiliado>()
                .HasData(
                    new Afiliado
                    {
                        IdAfiliado = 1,
                        NumeroAfiliado =
                            "0001-01",
                        TipoDocumento =
                            "DNI",
                        NroDocumento =
                            "26731244",
                        Apellido =
                            "Milanese",
                        Nombre =
                            "Jonatan",
                        FechaNacimiento =
                            new DateTime(
                                1986,
                                1,
                                1),
                        Sexo =
                            "M",
                        FechaAlta =
                            new DateTime(
                                2025,
                                1,
                                1),
                        FechaBaja =
                            null,
                        EsActivo =
                            true,
                        Localidad =
                            "Toay"
                    });


            // 4) Asignamos el Plan 100% al afiliado de prueba
            modelBuilder
                .Entity<AfiliadoPlan>()
                .HasData(
                    new AfiliadoPlan
                    {
                        IdAfiliadoPlan = 1,
                        IdAfiliado = 1,
                        IdPlan = 1,
                        FechaAlta =
                            new DateTime(
                                2025,
                                1,
                                1),
                        FechaBaja = null,
                        EsActivo = true
                    });
        }
    }
}
