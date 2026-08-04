using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SSI.API.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCantidadAutorizacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Cantidad",
                table: "Autorizaciones",
                type: "int",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Cantidad",
                table: "Autorizaciones");
        }
    }
}
