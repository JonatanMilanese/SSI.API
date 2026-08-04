using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SSI.API.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Afiliados",
                columns: table => new
                {
                    IdAfiliado = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NumeroAfiliado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TipoDocumento = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    NroDocumento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Apellido = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FechaNacimiento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Sexo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Localidad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FechaAlta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaBaja = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EsActivo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Afiliados", x => x.IdAfiliado);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Cie10",
                columns: table => new
                {
                    IdCie10 = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Capitulo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EsActivo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cie10", x => x.IdCie10);
                });

            migrationBuilder.CreateTable(
                name: "Instituciones",
                columns: table => new
                {
                    IdInstitucion = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TipoInstitucion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Localidad = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Domicilio = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EsActivo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Instituciones", x => x.IdInstitucion);
                });

            migrationBuilder.CreateTable(
                name: "Planes",
                columns: table => new
                {
                    IdPlan = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    EsActivo = table.Column<bool>(type: "bit", nullable: false),
                    FechaVigenciaDesde = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaVigenciaHasta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PorcentajeCoseguroAfiliado = table.Column<decimal>(type: "decimal(5,2)", nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Planes", x => x.IdPlan);
                });

            migrationBuilder.CreateTable(
                name: "Prestaciones",
                columns: table => new
                {
                    IdPrestacion = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TopeAnual = table.Column<int>(type: "int", nullable: false),
                    ImporteBase = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    EsPorPresupuesto = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    EsActivo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Prestaciones", x => x.IdPrestacion);
                });

            migrationBuilder.CreateTable(
                name: "Prestadores",
                columns: table => new
                {
                    IdPrestador = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Cuit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Matricula = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EspecialidadPrincipal = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Domicilio = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Localidad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EsActivo = table.Column<bool>(type: "bit", nullable: false),
                    FechaAlta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaBaja = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Prestadores", x => x.IdPrestador);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AfiliadosPlanes",
                columns: table => new
                {
                    IdAfiliadoPlan = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdAfiliado = table.Column<int>(type: "int", nullable: false),
                    IdPlan = table.Column<int>(type: "int", nullable: false),
                    FechaAlta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaBaja = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EsActivo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AfiliadosPlanes", x => x.IdAfiliadoPlan);
                    table.ForeignKey(
                        name: "FK_AfiliadosPlanes_Afiliados_IdAfiliado",
                        column: x => x.IdAfiliado,
                        principalTable: "Afiliados",
                        principalColumn: "IdAfiliado",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AfiliadosPlanes_Planes_IdPlan",
                        column: x => x.IdPlan,
                        principalTable: "Planes",
                        principalColumn: "IdPlan",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Apellido = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IdAfiliado = table.Column<int>(type: "int", nullable: true),
                    IdPrestador = table.Column<int>(type: "int", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUsers_Afiliados_IdAfiliado",
                        column: x => x.IdAfiliado,
                        principalTable: "Afiliados",
                        principalColumn: "IdAfiliado");
                    table.ForeignKey(
                        name: "FK_AspNetUsers_Prestadores_IdPrestador",
                        column: x => x.IdPrestador,
                        principalTable: "Prestadores",
                        principalColumn: "IdPrestador");
                });

            migrationBuilder.CreateTable(
                name: "PrestadoresPrestaciones",
                columns: table => new
                {
                    IdPrestadorPrestacion = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPrestador = table.Column<int>(type: "int", nullable: false),
                    IdPrestacion = table.Column<int>(type: "int", nullable: false),
                    EsActivo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrestadoresPrestaciones", x => x.IdPrestadorPrestacion);
                    table.ForeignKey(
                        name: "FK_PrestadoresPrestaciones_Prestaciones_IdPrestacion",
                        column: x => x.IdPrestacion,
                        principalTable: "Prestaciones",
                        principalColumn: "IdPrestacion",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PrestadoresPrestaciones_Prestadores_IdPrestador",
                        column: x => x.IdPrestador,
                        principalTable: "Prestadores",
                        principalColumn: "IdPrestador",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrestadorInstitucion",
                columns: table => new
                {
                    IdPrestadorInstitucion = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPrestador = table.Column<int>(type: "int", nullable: false),
                    IdInstitucion = table.Column<int>(type: "int", nullable: false),
                    EsActivo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrestadorInstitucion", x => x.IdPrestadorInstitucion);
                    table.ForeignKey(
                        name: "FK_PrestadorInstitucion_Instituciones_IdInstitucion",
                        column: x => x.IdInstitucion,
                        principalTable: "Instituciones",
                        principalColumn: "IdInstitucion",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrestadorInstitucion_Prestadores_IdPrestador",
                        column: x => x.IdPrestador,
                        principalTable: "Prestadores",
                        principalColumn: "IdPrestador",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Autorizaciones",
                columns: table => new
                {
                    IdAutorizacion = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NumeroAutorizacion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IdAfiliado = table.Column<int>(type: "int", nullable: false),
                    IdPlanSolicitado = table.Column<int>(type: "int", nullable: true),
                    IdPlanFinal = table.Column<int>(type: "int", nullable: true),
                    IdCie10 = table.Column<int>(type: "int", nullable: true),
                    DetalleSolicitud = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ObservacionAuditor = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IdPrestador = table.Column<int>(type: "int", nullable: false),
                    IdInstitucion = table.Column<int>(type: "int", nullable: true),
                    IdPrestacion = table.Column<int>(type: "int", nullable: false),
                    EsPorPresupuesto = table.Column<bool>(type: "bit", nullable: false),
                    ImportePresupuesto = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ValorPrestacion = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CoseguroAfiliado = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CoseguroObraSocial = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    FechaSolicitud = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaAutorizacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaRespuesta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaVencimientoSolicitud = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaVencimientoAutorizacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EsUrgente = table.Column<bool>(type: "bit", nullable: false),
                    IdUsuarioSolicitante = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    IdUsuarioUltimaAccion = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Autorizaciones", x => x.IdAutorizacion);
                    table.ForeignKey(
                        name: "FK_Autorizaciones_Afiliados_IdAfiliado",
                        column: x => x.IdAfiliado,
                        principalTable: "Afiliados",
                        principalColumn: "IdAfiliado",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Autorizaciones_AspNetUsers_IdUsuarioSolicitante",
                        column: x => x.IdUsuarioSolicitante,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Autorizaciones_AspNetUsers_IdUsuarioUltimaAccion",
                        column: x => x.IdUsuarioUltimaAccion,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Autorizaciones_Cie10_IdCie10",
                        column: x => x.IdCie10,
                        principalTable: "Cie10",
                        principalColumn: "IdCie10");
                    table.ForeignKey(
                        name: "FK_Autorizaciones_Instituciones_IdInstitucion",
                        column: x => x.IdInstitucion,
                        principalTable: "Instituciones",
                        principalColumn: "IdInstitucion");
                    table.ForeignKey(
                        name: "FK_Autorizaciones_Planes_IdPlanFinal",
                        column: x => x.IdPlanFinal,
                        principalTable: "Planes",
                        principalColumn: "IdPlan");
                    table.ForeignKey(
                        name: "FK_Autorizaciones_Planes_IdPlanSolicitado",
                        column: x => x.IdPlanSolicitado,
                        principalTable: "Planes",
                        principalColumn: "IdPlan");
                    table.ForeignKey(
                        name: "FK_Autorizaciones_Prestaciones_IdPrestacion",
                        column: x => x.IdPrestacion,
                        principalTable: "Prestaciones",
                        principalColumn: "IdPrestacion",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Autorizaciones_Prestadores_IdPrestador",
                        column: x => x.IdPrestador,
                        principalTable: "Prestadores",
                        principalColumn: "IdPrestador",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Afiliados",
                columns: new[] { "IdAfiliado", "Apellido", "EsActivo", "FechaAlta", "FechaBaja", "FechaNacimiento", "Localidad", "Nombre", "NroDocumento", "NumeroAfiliado", "Sexo", "TipoDocumento" },
                values: new object[] { 1, "Milanese", true, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, new DateTime(1986, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Toay", "Jonatan", "26731244", "0001-01", "M", "DNI" });

            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { "ROLE_ADMIN", null, "Administrador", "ADMINISTRADOR" },
                    { "ROLE_AFILIADO", null, "Afiliado", "AFILIADO" },
                    { "ROLE_AUDITOR", null, "Auditor", "AUDITOR" },
                    { "ROLE_EMPLEADO", null, "Empleado", "EMPLEADO" },
                    { "ROLE_PRESTADOR", null, "Prestador", "PRESTADOR" }
                });

            migrationBuilder.InsertData(
                table: "Planes",
                columns: new[] { "IdPlan", "Codigo", "Descripcion", "EsActivo", "FechaVigenciaDesde", "FechaVigenciaHasta", "Nombre" },
                values: new object[] { 1, "PLN100", "Cobertura completa en prestaciones médicas básicas.", true, new DateTime(2020, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, "Plan 100%" });

            migrationBuilder.InsertData(
                table: "Planes",
                columns: new[] { "IdPlan", "Codigo", "Descripcion", "EsActivo", "FechaVigenciaDesde", "FechaVigenciaHasta", "Nombre", "PorcentajeCoseguroAfiliado" },
                values: new object[] { 2, "PLN8020", "Plan con coseguro 20% en la mayoría de las prestaciones.", true, new DateTime(2020, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, "Plan 80/20", 20.00m });

            migrationBuilder.InsertData(
                table: "AfiliadosPlanes",
                columns: new[] { "IdAfiliadoPlan", "EsActivo", "FechaAlta", "FechaBaja", "IdAfiliado", "IdPlan" },
                values: new object[] { 1, true, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, 1, 1 });

            migrationBuilder.CreateIndex(
                name: "IX_Afiliados_NumeroAfiliado",
                table: "Afiliados",
                column: "NumeroAfiliado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AfiliadosPlanes_IdAfiliado_IdPlan",
                table: "AfiliadosPlanes",
                columns: new[] { "IdAfiliado", "IdPlan" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AfiliadosPlanes_IdPlan",
                table: "AfiliadosPlanes",
                column: "IdPlan");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_IdAfiliado",
                table: "AspNetUsers",
                column: "IdAfiliado");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_IdPrestador",
                table: "AspNetUsers",
                column: "IdPrestador");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_IdAfiliado",
                table: "Autorizaciones",
                column: "IdAfiliado");

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_IdCie10",
                table: "Autorizaciones",
                column: "IdCie10");

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_IdInstitucion",
                table: "Autorizaciones",
                column: "IdInstitucion");

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_IdPlanFinal",
                table: "Autorizaciones",
                column: "IdPlanFinal");

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_IdPlanSolicitado",
                table: "Autorizaciones",
                column: "IdPlanSolicitado");

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_IdPrestacion",
                table: "Autorizaciones",
                column: "IdPrestacion");

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_IdPrestador",
                table: "Autorizaciones",
                column: "IdPrestador");

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_IdUsuarioSolicitante",
                table: "Autorizaciones",
                column: "IdUsuarioSolicitante");

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_IdUsuarioUltimaAccion",
                table: "Autorizaciones",
                column: "IdUsuarioUltimaAccion");

            migrationBuilder.CreateIndex(
                name: "IX_Cie10_Codigo",
                table: "Cie10",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Instituciones_Codigo",
                table: "Instituciones",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Planes_Codigo",
                table: "Planes",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Prestaciones_Codigo",
                table: "Prestaciones",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Prestadores_Codigo",
                table: "Prestadores",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrestadoresPrestaciones_IdPrestacion",
                table: "PrestadoresPrestaciones",
                column: "IdPrestacion");

            migrationBuilder.CreateIndex(
                name: "IX_PrestadoresPrestaciones_IdPrestador",
                table: "PrestadoresPrestaciones",
                column: "IdPrestador");

            migrationBuilder.CreateIndex(
                name: "IX_PrestadorInstitucion_IdInstitucion",
                table: "PrestadorInstitucion",
                column: "IdInstitucion");

            migrationBuilder.CreateIndex(
                name: "IX_PrestadorInstitucion_IdPrestador_IdInstitucion",
                table: "PrestadorInstitucion",
                columns: new[] { "IdPrestador", "IdInstitucion" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AfiliadosPlanes");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "Autorizaciones");

            migrationBuilder.DropTable(
                name: "PrestadoresPrestaciones");

            migrationBuilder.DropTable(
                name: "PrestadorInstitucion");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Cie10");

            migrationBuilder.DropTable(
                name: "Planes");

            migrationBuilder.DropTable(
                name: "Prestaciones");

            migrationBuilder.DropTable(
                name: "Instituciones");

            migrationBuilder.DropTable(
                name: "Afiliados");

            migrationBuilder.DropTable(
                name: "Prestadores");
        }
    }
}
