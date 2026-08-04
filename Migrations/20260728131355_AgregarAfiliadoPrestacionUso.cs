using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SSI.API.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAfiliadoPrestacionUso : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AfiliadosPrestacionesUsos",
                columns: table => new
                {
                    IdAfiliadoPrestacionUso = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdAfiliado = table.Column<int>(type: "int", nullable: false),
                    IdPrestacion = table.Column<int>(type: "int", nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    CantidadAutorizada = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AfiliadosPrestacionesUsos", x => x.IdAfiliadoPrestacionUso);
                    table.ForeignKey(
                        name: "FK_AfiliadosPrestacionesUsos_Afiliados_IdAfiliado",
                        column: x => x.IdAfiliado,
                        principalTable: "Afiliados",
                        principalColumn: "IdAfiliado",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AfiliadosPrestacionesUsos_Prestaciones_IdPrestacion",
                        column: x => x.IdPrestacion,
                        principalTable: "Prestaciones",
                        principalColumn: "IdPrestacion",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AfiliadosPrestacionesUsos_IdAfiliado_IdPrestacion_Anio_Mes",
                table: "AfiliadosPrestacionesUsos",
                columns: new[] { "IdAfiliado", "IdPrestacion", "Anio", "Mes" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AfiliadosPrestacionesUsos_IdPrestacion",
                table: "AfiliadosPrestacionesUsos",
                column: "IdPrestacion");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AfiliadosPrestacionesUsos");
        }
    }
}
