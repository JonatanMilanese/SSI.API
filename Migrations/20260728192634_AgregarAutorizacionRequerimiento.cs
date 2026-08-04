using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SSI.API.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAutorizacionRequerimiento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AutorizacionesRequerimientos",
                columns: table => new
                {
                    IdAutorizacionRequerimiento = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdAutorizacion = table.Column<int>(type: "int", nullable: false),
                    DetalleRequerimiento = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    FechaRequerimiento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdUsuarioRequirente = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    RespuestaClinica = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IdCie10 = table.Column<int>(type: "int", nullable: true),
                    FechaRespuesta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IdUsuarioRespondedor = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutorizacionesRequerimientos", x => x.IdAutorizacionRequerimiento);
                    table.ForeignKey(
                        name: "FK_AutorizacionesRequerimientos_AspNetUsers_IdUsuarioRequirente",
                        column: x => x.IdUsuarioRequirente,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutorizacionesRequerimientos_AspNetUsers_IdUsuarioRespondedor",
                        column: x => x.IdUsuarioRespondedor,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutorizacionesRequerimientos_Autorizaciones_IdAutorizacion",
                        column: x => x.IdAutorizacion,
                        principalTable: "Autorizaciones",
                        principalColumn: "IdAutorizacion",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutorizacionesRequerimientos_Cie10_IdCie10",
                        column: x => x.IdCie10,
                        principalTable: "Cie10",
                        principalColumn: "IdCie10",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionesRequerimientos_IdAutorizacion",
                table: "AutorizacionesRequerimientos",
                column: "IdAutorizacion");

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionesRequerimientos_IdCie10",
                table: "AutorizacionesRequerimientos",
                column: "IdCie10");

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionesRequerimientos_IdUsuarioRequirente",
                table: "AutorizacionesRequerimientos",
                column: "IdUsuarioRequirente");

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionesRequerimientos_IdUsuarioRespondedor",
                table: "AutorizacionesRequerimientos",
                column: "IdUsuarioRespondedor");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AutorizacionesRequerimientos");
        }
    }
}
