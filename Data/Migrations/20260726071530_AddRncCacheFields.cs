using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Facturapro.Data.Migrations
{
    /// <inheritdoc />
    /// <remarks>
    /// Migración editada manualmente siguiendo ADR-002: la tabla
    /// <c>RegistrosContribuyentes</c> ya existe (creada en InitialCreate), por
    /// lo que usamos <c>AddColumn</c> en lugar de <c>CreateTable</c>.
    /// </remarks>
    public partial class AddRncCacheFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaConsulta",
                table: "RegistrosContribuyentes",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaExpiracionCache",
                table: "RegistrosContribuyentes",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ContadorConsultas",
                table: "RegistrosContribuyentes",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContadorConsultas",
                table: "RegistrosContribuyentes");

            migrationBuilder.DropColumn(
                name: "FechaExpiracionCache",
                table: "RegistrosContribuyentes");

            migrationBuilder.DropColumn(
                name: "FechaConsulta",
                table: "RegistrosContribuyentes");
        }
    }
}
