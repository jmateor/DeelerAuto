using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Facturapro.Data.Migrations
{
    /// <summary>
    /// ADR-002: Migración EF vacía. Las columnas nuevas en VehiculoDocumentos se agregan con
    /// ALTER TABLE manual directo sobre la BD (no vía AddColumn aquí) porque la tabla ya existe
    /// en producción con datos.
    ///
    /// SQL aplicado manualmente (ver Docs/ADR-002-migraciones-manuales.md o ejecutar en SSMS):
    ///
    ///   ALTER TABLE [dbo].[VehiculoDocumentos]
    ///     ADD [FacturaId] INT NULL,
    ///         [Origen]    NVARCHAR(20) NOT NULL CONSTRAINT [DF_VehiculoDocumentos_Origen] DEFAULT 'Subido';
    ///
    ///   CREATE INDEX [IX_VehiculoDocumentos_FacturaId]
    ///     ON [dbo].[VehiculoDocumentos]([FacturaId]);
    ///
    ///   ALTER TABLE [dbo].[VehiculoDocumentos]
    ///     ADD CONSTRAINT [FK_VehiculoDocumentos_Facturas_FacturaId]
    ///     FOREIGN KEY ([FacturaId]) REFERENCES [dbo].[Facturas]([Id]) ON DELETE SET NULL;
    ///
    /// Rollback:
    ///   ALTER TABLE [dbo].[VehiculoDocumentos] DROP CONSTRAINT [FK_VehiculoDocumentos_Facturas_FacturaId];
    ///   DROP INDEX [IX_VehiculoDocumentos_FacturaId] ON [dbo].[VehiculoDocumentos];
    ///   ALTER TABLE [dbo].[VehiculoDocumentos] DROP COLUMN [FacturaId], [Origen];
    ///
    /// Razón: estas columnas se agregaron a la entidad VehiculoDocumento para soportar la
    /// auto-generación de documentos del expediente tras una venta POS
    /// (ver IVehiculoExpedienteAutoDocService y ADR-007).
    /// </summary>
    public partial class AddFacturaIdOrigenToVehiculoDocumento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
