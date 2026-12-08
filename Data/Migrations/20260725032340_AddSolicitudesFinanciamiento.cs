using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Facturapro.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSolicitudesFinanciamiento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ComisionReglas_AspNetUsers_UsuarioId",
                table: "ComisionReglas");

            migrationBuilder.CreateTable(
                name: "Financieras",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RNC = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Contacto = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TelefonoContacto = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    EmailContacto = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Requisitos = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaAlta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TotalSolicitudes = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Financieras", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudesFinanciamiento",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    FinancieraId = table.Column<int>(type: "int", nullable: false),
                    VehiculoId = table.Column<int>(type: "int", nullable: false),
                    FacturaId = table.Column<int>(type: "int", nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    MontoSolicitado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PlazoMeses = table.Column<int>(type: "int", nullable: false),
                    TasaPropuesta = table.Column<decimal>(type: "decimal(8,4)", nullable: true),
                    CuotaMensual = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaSolicitud = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEnvio = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaRespuesta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoRechazo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MontoAprobado = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TasaAprobada = table.Column<decimal>(type: "decimal(8,4)", nullable: true),
                    PlazoAprobado = table.Column<int>(type: "int", nullable: true),
                    CuotaAprobada = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    FechaPrimerPago = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioSolicitanteId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UsuarioRespuestaId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CuentaPorCobrarId = table.Column<int>(type: "int", nullable: true),
                    DocumentosIncluidosJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudesFinanciamiento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudesFinanciamiento_AspNetUsers_UsuarioRespuestaId",
                        column: x => x.UsuarioRespuestaId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SolicitudesFinanciamiento_AspNetUsers_UsuarioSolicitanteId",
                        column: x => x.UsuarioSolicitanteId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SolicitudesFinanciamiento_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SolicitudesFinanciamiento_CuentasPorCobrar_CuentaPorCobrarId",
                        column: x => x.CuentaPorCobrarId,
                        principalTable: "CuentasPorCobrar",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SolicitudesFinanciamiento_Facturas_FacturaId",
                        column: x => x.FacturaId,
                        principalTable: "Facturas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SolicitudesFinanciamiento_Financieras_FinancieraId",
                        column: x => x.FinancieraId,
                        principalTable: "Financieras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SolicitudesFinanciamiento_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesFinanciamiento_ClienteId",
                table: "SolicitudesFinanciamiento",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesFinanciamiento_CuentaPorCobrarId",
                table: "SolicitudesFinanciamiento",
                column: "CuentaPorCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesFinanciamiento_FacturaId",
                table: "SolicitudesFinanciamiento",
                column: "FacturaId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesFinanciamiento_FinancieraId",
                table: "SolicitudesFinanciamiento",
                column: "FinancieraId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesFinanciamiento_UsuarioRespuestaId",
                table: "SolicitudesFinanciamiento",
                column: "UsuarioRespuestaId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesFinanciamiento_UsuarioSolicitanteId",
                table: "SolicitudesFinanciamiento",
                column: "UsuarioSolicitanteId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesFinanciamiento_VehiculoId",
                table: "SolicitudesFinanciamiento",
                column: "VehiculoId");

            migrationBuilder.AddForeignKey(
                name: "FK_ComisionReglas_AspNetUsers_UsuarioId",
                table: "ComisionReglas",
                column: "UsuarioId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ComisionReglas_AspNetUsers_UsuarioId",
                table: "ComisionReglas");

            migrationBuilder.DropTable(
                name: "SolicitudesFinanciamiento");

            migrationBuilder.DropTable(
                name: "Financieras");

            migrationBuilder.AddForeignKey(
                name: "FK_ComisionReglas_AspNetUsers_UsuarioId",
                table: "ComisionReglas",
                column: "UsuarioId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
