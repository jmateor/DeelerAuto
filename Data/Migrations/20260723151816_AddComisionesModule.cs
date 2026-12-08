using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Facturapro.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddComisionesModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ComisionConfiguraciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PorcentajeDefault = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    AplicarPorcentajeVehiculo = table.Column<bool>(type: "bit", nullable: false),
                    MonedaBase = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModificadoPorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComisionConfiguraciones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ComisionPagos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FechaPago = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MontoTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    MetodoPago = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PagadoPorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    VendedorUsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComisionPagos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComisionPagos_AspNetUsers_PagadoPorId",
                        column: x => x.PagadoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionPagos_AspNetUsers_VendedorUsuarioId",
                        column: x => x.VendedorUsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComisionReglas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Porcentaje = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    VigenteDesde = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VigenteHasta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    Notas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComisionReglas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComisionReglas_AspNetUsers_CreadoPorId",
                        column: x => x.CreadoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ComisionReglas_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComisionCalculos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FacturaId = table.Column<int>(type: "int", nullable: false),
                    VehiculoId = table.Column<int>(type: "int", nullable: true),
                    FacturaLineaId = table.Column<int>(type: "int", nullable: true),
                    VendedorUsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PrecioBase = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PorcentajeAplicado = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    MontoComision = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DetalleCalculo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    ComisionPagoId = table.Column<int>(type: "int", nullable: true),
                    MotivoCancelacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCancelacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCalculo = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CalculadoPorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComisionCalculos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComisionCalculos_AspNetUsers_VendedorUsuarioId",
                        column: x => x.VendedorUsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionCalculos_ComisionPagos_ComisionPagoId",
                        column: x => x.ComisionPagoId,
                        principalTable: "ComisionPagos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ComisionCalculos_Facturas_FacturaId",
                        column: x => x.FacturaId,
                        principalTable: "Facturas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionCalculos_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ComisionCalculos_ComisionPagoId",
                table: "ComisionCalculos",
                column: "ComisionPagoId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionCalculos_FacturaId",
                table: "ComisionCalculos",
                column: "FacturaId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionCalculos_FechaCalculo",
                table: "ComisionCalculos",
                column: "FechaCalculo");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionCalculos_VehiculoId",
                table: "ComisionCalculos",
                column: "VehiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionCalculos_VendedorUsuarioId_Estado",
                table: "ComisionCalculos",
                columns: new[] { "VendedorUsuarioId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_ComisionPagos_FechaPago",
                table: "ComisionPagos",
                column: "FechaPago");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionPagos_PagadoPorId",
                table: "ComisionPagos",
                column: "PagadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionPagos_VendedorUsuarioId",
                table: "ComisionPagos",
                column: "VendedorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionReglas_Activo",
                table: "ComisionReglas",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionReglas_CreadoPorId",
                table: "ComisionReglas",
                column: "CreadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionReglas_UsuarioId_VigenteDesde",
                table: "ComisionReglas",
                columns: new[] { "UsuarioId", "VigenteDesde" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ComisionCalculos");

            migrationBuilder.DropTable(
                name: "ComisionConfiguraciones");

            migrationBuilder.DropTable(
                name: "ComisionReglas");

            migrationBuilder.DropTable(
                name: "ComisionPagos");
        }
    }
}
