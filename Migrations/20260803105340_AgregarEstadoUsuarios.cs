using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SSI.API.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEstadoUsuarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(
            MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EsActivo",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaAlta",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GETUTCDATE()");

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaBaja",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            // Actualiza los usuarios que ya existían
            // antes de aplicar esta migración.
            migrationBuilder.Sql(
                """
                UPDATE AspNetUsers
                SET
                    EsActivo = 1,
                    FechaAlta = CASE
                        WHEN FechaAlta = '0001-01-01T00:00:00'
                        THEN GETUTCDATE()
                        ELSE FechaAlta
                    END,
                    FechaBaja = NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(
            MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EsActivo",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "FechaAlta",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "FechaBaja",
                table: "AspNetUsers");
        }
    }
}