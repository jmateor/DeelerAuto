using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Facturapro.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddExpedientePlantillas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('VehiculoDocumentos') AND name = 'FacturaId')
                BEGIN
                    ALTER TABLE [dbo].[VehiculoDocumentos] ADD [FacturaId] INT NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('VehiculoDocumentos') AND name = 'Origen')
                BEGIN
                    ALTER TABLE [dbo].[VehiculoDocumentos] ADD [Origen] NVARCHAR(20) NOT NULL CONSTRAINT [DF_VehiculoDocumentos_Origen] DEFAULT 'Subido';
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('VehiculoDocumentos') AND name = 'ClienteId')
                BEGIN
                    ALTER TABLE [dbo].[VehiculoDocumentos] ADD [ClienteId] INT NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('VehiculoDocumentos') AND name = 'IX_VehiculoDocumentos_FacturaId')
                BEGIN
                    CREATE INDEX [IX_VehiculoDocumentos_FacturaId] ON [dbo].[VehiculoDocumentos]([FacturaId]);
                END

                IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_VehiculoDocumentos_Facturas_FacturaId')
                BEGIN
                    ALTER TABLE [dbo].[VehiculoDocumentos] DROP CONSTRAINT [FK_VehiculoDocumentos_Facturas_FacturaId];
                END
            ");

            migrationBuilder.AddColumn<string>(
                name: "AmbienteDGII",
                table: "ConfiguracionEmpresas",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "ExpedientePlantillas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoriaSlug = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NombreArchivo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RutaArchivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TipoMime = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
                    Activa = table.Column<bool>(type: "bit", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SubidoPorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FechaSubida = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActivadaPorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FechaActivacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpedientePlantillas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpedientePlantillas_AspNetUsers_ActivadaPorId",
                        column: x => x.ActivadaPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExpedientePlantillas_AspNetUsers_SubidoPorId",
                        column: x => x.SubidoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SmokeTestEjecucions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FechaInicio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaFin = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ambiente = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CasosTotales = table.Column<int>(type: "int", nullable: false),
                    CasosExitosos = table.Column<int>(type: "int", nullable: false),
                    CasosFallidos = table.Column<int>(type: "int", nullable: false),
                    DuracionTicks = table.Column<long>(type: "bigint", nullable: false),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Notas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmokeTestEjecucions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SmokeTestEjecucions_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ExpedientePlantillaTokens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExpedientePlantillaId = table.Column<int>(type: "int", nullable: false),
                    Token = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Ocurrencias = table.Column<int>(type: "int", nullable: false),
                    Descartado = table.Column<bool>(type: "bit", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpedientePlantillaTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpedientePlantillaTokens_ExpedientePlantillas_ExpedientePlantillaId",
                        column: x => x.ExpedientePlantillaId,
                        principalTable: "ExpedientePlantillas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SmokeTestEjecucionDetalles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SmokeTestEjecucionId = table.Column<int>(type: "int", nullable: false),
                    TipoECF = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Exitoso = table.Column<bool>(type: "bit", nullable: false),
                    TrackId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ENCF = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Error = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DuracionTicks = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmokeTestEjecucionDetalles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SmokeTestEjecucionDetalles_SmokeTestEjecucions_SmokeTestEjecucionId",
                        column: x => x.SmokeTestEjecucionId,
                        principalTable: "SmokeTestEjecucions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExpedientePlantillas_ActivadaPorId",
                table: "ExpedientePlantillas",
                column: "ActivadaPorId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpedientePlantillas_SubidoPorId",
                table: "ExpedientePlantillas",
                column: "SubidoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpedientePlantillaTokens_ExpedientePlantillaId",
                table: "ExpedientePlantillaTokens",
                column: "ExpedientePlantillaId");

            migrationBuilder.CreateIndex(
                name: "IX_SmokeTestEjecucionDetalles_SmokeTestEjecucionId_TipoECF",
                table: "SmokeTestEjecucionDetalles",
                columns: new[] { "SmokeTestEjecucionId", "TipoECF" });

            migrationBuilder.CreateIndex(
                name: "IX_SmokeTestEjecucions_Ambiente",
                table: "SmokeTestEjecucions",
                column: "Ambiente");

            migrationBuilder.CreateIndex(
                name: "IX_SmokeTestEjecucions_FechaInicio",
                table: "SmokeTestEjecucions",
                column: "FechaInicio");

            migrationBuilder.CreateIndex(
                name: "IX_SmokeTestEjecucions_UsuarioId",
                table: "SmokeTestEjecucions",
                column: "UsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_VehiculoDocumentos_Facturas_FacturaId",
                table: "VehiculoDocumentos",
                column: "FacturaId",
                principalTable: "Facturas",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_VehiculoDocumentos_Facturas_FacturaId')
                BEGIN
                    ALTER TABLE [dbo].[VehiculoDocumentos] DROP CONSTRAINT [FK_VehiculoDocumentos_Facturas_FacturaId];
                END
            ");

            migrationBuilder.DropTable(
                name: "ExpedientePlantillaTokens");

            migrationBuilder.DropTable(
                name: "SmokeTestEjecucionDetalles");

            migrationBuilder.DropTable(
                name: "ExpedientePlantillas");

            migrationBuilder.DropTable(
                name: "SmokeTestEjecucions");

            migrationBuilder.DropColumn(
                name: "AmbienteDGII",
                table: "ConfiguracionEmpresas");

            migrationBuilder.AddForeignKey(
                name: "FK_VehiculoDocumentos_Facturas_FacturaId",
                table: "VehiculoDocumentos",
                column: "FacturaId",
                principalTable: "Facturas",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
