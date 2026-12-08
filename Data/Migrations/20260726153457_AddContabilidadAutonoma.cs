using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Facturapro.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddContabilidadAutonoma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActivosFijos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Categoria = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    VehiculoId = table.Column<int>(type: "int", nullable: true),
                    FechaAdquisicion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CostoAdquisicion = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorResidual = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    VidaUtilAnios = table.Column<int>(type: "int", nullable: false),
                    Metodo = table.Column<int>(type: "int", nullable: false),
                    CuentaActivoId = table.Column<int>(type: "int", nullable: true),
                    CuentaDepreciacionAcumuladaId = table.Column<int>(type: "int", nullable: true),
                    CuentaGastoDepreciacionId = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    Notas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivosFijos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActivosFijos_CuentasContables_CuentaActivoId",
                        column: x => x.CuentaActivoId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ActivosFijos_CuentasContables_CuentaDepreciacionAcumuladaId",
                        column: x => x.CuentaDepreciacionAcumuladaId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ActivosFijos_CuentasContables_CuentaGastoDepreciacionId",
                        column: x => x.CuentaGastoDepreciacionId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ActivosFijos_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ConfiguracionesContables",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TipoAsiento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CuentaContableId = table.Column<int>(type: "int", nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModificadoPorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionesContables", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConfiguracionesContables_CuentasContables_CuentaContableId",
                        column: x => x.CuentaContableId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PeriodosContables",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    FechaCierre = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCierreId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    MotivoCierre = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaApertura = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodosContables", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DepreciacionesMensuales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActivoFijoId = table.Column<int>(type: "int", nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    MontoDepreciado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DepreciacionAcumulada = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorEnLibros = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    AsientoContableId = table.Column<int>(type: "int", nullable: true),
                    FechaCalculo = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DepreciacionesMensuales", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DepreciacionesMensuales_ActivosFijos_ActivoFijoId",
                        column: x => x.ActivoFijoId,
                        principalTable: "ActivosFijos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DepreciacionesMensuales_AsientosContables_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActivosFijos_Codigo",
                table: "ActivosFijos",
                column: "Codigo",
                unique: true,
                filter: "[Codigo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ActivosFijos_CuentaActivoId",
                table: "ActivosFijos",
                column: "CuentaActivoId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivosFijos_CuentaDepreciacionAcumuladaId",
                table: "ActivosFijos",
                column: "CuentaDepreciacionAcumuladaId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivosFijos_CuentaGastoDepreciacionId",
                table: "ActivosFijos",
                column: "CuentaGastoDepreciacionId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivosFijos_VehiculoId",
                table: "ActivosFijos",
                column: "VehiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionesContables_CuentaContableId",
                table: "ConfiguracionesContables",
                column: "CuentaContableId");

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionesContables_TipoAsiento",
                table: "ConfiguracionesContables",
                column: "TipoAsiento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DepreciacionesMensuales_ActivoFijoId_Anio_Mes",
                table: "DepreciacionesMensuales",
                columns: new[] { "ActivoFijoId", "Anio", "Mes" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DepreciacionesMensuales_AsientoContableId",
                table: "DepreciacionesMensuales",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodosContables_Anio_Mes",
                table: "PeriodosContables",
                columns: new[] { "Anio", "Mes" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionesContables");

            migrationBuilder.DropTable(
                name: "DepreciacionesMensuales");

            migrationBuilder.DropTable(
                name: "PeriodosContables");

            migrationBuilder.DropTable(
                name: "ActivosFijos");
        }
    }
}
