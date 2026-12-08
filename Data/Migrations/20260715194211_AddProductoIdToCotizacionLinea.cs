using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Facturapro.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductoIdToCotizacionLinea : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IndicadorFacturacion",
                table: "CotizacionLineas",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ProductoId",
                table: "CotizacionLineas",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CotizacionLineas_ProductoId",
                table: "CotizacionLineas",
                column: "ProductoId");

            migrationBuilder.AddForeignKey(
                name: "FK_CotizacionLineas_Productos_ProductoId",
                table: "CotizacionLineas",
                column: "ProductoId",
                principalTable: "Productos",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CotizacionLineas_Productos_ProductoId",
                table: "CotizacionLineas");

            migrationBuilder.DropIndex(
                name: "IX_CotizacionLineas_ProductoId",
                table: "CotizacionLineas");

            migrationBuilder.DropColumn(
                name: "IndicadorFacturacion",
                table: "CotizacionLineas");

            migrationBuilder.DropColumn(
                name: "ProductoId",
                table: "CotizacionLineas");
        }
    }
}
