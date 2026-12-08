using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Facturapro.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVehiculosModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "VehiculoId",
                table: "FacturaLineas",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VehiculoId",
                table: "CotizacionLineas",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TipoCliente",
                table: "Clientes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "PuedeAprobarPreciosVehiculo",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "PuedeGenerarContratos",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "PuedeGestionarVehiculos",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Colores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CodigoHex = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Colores", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Marcas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PaisOrigen = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    LogoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Marcas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Modelos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MarcaId = table.Column<int>(type: "int", nullable: false),
                    AnioInicio = table.Column<int>(type: "int", nullable: true),
                    AnioFin = table.Column<int>(type: "int", nullable: true),
                    CategoriaVehiculoId = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Modelos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Modelos_Categorias_CategoriaVehiculoId",
                        column: x => x.CategoriaVehiculoId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Modelos_Marcas_MarcaId",
                        column: x => x.MarcaId,
                        principalTable: "Marcas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Vehiculos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VIN = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: false),
                    Placa = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    MarcaId = table.Column<int>(type: "int", nullable: false),
                    ModeloId = table.Column<int>(type: "int", nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    ColorId = table.Column<int>(type: "int", nullable: true),
                    CategoriaVehiculoId = table.Column<int>(type: "int", nullable: true),
                    NumeroMotor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    NumeroChasis = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Cilindrada = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Transmision = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Combustible = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Traccion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Kilometraje = table.Column<int>(type: "int", nullable: false),
                    NumeroPuertas = table.Column<int>(type: "int", nullable: true),
                    NumeroPasajeros = table.Column<int>(type: "int", nullable: true),
                    Condicion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Origen = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ProveedorId = table.Column<int>(type: "int", nullable: true),
                    ClientePropietarioId = table.Column<int>(type: "int", nullable: true),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: false),
                    Fila = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Posicion = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    FechaIngreso = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaSalida = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaLiberacionEstimada = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PrecioCompra = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    PrecioLista = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    PrecioVentaPublico = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    PrecioPromocion = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    PromocionVigenteHasta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PorcentajeComisionVendedor = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    NotasGenerales = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsuarioRecibioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FacturaVentaId = table.Column<int>(type: "int", nullable: true),
                    CotizacionReservaId = table.Column<int>(type: "int", nullable: true),
                    FechaVenta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEntrega = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vehiculos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Vehiculos_Almacenes_AlmacenId",
                        column: x => x.AlmacenId,
                        principalTable: "Almacenes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Vehiculos_AspNetUsers_UsuarioRecibioId",
                        column: x => x.UsuarioRecibioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Vehiculos_Categorias_CategoriaVehiculoId",
                        column: x => x.CategoriaVehiculoId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Vehiculos_Clientes_ClientePropietarioId",
                        column: x => x.ClientePropietarioId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Vehiculos_Colores_ColorId",
                        column: x => x.ColorId,
                        principalTable: "Colores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Vehiculos_Cotizaciones_CotizacionReservaId",
                        column: x => x.CotizacionReservaId,
                        principalTable: "Cotizaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Vehiculos_Facturas_FacturaVentaId",
                        column: x => x.FacturaVentaId,
                        principalTable: "Facturas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Vehiculos_Marcas_MarcaId",
                        column: x => x.MarcaId,
                        principalTable: "Marcas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Vehiculos_Modelos_ModeloId",
                        column: x => x.ModeloId,
                        principalTable: "Modelos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Vehiculos_Proveedores_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Vehiculos_Sucursales_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VehiculoConsignaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VehiculoId = table.Column<int>(type: "int", nullable: false),
                    ProveedorConsignatarioId = table.Column<int>(type: "int", nullable: false),
                    FechaInicioConsignacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaFinConsignacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ComisionConsignatarioPorcentaje = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    PrecioMinimoVenta = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    EstadoConsignacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ContratoPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NotasAcuerdo = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehiculoConsignaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VehiculoConsignaciones_Proveedores_ProveedorConsignatarioId",
                        column: x => x.ProveedorConsignatarioId,
                        principalTable: "Proveedores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VehiculoConsignaciones_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VehiculoDocumentos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VehiculoId = table.Column<int>(type: "int", nullable: false),
                    TipoDocumento = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NombreArchivo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RutaArchivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TipoMime = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
                    FechaEmision = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaVencimiento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SubidoPorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FechaSubida = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehiculoDocumentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VehiculoDocumentos_AspNetUsers_SubidoPorId",
                        column: x => x.SubidoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_VehiculoDocumentos_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VehiculoEventos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VehiculoId = table.Column<int>(type: "int", nullable: false),
                    TipoEvento = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    EstadoAnterior = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    EstadoNuevo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PatioAnteriorId = table.Column<int>(type: "int", nullable: true),
                    PatioNuevoId = table.Column<int>(type: "int", nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VisibleEnExpediente = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehiculoEventos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VehiculoEventos_Almacenes_PatioAnteriorId",
                        column: x => x.PatioAnteriorId,
                        principalTable: "Almacenes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VehiculoEventos_Almacenes_PatioNuevoId",
                        column: x => x.PatioNuevoId,
                        principalTable: "Almacenes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VehiculoEventos_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_VehiculoEventos_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VehiculoFotos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VehiculoId = table.Column<int>(type: "int", nullable: false),
                    RutaArchivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NombreOriginal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TipoMime = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
                    EsPortada = table.Column<bool>(type: "bit", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SubidoPorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FechaSubida = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehiculoFotos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VehiculoFotos_AspNetUsers_SubidoPorId",
                        column: x => x.SubidoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_VehiculoFotos_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VehiculoPrecios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VehiculoId = table.Column<int>(type: "int", nullable: false),
                    TipoPrecio = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PrecioAnterior = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    PrecioNuevo = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FechaCambio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VigenteHasta = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehiculoPrecios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VehiculoPrecios_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_VehiculoPrecios_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VehiculoTradeIns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VehiculoId = table.Column<int>(type: "int", nullable: false),
                    ClienteOrigenId = table.Column<int>(type: "int", nullable: false),
                    VehiculoEntregadoVIN = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: true),
                    VehiculoEntregadoDescripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ValoracionTradeIn = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    AplicadoAVehiculoNuevoId = table.Column<int>(type: "int", nullable: true),
                    FechaTradeIn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Notas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehiculoTradeIns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VehiculoTradeIns_Clientes_ClienteOrigenId",
                        column: x => x.ClienteOrigenId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VehiculoTradeIns_Vehiculos_AplicadoAVehiculoNuevoId",
                        column: x => x.AplicadoAVehiculoNuevoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VehiculoTradeIns_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FacturaLineas_VehiculoId",
                table: "FacturaLineas",
                column: "VehiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_CotizacionLineas_VehiculoId",
                table: "CotizacionLineas",
                column: "VehiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_Colores_Nombre",
                table: "Colores",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Marcas_Activo",
                table: "Marcas",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Marcas_Nombre",
                table: "Marcas",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Modelos_Activo",
                table: "Modelos",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Modelos_CategoriaVehiculoId",
                table: "Modelos",
                column: "CategoriaVehiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_Modelos_MarcaId_Nombre",
                table: "Modelos",
                columns: new[] { "MarcaId", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoConsignaciones_EstadoConsignacion",
                table: "VehiculoConsignaciones",
                column: "EstadoConsignacion");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoConsignaciones_ProveedorConsignatarioId",
                table: "VehiculoConsignaciones",
                column: "ProveedorConsignatarioId");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoConsignaciones_VehiculoId",
                table: "VehiculoConsignaciones",
                column: "VehiculoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoDocumentos_SubidoPorId",
                table: "VehiculoDocumentos",
                column: "SubidoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoDocumentos_TipoDocumento",
                table: "VehiculoDocumentos",
                column: "TipoDocumento");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoDocumentos_VehiculoId",
                table: "VehiculoDocumentos",
                column: "VehiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoEventos_PatioAnteriorId",
                table: "VehiculoEventos",
                column: "PatioAnteriorId");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoEventos_PatioNuevoId",
                table: "VehiculoEventos",
                column: "PatioNuevoId");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoEventos_TipoEvento",
                table: "VehiculoEventos",
                column: "TipoEvento");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoEventos_UsuarioId",
                table: "VehiculoEventos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoEventos_VehiculoId_Fecha",
                table: "VehiculoEventos",
                columns: new[] { "VehiculoId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoFotos_SubidoPorId",
                table: "VehiculoFotos",
                column: "SubidoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoFotos_VehiculoId",
                table: "VehiculoFotos",
                column: "VehiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoFotos_VehiculoId_Orden",
                table: "VehiculoFotos",
                columns: new[] { "VehiculoId", "Orden" });

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoPrecios_TipoPrecio",
                table: "VehiculoPrecios",
                column: "TipoPrecio");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoPrecios_UsuarioId",
                table: "VehiculoPrecios",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoPrecios_VehiculoId_FechaCambio",
                table: "VehiculoPrecios",
                columns: new[] { "VehiculoId", "FechaCambio" });

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_Activo",
                table: "Vehiculos",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_AlmacenId",
                table: "Vehiculos",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_CategoriaVehiculoId",
                table: "Vehiculos",
                column: "CategoriaVehiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_ClientePropietarioId",
                table: "Vehiculos",
                column: "ClientePropietarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_ColorId",
                table: "Vehiculos",
                column: "ColorId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_CotizacionReservaId",
                table: "Vehiculos",
                column: "CotizacionReservaId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_Estado",
                table: "Vehiculos",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_FacturaVentaId",
                table: "Vehiculos",
                column: "FacturaVentaId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_FechaIngreso",
                table: "Vehiculos",
                column: "FechaIngreso");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_MarcaId_ModeloId",
                table: "Vehiculos",
                columns: new[] { "MarcaId", "ModeloId" });

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_ModeloId",
                table: "Vehiculos",
                column: "ModeloId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_Placa",
                table: "Vehiculos",
                column: "Placa");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_ProveedorId",
                table: "Vehiculos",
                column: "ProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_SucursalId",
                table: "Vehiculos",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_UsuarioRecibioId",
                table: "Vehiculos",
                column: "UsuarioRecibioId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculos_VIN",
                table: "Vehiculos",
                column: "VIN",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoTradeIns_AplicadoAVehiculoNuevoId",
                table: "VehiculoTradeIns",
                column: "AplicadoAVehiculoNuevoId");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoTradeIns_ClienteOrigenId",
                table: "VehiculoTradeIns",
                column: "ClienteOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_VehiculoTradeIns_VehiculoId",
                table: "VehiculoTradeIns",
                column: "VehiculoId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CotizacionLineas_Vehiculos_VehiculoId",
                table: "CotizacionLineas",
                column: "VehiculoId",
                principalTable: "Vehiculos",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_FacturaLineas_Vehiculos_VehiculoId",
                table: "FacturaLineas",
                column: "VehiculoId",
                principalTable: "Vehiculos",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CotizacionLineas_Vehiculos_VehiculoId",
                table: "CotizacionLineas");

            migrationBuilder.DropForeignKey(
                name: "FK_FacturaLineas_Vehiculos_VehiculoId",
                table: "FacturaLineas");

            migrationBuilder.DropTable(
                name: "VehiculoConsignaciones");

            migrationBuilder.DropTable(
                name: "VehiculoDocumentos");

            migrationBuilder.DropTable(
                name: "VehiculoEventos");

            migrationBuilder.DropTable(
                name: "VehiculoFotos");

            migrationBuilder.DropTable(
                name: "VehiculoPrecios");

            migrationBuilder.DropTable(
                name: "VehiculoTradeIns");

            migrationBuilder.DropTable(
                name: "Vehiculos");

            migrationBuilder.DropTable(
                name: "Colores");

            migrationBuilder.DropTable(
                name: "Modelos");

            migrationBuilder.DropTable(
                name: "Marcas");

            migrationBuilder.DropIndex(
                name: "IX_FacturaLineas_VehiculoId",
                table: "FacturaLineas");

            migrationBuilder.DropIndex(
                name: "IX_CotizacionLineas_VehiculoId",
                table: "CotizacionLineas");

            migrationBuilder.DropColumn(
                name: "VehiculoId",
                table: "FacturaLineas");

            migrationBuilder.DropColumn(
                name: "VehiculoId",
                table: "CotizacionLineas");

            migrationBuilder.DropColumn(
                name: "TipoCliente",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "PuedeAprobarPreciosVehiculo",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PuedeGenerarContratos",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PuedeGestionarVehiculos",
                table: "AspNetUsers");
        }
    }
}
