using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Facturapro.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPortalWeb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracionPortal",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NombreDealer = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Eslogan = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LogoRuta = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EmailContacto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TelefonoContacto = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Ciudad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Provincia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PalabrasClave = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ColorPrimario = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ColorSecundario = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    VehiculosPorPagina = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    MostrarPrecios = table.Column<bool>(type: "bit", nullable: false),
                    PreciosSoloRegistrados = table.Column<bool>(type: "bit", nullable: false),
                    FiltroPorMarca = table.Column<bool>(type: "bit", nullable: false),
                    FiltroPorModelo = table.Column<bool>(type: "bit", nullable: false),
                    FiltroPorAnio = table.Column<bool>(type: "bit", nullable: false),
                    FiltroPorPrecio = table.Column<bool>(type: "bit", nullable: false),
                    FiltroPorCombustible = table.Column<bool>(type: "bit", nullable: false),
                    FiltroPorTransmision = table.Column<bool>(type: "bit", nullable: false),
                    BusquedaTexto = table.Column<bool>(type: "bit", nullable: false),
                    MostrarFormularioContacto = table.Column<bool>(type: "bit", nullable: false),
                    MostrarBotonWhatsApp = table.Column<bool>(type: "bit", nullable: false),
                    WhatsAppNumero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    WhatsAppMensaje = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionPortal", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ContactosWeb",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Mensaje = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    VehiculoId = table.Column<int>(type: "int", nullable: true),
                    FechaEnvio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Leido = table.Column<bool>(type: "bit", nullable: false),
                    FechaLectura = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IpOrigen = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    EsSpam = table.Column<bool>(type: "bit", nullable: false),
                    NotasInternas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactosWeb", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContactosWeb_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LeadsWeb",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    VehiculoId = table.Column<int>(type: "int", nullable: true),
                    TipoInteres = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Notas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AsignadoAUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    AsignadoAId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Origen = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeadsWeb", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LeadsWeb_AspNetUsers_AsignadoAId",
                        column: x => x.AsignadoAId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LeadsWeb_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContactosWeb_VehiculoId",
                table: "ContactosWeb",
                column: "VehiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadsWeb_AsignadoAId",
                table: "LeadsWeb",
                column: "AsignadoAId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadsWeb_VehiculoId",
                table: "LeadsWeb",
                column: "VehiculoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionPortal");

            migrationBuilder.DropTable(
                name: "ContactosWeb");

            migrationBuilder.DropTable(
                name: "LeadsWeb");
        }
    }
}
