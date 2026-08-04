using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SSI.API.Migrations
{
    /// <inheritdoc />
    public partial class AgregarNumeroSolicitudAutorizacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NumeroSolicitud",
                table: "Autorizaciones",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_NumeroAutorizacion",
                table: "Autorizaciones",
                column: "NumeroAutorizacion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_NumeroSolicitud",
                table: "Autorizaciones",
                column: "NumeroSolicitud");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Autorizaciones_NumeroAutorizacion",
                table: "Autorizaciones");

            migrationBuilder.DropIndex(
                name: "IX_Autorizaciones_NumeroSolicitud",
                table: "Autorizaciones");

            migrationBuilder.DropColumn(
                name: "NumeroSolicitud",
                table: "Autorizaciones");
        }
    }
}
