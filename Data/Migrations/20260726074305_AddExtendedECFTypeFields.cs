using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Facturapro.Data.Migrations
{
    /// <inheritdoc />
    /// <remarks>
    /// Migración editada manualmente siguiendo ADR-002: las tablas <c>Facturas</c>
    /// y <c>Proveedores</c> ya existen (creadas en InitialCreate), por lo que
    /// usamos <c>AddColumn</c> en lugar de <c>CreateTable</c>.
    ///
    /// Agrega los campos específicos para E43/E45/E46/E47 al modelo
    /// <see cref="Facturapro.Models.Entities.Factura"/> y
    /// <see cref="Facturapro.Models.Entities.Proveedor"/>.
    /// </remarks>
    public partial class AddExtendedECFTypeFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // === Factura: campos E43 Gastos Menores ===
            migrationBuilder.AddColumn<string>(
                name: "ProveedorGastoMenorNombre",
                table: "Facturas",
                type: "nvarchar(200)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProveedorGastoMenorDocumento",
                table: "Facturas",
                type: "nvarchar(20)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaGasto",
                table: "Facturas",
                type: "datetime2",
                nullable: true);

            // === Factura: campos E45 Gubernamental ===
            migrationBuilder.AddColumn<string>(
                name: "InstitucionGubernamentalNombre",
                table: "Facturas",
                type: "nvarchar(200)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InstitucionGubernamentalRNC",
                table: "Facturas",
                type: "nvarchar(50)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodigoProveedorEstado",
                table: "Facturas",
                type: "nvarchar(50)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NumeroOrdenCompra",
                table: "Facturas",
                type: "nvarchar(50)",
                nullable: true);

            // === Factura: campos E46 Exportaciones ===
            migrationBuilder.AddColumn<string>(
                name: "Incoterm",
                table: "Facturas",
                type: "nvarchar(3)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaisDestinoCodigo",
                table: "Facturas",
                type: "nvarchar(3)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PuertoEmbarque",
                table: "Facturas",
                type: "nvarchar(100)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PuertoDestino",
                table: "Facturas",
                type: "nvarchar(100)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NumeroDespacho",
                table: "Facturas",
                type: "nvarchar(50)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaEmbarque",
                table: "Facturas",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoExportacion",
                table: "Facturas",
                type: "nvarchar(20)",
                nullable: true);

            // === Factura: campos E47 Pagos al Exterior ===
            migrationBuilder.AddColumn<string>(
                name: "ProveedorExtranjeroNombre",
                table: "Facturas",
                type: "nvarchar(200)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProveedorExtranjeroTaxId",
                table: "Facturas",
                type: "nvarchar(50)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProveedorExtranjeroPaisCodigo",
                table: "Facturas",
                type: "nvarchar(3)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProveedorExtranjeroDireccion",
                table: "Facturas",
                type: "nvarchar(300)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoBienesServiciosAdquiridos",
                table: "Facturas",
                type: "nvarchar(3)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConceptoPagoExterior",
                table: "Facturas",
                type: "nvarchar(500)",
                nullable: true);

            // === Proveedor: campos E47 Pagos al Exterior ===
            migrationBuilder.AddColumn<bool>(
                name: "EsExtranjero",
                table: "Proveedores",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PaisCodigo",
                table: "Proveedores",
                type: "nvarchar(3)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxIdExtranjero",
                table: "Proveedores",
                type: "nvarchar(50)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoBienesServicios",
                table: "Proveedores",
                type: "nvarchar(3)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Proveedor
            migrationBuilder.DropColumn(name: "TipoBienesServicios", table: "Proveedores");
            migrationBuilder.DropColumn(name: "TaxIdExtranjero", table: "Proveedores");
            migrationBuilder.DropColumn(name: "PaisCodigo", table: "Proveedores");
            migrationBuilder.DropColumn(name: "EsExtranjero", table: "Proveedores");

            // Factura E47
            migrationBuilder.DropColumn(name: "ConceptoPagoExterior", table: "Facturas");
            migrationBuilder.DropColumn(name: "TipoBienesServiciosAdquiridos", table: "Facturas");
            migrationBuilder.DropColumn(name: "ProveedorExtranjeroDireccion", table: "Facturas");
            migrationBuilder.DropColumn(name: "ProveedorExtranjeroPaisCodigo", table: "Facturas");
            migrationBuilder.DropColumn(name: "ProveedorExtranjeroTaxId", table: "Facturas");
            migrationBuilder.DropColumn(name: "ProveedorExtranjeroNombre", table: "Facturas");

            // Factura E46
            migrationBuilder.DropColumn(name: "TipoExportacion", table: "Facturas");
            migrationBuilder.DropColumn(name: "FechaEmbarque", table: "Facturas");
            migrationBuilder.DropColumn(name: "NumeroDespacho", table: "Facturas");
            migrationBuilder.DropColumn(name: "PuertoDestino", table: "Facturas");
            migrationBuilder.DropColumn(name: "PuertoEmbarque", table: "Facturas");
            migrationBuilder.DropColumn(name: "PaisDestinoCodigo", table: "Facturas");
            migrationBuilder.DropColumn(name: "Incoterm", table: "Facturas");

            // Factura E45
            migrationBuilder.DropColumn(name: "NumeroOrdenCompra", table: "Facturas");
            migrationBuilder.DropColumn(name: "CodigoProveedorEstado", table: "Facturas");
            migrationBuilder.DropColumn(name: "InstitucionGubernamentalRNC", table: "Facturas");
            migrationBuilder.DropColumn(name: "InstitucionGubernamentalNombre", table: "Facturas");

            // Factura E43
            migrationBuilder.DropColumn(name: "FechaGasto", table: "Facturas");
            migrationBuilder.DropColumn(name: "ProveedorGastoMenorDocumento", table: "Facturas");
            migrationBuilder.DropColumn(name: "ProveedorGastoMenorNombre", table: "Facturas");
        }
    }
}
