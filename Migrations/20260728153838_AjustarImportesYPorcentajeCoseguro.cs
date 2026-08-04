using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SSI.API.Migrations
{
    /// <inheritdoc />
    public partial class AjustarImportesYPorcentajeCoseguro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "ImporteBase",
                table: "Prestaciones",
                type: "decimal(18,0)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<int>(
                name: "PorcentajeCoseguroAfiliado",
                table: "Planes",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldDefaultValue: 0m);

            migrationBuilder.AlterColumn<decimal>(
                name: "ValorPrestacion",
                table: "Autorizaciones",
                type: "decimal(18,0)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ImportePresupuesto",
                table: "Autorizaciones",
                type: "decimal(18,0)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "CoseguroObraSocial",
                table: "Autorizaciones",
                type: "decimal(18,0)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "CoseguroAfiliado",
                table: "Autorizaciones",
                type: "decimal(18,0)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "Planes",
                keyColumn: "IdPlan",
                keyValue: 1,
                column: "PorcentajeCoseguroAfiliado",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Planes",
                keyColumn: "IdPlan",
                keyValue: 2,
                column: "PorcentajeCoseguroAfiliado",
                value: 20);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "ImporteBase",
                table: "Prestaciones",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,0)");

            migrationBuilder.AlterColumn<decimal>(
                name: "PorcentajeCoseguroAfiliado",
                table: "Planes",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 0);

            migrationBuilder.AlterColumn<decimal>(
                name: "ValorPrestacion",
                table: "Autorizaciones",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,0)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ImportePresupuesto",
                table: "Autorizaciones",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,0)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "CoseguroObraSocial",
                table: "Autorizaciones",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,0)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "CoseguroAfiliado",
                table: "Autorizaciones",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,0)",
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "Planes",
                keyColumn: "IdPlan",
                keyValue: 1,
                column: "PorcentajeCoseguroAfiliado",
                value: 0m);

            migrationBuilder.UpdateData(
                table: "Planes",
                keyColumn: "IdPlan",
                keyValue: 2,
                column: "PorcentajeCoseguroAfiliado",
                value: 20.00m);
        }
    }
}
