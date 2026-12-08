using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Facturapro.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddClienteKyc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Esta migración es un marker: el SQL real se aplicó manualmente
            // mediante manual_AddClienteKyc.sql (ver ADR-002 sobre migraciones
            // personalizadas cuando EF no puede detectar el diff correctamente).
            //
            // El estado de la BD ya está sincronizado con el modelo:
            // - 23 campos KYC nuevos en Clientes
            // - 3 tablas nuevas: ClienteDocumentos, ClienteNotas, ClienteEventos
            // - VehiculoDocumentos.ClienteId + FK
            // - Índices correspondientes
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revertir manualmente ejecutando:
            // Data\Migrations\manual_AddClienteKyc_rollback.sql
        }
    }
}
