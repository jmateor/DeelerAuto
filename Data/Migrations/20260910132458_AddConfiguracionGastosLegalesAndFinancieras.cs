using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Facturapro.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddConfiguracionGastosLegalesAndFinancieras : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Los scripts manuales pudieron crear parte del esquema antes de registrar esta migración.
            // Adoptar los objetos existentes y agregar solamente los que faltan, conservando sus datos.
            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[SolicitudesFinanciamiento]', N'EsPreEvaluacion') IS NULL
                BEGIN
                    ALTER TABLE [SolicitudesFinanciamiento] ADD [EsPreEvaluacion] bit NOT NULL DEFAULT CAST(0 AS bit);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[SolicitudesFinanciamiento]', N'IngresosMensualesCliente') IS NULL
                BEGIN
                    ALTER TABLE [SolicitudesFinanciamiento] ADD [IngresosMensualesCliente] decimal(18,2) NULL;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[SolicitudesFinanciamiento]', N'LugarTrabajoCliente') IS NULL
                BEGIN
                    ALTER TABLE [SolicitudesFinanciamiento] ADD [LugarTrabajoCliente] nvarchar(200) NULL;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[SolicitudesFinanciamiento]', N'MontoInicial') IS NULL
                BEGIN
                    ALTER TABLE [SolicitudesFinanciamiento] ADD [MontoInicial] decimal(18,2) NULL;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[SolicitudesFinanciamiento]', N'PorcentajeInicial') IS NULL
                BEGIN
                    ALTER TABLE [SolicitudesFinanciamiento] ADD [PorcentajeInicial] decimal(8,2) NULL;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[SolicitudesFinanciamiento]', N'PrecioVehiculo') IS NULL
                BEGIN
                    ALTER TABLE [SolicitudesFinanciamiento] ADD [PrecioVehiculo] decimal(18,2) NULL;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[SolicitudesFinanciamiento]', N'TasaInteresMensual') IS NULL
                BEGIN
                    ALTER TABLE [SolicitudesFinanciamiento] ADD [TasaInteresMensual] decimal(8,4) NULL;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[Financieras]', N'PlazoMaximoMesesPorDefecto') IS NULL
                BEGIN
                    ALTER TABLE [Financieras] ADD [PlazoMaximoMesesPorDefecto] int NOT NULL DEFAULT 60;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[Financieras]', N'PorcentajeFinanciamientoMaximo') IS NULL
                BEGIN
                    ALTER TABLE [Financieras] ADD [PorcentajeFinanciamientoMaximo] decimal(5,2) NOT NULL DEFAULT 85.0;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[Financieras]', N'PorcentajeInicialMinimo') IS NULL
                BEGIN
                    ALTER TABLE [Financieras] ADD [PorcentajeInicialMinimo] decimal(5,2) NOT NULL DEFAULT 15.0;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[Financieras]', N'TasaInteresAnualPorDefecto') IS NULL
                BEGIN
                    ALTER TABLE [Financieras] ADD [TasaInteresAnualPorDefecto] decimal(5,2) NOT NULL DEFAULT 15.6;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[Financieras]', N'TasaInteresMensualPorDefecto') IS NULL
                BEGIN
                    ALTER TABLE [Financieras] ADD [TasaInteresMensualPorDefecto] decimal(5,2) NOT NULL DEFAULT 1.3;
                END;
                """);

            migrationBuilder.Sql(
                """
                DECLARE @var0 sysname;
                SELECT @var0 = [d].[name]
                FROM [sys].[default_constraints] [d]
                INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
                WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ExpedientePlantillas]') AND [c].[name] = N'TipoMime');
                IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [ExpedientePlantillas] DROP CONSTRAINT [' + @var0 + '];');
                ALTER TABLE [ExpedientePlantillas] ALTER COLUMN [TipoMime] nvarchar(150) NULL;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[ConfiguracionEmpresas]', N'CobrarGastosLegalesPorDefecto') IS NULL
                BEGIN
                    ALTER TABLE [ConfiguracionEmpresas] ADD [CobrarGastosLegalesPorDefecto] bit NOT NULL DEFAULT CAST(1 AS bit);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[ConfiguracionEmpresas]', N'CostoActoVentaDefecto') IS NULL
                BEGIN
                    ALTER TABLE [ConfiguracionEmpresas] ADD [CostoActoVentaDefecto] decimal(18,2) NOT NULL DEFAULT 3500.0;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[ConfiguracionEmpresas]', N'CostoCartaRutaDefecto') IS NULL
                BEGIN
                    ALTER TABLE [ConfiguracionEmpresas] ADD [CostoCartaRutaDefecto] decimal(18,2) NOT NULL DEFAULT 1500.0;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[ConfiguracionEmpresas]', N'CostoOtrosGastosLegalesDefecto') IS NULL
                BEGIN
                    ALTER TABLE [ConfiguracionEmpresas] ADD [CostoOtrosGastosLegalesDefecto] decimal(18,2) NOT NULL DEFAULT 0.0;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[ConfiguracionEmpresas]', N'FacturarGastosLegalesPorDefecto') IS NULL
                BEGIN
                    ALTER TABLE [ConfiguracionEmpresas] ADD [FacturarGastosLegalesPorDefecto] bit NOT NULL DEFAULT CAST(1 AS bit);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[ConfiguracionEmpresas]', N'LoginBgPath') IS NULL
                BEGIN
                    ALTER TABLE [ConfiguracionEmpresas] ADD [LoginBgPath] nvarchar(500) NULL;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[ConfiguracionEmpresas]', N'LoginSlogan') IS NULL
                BEGIN
                    ALTER TABLE [ConfiguracionEmpresas] ADD [LoginSlogan] nvarchar(200) NULL;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[ConfiguracionEmpresas]', N'PorcentajeTraspasoDGII') IS NULL
                BEGIN
                    ALTER TABLE [ConfiguracionEmpresas] ADD [PorcentajeTraspasoDGII] decimal(5,2) NOT NULL DEFAULT 2.0;
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[LeadsVehiculos]', N'U') IS NULL
                BEGIN
                CREATE TABLE [LeadsVehiculos] (
                    [Id] int NOT NULL IDENTITY,
                    [Nombre] nvarchar(100) NOT NULL,
                    [Apellido] nvarchar(100) NULL,
                    [Telefono] nvarchar(50) NOT NULL,
                    [Email] nvarchar(150) NULL,
                    [RncCedula] nvarchar(20) NULL,
                    [CanalOrigen] nvarchar(50) NOT NULL,
                    [EtapaPipeline] nvarchar(30) NOT NULL,
                    [VehiculoInteresId] int NULL,
                    [MarcaInteres] nvarchar(100) NULL,
                    [ModeloInteres] nvarchar(100) NULL,
                    [PresupuestoMaximo] decimal(18,2) NULL,
                    [VendedorAsignadoId] nvarchar(450) NULL,
                    [MotivoPerdida] nvarchar(500) NULL,
                    [Notas] nvarchar(1000) NULL,
                    [FechaCreacion] datetime2 NOT NULL,
                    [FechaUltimoContacto] datetime2 NULL,
                    [ProximaAccionFecha] datetime2 NULL,
                    [ProximaAccionDetalle] nvarchar(250) NULL,
                    [ClienteConvertidoId] int NULL,
                    [Activo] bit NOT NULL,
                    CONSTRAINT [PK_LeadsVehiculos] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_LeadsVehiculos_AspNetUsers_VendedorAsignadoId] FOREIGN KEY ([VendedorAsignadoId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE SET NULL,
                    CONSTRAINT [FK_LeadsVehiculos_Clientes_ClienteConvertidoId] FOREIGN KEY ([ClienteConvertidoId]) REFERENCES [Clientes] ([Id]) ON DELETE SET NULL,
                    CONSTRAINT [FK_LeadsVehiculos_Vehiculos_VehiculoInteresId] FOREIGN KEY ([VehiculoInteresId]) REFERENCES [Vehiculos] ([Id]) ON DELETE SET NULL
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[VehiculoCustodiaRegistros]', N'U') IS NULL
                BEGIN
                CREATE TABLE [VehiculoCustodiaRegistros] (
                    [Id] int NOT NULL IDENTITY,
                    [VehiculoId] int NOT NULL,
                    [FinancieraId] int NOT NULL,
                    [NumeroCasoExpediente] nvarchar(100) NULL,
                    [ClienteDeudorNombre] nvarchar(200) NOT NULL,
                    [ClienteDeudorRncCedula] nvarchar(30) NULL,
                    [ClienteDeudorTelefono] nvarchar(30) NULL,
                    [FechaIngreso] datetime2 NOT NULL,
                    [FechaVencimientoGracia] datetime2 NOT NULL,
                    [FechaLiberacionReal] datetime2 NULL,
                    [EstadoCustodia] nvarchar(30) NOT NULL,
                    [MotorEnciende] bit NOT NULL,
                    [CondicionMecanica] nvarchar(50) NOT NULL,
                    [NivelCombustible] nvarchar(30) NOT NULL,
                    [KilometrajeEntrada] int NOT NULL,
                    [TieneLlaveOriginal] bit NOT NULL,
                    [TieneCopiaLlave] bit NOT NULL,
                    [TieneMatriculaOriginal] bit NOT NULL,
                    [TieneMarbeteAlDia] bit NOT NULL,
                    [TieneSeguroVigente] bit NOT NULL,
                    [TarifaDiariaParqueo] decimal(18,2) NOT NULL,
                    [AlmacenId] int NOT NULL,
                    [Fila] nvarchar(20) NULL,
                    [Posicion] nvarchar(20) NULL,
                    [FotoExteriorFrente] nvarchar(500) NULL,
                    [FotoExteriorTrasera] nvarchar(500) NULL,
                    [FotoExteriorLateralIzq] nvarchar(500) NULL,
                    [FotoExteriorLateralDer] nvarchar(500) NULL,
                    [FotoInteriorTablero] nvarchar(500) NULL,
                    [FotoInteriorAsientos] nvarchar(500) NULL,
                    [FotoMotor] nvarchar(500) NULL,
                    [FotoActaIncautacion] nvarchar(500) NULL,
                    [ObservacionesRecepcion] nvarchar(2000) NULL,
                    [ObservacionesLiberacion] nvarchar(2000) NULL,
                    [UsuarioRecibioId] nvarchar(450) NULL,
                    [UsuarioLiberoId] nvarchar(450) NULL,
                    CONSTRAINT [PK_VehiculoCustodiaRegistros] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_VehiculoCustodiaRegistros_Almacenes_AlmacenId] FOREIGN KEY ([AlmacenId]) REFERENCES [Almacenes] ([Id]),
                    CONSTRAINT [FK_VehiculoCustodiaRegistros_Financieras_FinancieraId] FOREIGN KEY ([FinancieraId]) REFERENCES [Financieras] ([Id]),
                    CONSTRAINT [FK_VehiculoCustodiaRegistros_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos] ([Id])
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[VehiculoGarantias]', N'U') IS NULL
                BEGIN
                CREATE TABLE [VehiculoGarantias] (
                    [Id] int NOT NULL IDENTITY,
                    [NumeroCertificado] nvarchar(50) NOT NULL,
                    [VehiculoId] int NOT NULL,
                    [ClienteId] int NOT NULL,
                    [FacturaVentaId] int NULL,
                    [TipoCobertura] nvarchar(100) NOT NULL,
                    [MesesGarantia] int NOT NULL,
                    [KilometrajeLimite] int NOT NULL,
                    [KilometrajeInicial] int NOT NULL,
                    [FechaInicio] datetime2 NOT NULL,
                    [FechaVencimiento] datetime2 NOT NULL,
                    [Estado] nvarchar(30) NOT NULL,
                    [ClausulasEspeciales] nvarchar(2000) NULL,
                    [UsuarioEmisorId] nvarchar(450) NOT NULL,
                    CONSTRAINT [PK_VehiculoGarantias] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_VehiculoGarantias_AspNetUsers_UsuarioEmisorId] FOREIGN KEY ([UsuarioEmisorId]) REFERENCES [AspNetUsers] ([Id]),
                    CONSTRAINT [FK_VehiculoGarantias_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes] ([Id]),
                    CONSTRAINT [FK_VehiculoGarantias_Facturas_FacturaVentaId] FOREIGN KEY ([FacturaVentaId]) REFERENCES [Facturas] ([Id]),
                    CONSTRAINT [FK_VehiculoGarantias_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos] ([Id])
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[VehiculoGastos]', N'U') IS NULL
                BEGIN
                CREATE TABLE [VehiculoGastos] (
                    [Id] int NOT NULL IDENTITY,
                    [VehiculoId] int NOT NULL,
                    [TipoGasto] nvarchar(50) NOT NULL,
                    [Concepto] nvarchar(200) NOT NULL,
                    [Monto] decimal(18,2) NOT NULL,
                    [Moneda] nvarchar(10) NOT NULL,
                    [TasaCambio] decimal(18,4) NOT NULL,
                    [MontoDOP] decimal(18,2) NOT NULL,
                    [EsCapitalizableAlCosto] bit NOT NULL,
                    [ProveedorId] int NULL,
                    [TallerOTercero] nvarchar(150) NULL,
                    [NumeroFacturaNCF] nvarchar(50) NULL,
                    [FechaGasto] datetime2 NOT NULL,
                    [FechaRegistro] datetime2 NOT NULL,
                    [UsuarioRegistroId] nvarchar(450) NULL,
                    [ComprobanteUrl] nvarchar(500) NULL,
                    [Notas] nvarchar(1000) NULL,
                    CONSTRAINT [PK_VehiculoGastos] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_VehiculoGastos_AspNetUsers_UsuarioRegistroId] FOREIGN KEY ([UsuarioRegistroId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE SET NULL,
                    CONSTRAINT [FK_VehiculoGastos_Proveedores_ProveedorId] FOREIGN KEY ([ProveedorId]) REFERENCES [Proveedores] ([Id]) ON DELETE SET NULL,
                    CONSTRAINT [FK_VehiculoGastos_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos] ([Id]) ON DELETE CASCADE
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[VehiculoGestoriaTramites]', N'U') IS NULL
                BEGIN
                CREATE TABLE [VehiculoGestoriaTramites] (
                    [Id] int NOT NULL IDENTITY,
                    [VehiculoId] int NOT NULL,
                    [ClienteId] int NULL,
                    [TipoTramite] nvarchar(50) NOT NULL,
                    [EstadoTramite] nvarchar(30) NOT NULL,
                    [NumeroReciboDGII] nvarchar(50) NULL,
                    [MontoImpuestoDGII] decimal(18,2) NOT NULL,
                    [HonorariosGestoria] decimal(18,2) NOT NULL,
                    [FechaInicio] datetime2 NOT NULL,
                    [FechaEstimadaEntrega] datetime2 NULL,
                    [FechaFinalizacion] datetime2 NULL,
                    [GestorResponsable] nvarchar(100) NULL,
                    [AgenciaDGII] nvarchar(100) NULL,
                    [MatriculaNuevaUrl] nvarchar(500) NULL,
                    [Notas] nvarchar(1000) NULL,
                    [FechaRegistro] datetime2 NOT NULL,
                    [UsuarioRegistroId] nvarchar(450) NULL,
                    CONSTRAINT [PK_VehiculoGestoriaTramites] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_VehiculoGestoriaTramites_AspNetUsers_UsuarioRegistroId] FOREIGN KEY ([UsuarioRegistroId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE SET NULL,
                    CONSTRAINT [FK_VehiculoGestoriaTramites_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes] ([Id]) ON DELETE SET NULL,
                    CONSTRAINT [FK_VehiculoGestoriaTramites_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos] ([Id]) ON DELETE CASCADE
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[VehiculoInspecciones]', N'U') IS NULL
                BEGIN
                CREATE TABLE [VehiculoInspecciones] (
                    [Id] int NOT NULL IDENTITY,
                    [VehiculoId] int NOT NULL,
                    [TipoInspeccion] nvarchar(50) NOT NULL,
                    [FechaInspeccion] datetime2 NOT NULL,
                    [Kilometraje] int NOT NULL,
                    [NivelCombustible] nvarchar(20) NOT NULL,
                    [BateriaEstado] nvarchar(30) NOT NULL,
                    [NeumaticosEstado] nvarchar(30) NOT NULL,
                    [TieneGatoYHerramientas] bit NOT NULL,
                    [TieneGomaRepuesto] bit NOT NULL,
                    [TieneBotiquinYTriangulo] bit NOT NULL,
                    [TieneManualesYDosLlaves] bit NOT NULL,
                    [TieneAlfombrasOriginales] bit NOT NULL,
                    [TieneTuercaSeguridad] bit NOT NULL,
                    [PuntuacionGeneral] int NOT NULL,
                    [ResultadoAprobacion] nvarchar(30) NOT NULL,
                    [DiagramaDanosJson] nvarchar(max) NULL,
                    [ChecklistJson] nvarchar(max) NULL,
                    [FirmaInspectorUrl] nvarchar(500) NULL,
                    [FirmaClienteUrl] nvarchar(500) NULL,
                    [ObservacionesGenerales] nvarchar(1000) NULL,
                    [InspectorUsuarioId] nvarchar(450) NULL,
                    [FechaRegistro] datetime2 NOT NULL,
                    CONSTRAINT [PK_VehiculoInspecciones] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_VehiculoInspecciones_AspNetUsers_InspectorUsuarioId] FOREIGN KEY ([InspectorUsuarioId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE SET NULL,
                    CONSTRAINT [FK_VehiculoInspecciones_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos] ([Id]) ON DELETE CASCADE
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[VehiculoSeparaciones]', N'U') IS NULL
                BEGIN
                CREATE TABLE [VehiculoSeparaciones] (
                    [Id] int NOT NULL IDENTITY,
                    [NumeroRecibo] nvarchar(50) NOT NULL,
                    [VehiculoId] int NOT NULL,
                    [ClienteId] int NOT NULL,
                    [UsuarioId] nvarchar(450) NOT NULL,
                    [MontoAbono] decimal(18,2) NOT NULL,
                    [PrecioTotalPactado] decimal(18,2) NOT NULL,
                    [MetodoPago] nvarchar(50) NOT NULL,
                    [ReferenciaPago] nvarchar(100) NULL,
                    [FechaSeparacion] datetime2 NOT NULL,
                    [FechaLimite] datetime2 NOT NULL,
                    [Estado] nvarchar(30) NOT NULL,
                    [FacturaVentaId] int NULL,
                    [Notas] nvarchar(1000) NULL,
                    [FechaResolucion] datetime2 NULL,
                    CONSTRAINT [PK_VehiculoSeparaciones] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_VehiculoSeparaciones_AspNetUsers_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [AspNetUsers] ([Id]),
                    CONSTRAINT [FK_VehiculoSeparaciones_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes] ([Id]),
                    CONSTRAINT [FK_VehiculoSeparaciones_Facturas_FacturaVentaId] FOREIGN KEY ([FacturaVentaId]) REFERENCES [Facturas] ([Id]),
                    CONSTRAINT [FK_VehiculoSeparaciones_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos] ([Id])
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[VehiculoSindicaciones]', N'U') IS NULL
                BEGIN
                CREATE TABLE [VehiculoSindicaciones] (
                    [Id] int NOT NULL IDENTITY,
                    [VehiculoId] int NOT NULL,
                    [Portal] nvarchar(50) NOT NULL,
                    [EstadoPublicacion] nvarchar(30) NOT NULL,
                    [UrlPublicacionExterna] nvarchar(500) NULL,
                    [IdPublicacionExterna] nvarchar(100) NULL,
                    [FechaUltimaSincronizacion] datetime2 NULL,
                    [MensajeRespuestaApi] nvarchar(500) NULL,
                    [PrecioPublicado] decimal(18,2) NOT NULL,
                    [Moneda] nvarchar(10) NOT NULL,
                    [HabilitarAutoSync] bit NOT NULL,
                    [FechaCreacion] datetime2 NOT NULL,
                    CONSTRAINT [PK_VehiculoSindicaciones] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_VehiculoSindicaciones_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos] ([Id]) ON DELETE CASCADE
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[VendedorMetas]', N'U') IS NULL
                BEGIN
                CREATE TABLE [VendedorMetas] (
                    [Id] int NOT NULL IDENTITY,
                    [UsuarioId] nvarchar(450) NOT NULL,
                    [Mes] int NOT NULL,
                    [Anio] int NOT NULL,
                    [MetaUnidades] int NOT NULL,
                    [MetaMontoFacturado] decimal(18,2) NOT NULL,
                    [BonoCumplimiento] decimal(18,2) NOT NULL,
                    [FechaAsignacion] datetime2 NOT NULL,
                    [Notas] nvarchar(500) NULL,
                    CONSTRAINT [PK_VendedorMetas] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_VendedorMetas_AspNetUsers_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[WhatsAppPlantillas]', N'U') IS NULL
                BEGIN
                CREATE TABLE [WhatsAppPlantillas] (
                    [Id] int NOT NULL IDENTITY,
                    [Codigo] nvarchar(50) NOT NULL,
                    [Nombre] nvarchar(100) NOT NULL,
                    [Categoria] nvarchar(50) NOT NULL,
                    [ContenidoMensaje] nvarchar(max) NOT NULL,
                    [VariablesDisponibles] nvarchar(200) NOT NULL,
                    [Activo] bit NOT NULL,
                    CONSTRAINT [PK_WhatsAppPlantillas] PRIMARY KEY ([Id])
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[VehiculoTestDrives]', N'U') IS NULL
                BEGIN
                CREATE TABLE [VehiculoTestDrives] (
                    [Id] int NOT NULL IDENTITY,
                    [VehiculoId] int NOT NULL,
                    [LeadId] int NULL,
                    [ClienteId] int NULL,
                    [NombreConductor] nvarchar(150) NOT NULL,
                    [NumeroLicencia] nvarchar(30) NOT NULL,
                    [VencimientoLicencia] datetime2 NULL,
                    [FotoLicenciaUrl] nvarchar(500) NULL,
                    [FechaHoraInicio] datetime2 NOT NULL,
                    [FechaHoraFin] datetime2 NULL,
                    [KilometrajeInicial] int NOT NULL,
                    [KilometrajeFinal] int NULL,
                    [NivelCombustibleInicial] nvarchar(20) NOT NULL,
                    [VendedorAcompananteId] nvarchar(450) NULL,
                    [Estado] nvarchar(30) NOT NULL,
                    [CalificacionInteres] int NOT NULL,
                    [Observaciones] nvarchar(1000) NULL,
                    [CartaResponsabilidadFirmadaUrl] nvarchar(500) NULL,
                    [FechaRegistro] datetime2 NOT NULL,
                    CONSTRAINT [PK_VehiculoTestDrives] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_VehiculoTestDrives_AspNetUsers_VendedorAcompananteId] FOREIGN KEY ([VendedorAcompananteId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE SET NULL,
                    CONSTRAINT [FK_VehiculoTestDrives_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes] ([Id]) ON DELETE SET NULL,
                    CONSTRAINT [FK_VehiculoTestDrives_LeadsVehiculos_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [LeadsVehiculos] ([Id]) ON DELETE SET NULL,
                    CONSTRAINT [FK_VehiculoTestDrives_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos] ([Id]) ON DELETE CASCADE
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[VehiculoGarantiaReclamos]', N'U') IS NULL
                BEGIN
                CREATE TABLE [VehiculoGarantiaReclamos] (
                    [Id] int NOT NULL IDENTITY,
                    [VehiculoGarantiaId] int NOT NULL,
                    [NumeroOrden] nvarchar(50) NOT NULL,
                    [FechaReclamo] datetime2 NOT NULL,
                    [KilometrajeActual] int NOT NULL,
                    [FallaReportada] nvarchar(1000) NOT NULL,
                    [DiagnosticoTecnico] nvarchar(1000) NULL,
                    [TallerAsignado] nvarchar(150) NULL,
                    [CostoReparacion] decimal(18,2) NOT NULL,
                    [ImputacionGasto] nvarchar(50) NOT NULL,
                    [Estado] nvarchar(30) NOT NULL,
                    [SolucionAplicada] nvarchar(1000) NULL,
                    [FechaResolucion] datetime2 NULL,
                    [UsuarioRegistroId] nvarchar(450) NOT NULL,
                    CONSTRAINT [PK_VehiculoGarantiaReclamos] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_VehiculoGarantiaReclamos_AspNetUsers_UsuarioRegistroId] FOREIGN KEY ([UsuarioRegistroId]) REFERENCES [AspNetUsers] ([Id]),
                    CONSTRAINT [FK_VehiculoGarantiaReclamos_VehiculoGarantias_VehiculoGarantiaId] FOREIGN KEY ([VehiculoGarantiaId]) REFERENCES [VehiculoGarantias] ([Id]) ON DELETE CASCADE
                );
                END;
                """);

            migrationBuilder.Sql(
                """
                SET IDENTITY_INSERT [WhatsAppPlantillas] ON;
                IF NOT EXISTS (SELECT 1 FROM [WhatsAppPlantillas] WHERE [Id] = 1 OR [Codigo] = N'BienvenidaLead')
                BEGIN
                    INSERT INTO [WhatsAppPlantillas] ([Id], [Activo], [Categoria], [Codigo], [ContenidoMensaje], [Nombre], [VariablesDisponibles])
                    VALUES (1, CAST(1 AS bit), N'CRM', N'BienvenidaLead', N'¡Hola {NombreCliente}! 👋 Gracias por tu interés en nuestro {Marca} {Modelo} {Anio} en AutoDealer Pro. 🚗✨ El precio es de {Precio}. ¿Te gustaría agendar una prueba de manejo o recibir fotos en detalle?', N'Bienvenida a Nuevo Prospecto (Lead)', N'{NombreCliente}, {Marca}, {Modelo}, {Anio}, {Precio}, {Vendedor}, {LinkPortal}');
                END;
                IF NOT EXISTS (SELECT 1 FROM [WhatsAppPlantillas] WHERE [Id] = 2 OR [Codigo] = N'ConfirmacionTestDrive')
                BEGIN
                    INSERT INTO [WhatsAppPlantillas] ([Id], [Activo], [Categoria], [Codigo], [ContenidoMensaje], [Nombre], [VariablesDisponibles])
                    VALUES (2, CAST(1 AS bit), N'CRM', N'ConfirmacionTestDrive', N'Estimado/a {NombreCliente}, confirmamos tu Test Drive para el {Marca} {Modelo} {Anio}. 🏎️ Te esperamos en nuestro showroom. Tu asesor {Vendedor} estará listo para acompañarte. 📍 ¡Trae tu licencia vigente!', N'Confirmación de Prueba de Manejo (Test Drive)', N'{NombreCliente}, {Marca}, {Modelo}, {Anio}, {Vendedor}, {TelefonoDealer}');
                END;
                IF NOT EXISTS (SELECT 1 FROM [WhatsAppPlantillas] WHERE [Id] = 3 OR [Codigo] = N'FelicidadesEntrega')
                BEGIN
                    INSERT INTO [WhatsAppPlantillas] ([Id], [Activo], [Categoria], [Codigo], [ContenidoMensaje], [Nombre], [VariablesDisponibles])
                    VALUES (3, CAST(1 AS bit), N'Ventas', N'FelicidadesEntrega', N'🎉 ¡Felicidades {NombreCliente}! Hoy te llevas a casa tu nuevo {Marca} {Modelo} {Anio}. 🚘 Disfruta cada kilómetro con la garantía y respaldo de AutoDealer Pro. ¡Estamos a tu orden para tus mantenimientos!', N'Felicidades por Entrega de Vehículo', N'{NombreCliente}, {Marca}, {Modelo}, {Anio}, {Vendedor}');
                END;
                IF NOT EXISTS (SELECT 1 FROM [WhatsAppPlantillas] WHERE [Id] = 4 OR [Codigo] = N'RecordatorioMarbeteMantenimiento')
                BEGIN
                    INSERT INTO [WhatsAppPlantillas] ([Id], [Activo], [Categoria], [Codigo], [ContenidoMensaje], [Nombre], [VariablesDisponibles])
                    VALUES (4, CAST(1 AS bit), N'PostVenta', N'RecordatorioMarbeteMantenimiento', N'Hola {NombreCliente}, te saludamos de AutoDealer Pro. Te recordamos que tu {Marca} {Modelo} está próximo a su servicio preventivo / renovación de marbete DGII. 📋 Contáctanos para agendar tu cita.', N'Aviso de Mantenimiento / Renovación Marbete', N'{NombreCliente}, {Marca}, {Modelo}, {TelefonoDealer}');
                END;
                SET IDENTITY_INSERT [WhatsAppPlantillas] OFF;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[LeadsVehiculos]') AND name = N'IX_LeadsVehiculos_CanalOrigen')
                BEGIN
                    CREATE INDEX [IX_LeadsVehiculos_CanalOrigen] ON [LeadsVehiculos] ([CanalOrigen]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[LeadsVehiculos]') AND name = N'IX_LeadsVehiculos_ClienteConvertidoId')
                BEGIN
                    CREATE INDEX [IX_LeadsVehiculos_ClienteConvertidoId] ON [LeadsVehiculos] ([ClienteConvertidoId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[LeadsVehiculos]') AND name = N'IX_LeadsVehiculos_EtapaPipeline')
                BEGIN
                    CREATE INDEX [IX_LeadsVehiculos_EtapaPipeline] ON [LeadsVehiculos] ([EtapaPipeline]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[LeadsVehiculos]') AND name = N'IX_LeadsVehiculos_FechaCreacion')
                BEGIN
                    CREATE INDEX [IX_LeadsVehiculos_FechaCreacion] ON [LeadsVehiculos] ([FechaCreacion]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[LeadsVehiculos]') AND name = N'IX_LeadsVehiculos_VehiculoInteresId')
                BEGIN
                    CREATE INDEX [IX_LeadsVehiculos_VehiculoInteresId] ON [LeadsVehiculos] ([VehiculoInteresId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[LeadsVehiculos]') AND name = N'IX_LeadsVehiculos_VendedorAsignadoId')
                BEGIN
                    CREATE INDEX [IX_LeadsVehiculos_VendedorAsignadoId] ON [LeadsVehiculos] ([VendedorAsignadoId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoCustodiaRegistros]') AND name = N'IX_VehiculoCustodiaRegistros_AlmacenId')
                BEGIN
                    CREATE INDEX [IX_VehiculoCustodiaRegistros_AlmacenId] ON [VehiculoCustodiaRegistros] ([AlmacenId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoCustodiaRegistros]') AND name = N'IX_VehiculoCustodiaRegistros_FinancieraId')
                BEGIN
                    CREATE INDEX [IX_VehiculoCustodiaRegistros_FinancieraId] ON [VehiculoCustodiaRegistros] ([FinancieraId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoCustodiaRegistros]') AND name = N'IX_VehiculoCustodiaRegistros_VehiculoId')
                BEGIN
                    CREATE INDEX [IX_VehiculoCustodiaRegistros_VehiculoId] ON [VehiculoCustodiaRegistros] ([VehiculoId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGarantiaReclamos]') AND name = N'IX_VehiculoGarantiaReclamos_UsuarioRegistroId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGarantiaReclamos_UsuarioRegistroId] ON [VehiculoGarantiaReclamos] ([UsuarioRegistroId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGarantiaReclamos]') AND name = N'IX_VehiculoGarantiaReclamos_VehiculoGarantiaId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGarantiaReclamos_VehiculoGarantiaId] ON [VehiculoGarantiaReclamos] ([VehiculoGarantiaId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGarantias]') AND name = N'IX_VehiculoGarantias_ClienteId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGarantias_ClienteId] ON [VehiculoGarantias] ([ClienteId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGarantias]') AND name = N'IX_VehiculoGarantias_FacturaVentaId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGarantias_FacturaVentaId] ON [VehiculoGarantias] ([FacturaVentaId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGarantias]') AND name = N'IX_VehiculoGarantias_UsuarioEmisorId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGarantias_UsuarioEmisorId] ON [VehiculoGarantias] ([UsuarioEmisorId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGarantias]') AND name = N'IX_VehiculoGarantias_VehiculoId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGarantias_VehiculoId] ON [VehiculoGarantias] ([VehiculoId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGastos]') AND name = N'IX_VehiculoGastos_FechaGasto')
                BEGIN
                    CREATE INDEX [IX_VehiculoGastos_FechaGasto] ON [VehiculoGastos] ([FechaGasto]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGastos]') AND name = N'IX_VehiculoGastos_ProveedorId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGastos_ProveedorId] ON [VehiculoGastos] ([ProveedorId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGastos]') AND name = N'IX_VehiculoGastos_TipoGasto')
                BEGIN
                    CREATE INDEX [IX_VehiculoGastos_TipoGasto] ON [VehiculoGastos] ([TipoGasto]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGastos]') AND name = N'IX_VehiculoGastos_UsuarioRegistroId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGastos_UsuarioRegistroId] ON [VehiculoGastos] ([UsuarioRegistroId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGastos]') AND name = N'IX_VehiculoGastos_VehiculoId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGastos_VehiculoId] ON [VehiculoGastos] ([VehiculoId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGestoriaTramites]') AND name = N'IX_VehiculoGestoriaTramites_ClienteId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGestoriaTramites_ClienteId] ON [VehiculoGestoriaTramites] ([ClienteId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGestoriaTramites]') AND name = N'IX_VehiculoGestoriaTramites_EstadoTramite')
                BEGIN
                    CREATE INDEX [IX_VehiculoGestoriaTramites_EstadoTramite] ON [VehiculoGestoriaTramites] ([EstadoTramite]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGestoriaTramites]') AND name = N'IX_VehiculoGestoriaTramites_FechaInicio')
                BEGIN
                    CREATE INDEX [IX_VehiculoGestoriaTramites_FechaInicio] ON [VehiculoGestoriaTramites] ([FechaInicio]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGestoriaTramites]') AND name = N'IX_VehiculoGestoriaTramites_TipoTramite')
                BEGIN
                    CREATE INDEX [IX_VehiculoGestoriaTramites_TipoTramite] ON [VehiculoGestoriaTramites] ([TipoTramite]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGestoriaTramites]') AND name = N'IX_VehiculoGestoriaTramites_UsuarioRegistroId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGestoriaTramites_UsuarioRegistroId] ON [VehiculoGestoriaTramites] ([UsuarioRegistroId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoGestoriaTramites]') AND name = N'IX_VehiculoGestoriaTramites_VehiculoId')
                BEGIN
                    CREATE INDEX [IX_VehiculoGestoriaTramites_VehiculoId] ON [VehiculoGestoriaTramites] ([VehiculoId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoInspecciones]') AND name = N'IX_VehiculoInspecciones_FechaInspeccion')
                BEGIN
                    CREATE INDEX [IX_VehiculoInspecciones_FechaInspeccion] ON [VehiculoInspecciones] ([FechaInspeccion]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoInspecciones]') AND name = N'IX_VehiculoInspecciones_InspectorUsuarioId')
                BEGIN
                    CREATE INDEX [IX_VehiculoInspecciones_InspectorUsuarioId] ON [VehiculoInspecciones] ([InspectorUsuarioId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoInspecciones]') AND name = N'IX_VehiculoInspecciones_ResultadoAprobacion')
                BEGIN
                    CREATE INDEX [IX_VehiculoInspecciones_ResultadoAprobacion] ON [VehiculoInspecciones] ([ResultadoAprobacion]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoInspecciones]') AND name = N'IX_VehiculoInspecciones_TipoInspeccion')
                BEGIN
                    CREATE INDEX [IX_VehiculoInspecciones_TipoInspeccion] ON [VehiculoInspecciones] ([TipoInspeccion]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoInspecciones]') AND name = N'IX_VehiculoInspecciones_VehiculoId')
                BEGIN
                    CREATE INDEX [IX_VehiculoInspecciones_VehiculoId] ON [VehiculoInspecciones] ([VehiculoId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoSeparaciones]') AND name = N'IX_VehiculoSeparaciones_ClienteId')
                BEGIN
                    CREATE INDEX [IX_VehiculoSeparaciones_ClienteId] ON [VehiculoSeparaciones] ([ClienteId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoSeparaciones]') AND name = N'IX_VehiculoSeparaciones_FacturaVentaId')
                BEGIN
                    CREATE INDEX [IX_VehiculoSeparaciones_FacturaVentaId] ON [VehiculoSeparaciones] ([FacturaVentaId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoSeparaciones]') AND name = N'IX_VehiculoSeparaciones_UsuarioId')
                BEGIN
                    CREATE INDEX [IX_VehiculoSeparaciones_UsuarioId] ON [VehiculoSeparaciones] ([UsuarioId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoSeparaciones]') AND name = N'IX_VehiculoSeparaciones_VehiculoId')
                BEGIN
                    CREATE INDEX [IX_VehiculoSeparaciones_VehiculoId] ON [VehiculoSeparaciones] ([VehiculoId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoSindicaciones]') AND name = N'IX_VehiculoSindicaciones_EstadoPublicacion')
                BEGIN
                    CREATE INDEX [IX_VehiculoSindicaciones_EstadoPublicacion] ON [VehiculoSindicaciones] ([EstadoPublicacion]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoSindicaciones]') AND name = N'IX_VehiculoSindicaciones_Portal')
                BEGIN
                    CREATE INDEX [IX_VehiculoSindicaciones_Portal] ON [VehiculoSindicaciones] ([Portal]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoSindicaciones]') AND name = N'IX_VehiculoSindicaciones_VehiculoId_Portal')
                BEGIN
                    CREATE UNIQUE INDEX [IX_VehiculoSindicaciones_VehiculoId_Portal] ON [VehiculoSindicaciones] ([VehiculoId], [Portal]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoTestDrives]') AND name = N'IX_VehiculoTestDrives_ClienteId')
                BEGIN
                    CREATE INDEX [IX_VehiculoTestDrives_ClienteId] ON [VehiculoTestDrives] ([ClienteId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoTestDrives]') AND name = N'IX_VehiculoTestDrives_Estado')
                BEGIN
                    CREATE INDEX [IX_VehiculoTestDrives_Estado] ON [VehiculoTestDrives] ([Estado]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoTestDrives]') AND name = N'IX_VehiculoTestDrives_FechaHoraInicio')
                BEGIN
                    CREATE INDEX [IX_VehiculoTestDrives_FechaHoraInicio] ON [VehiculoTestDrives] ([FechaHoraInicio]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoTestDrives]') AND name = N'IX_VehiculoTestDrives_LeadId')
                BEGIN
                    CREATE INDEX [IX_VehiculoTestDrives_LeadId] ON [VehiculoTestDrives] ([LeadId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoTestDrives]') AND name = N'IX_VehiculoTestDrives_VehiculoId')
                BEGIN
                    CREATE INDEX [IX_VehiculoTestDrives_VehiculoId] ON [VehiculoTestDrives] ([VehiculoId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VehiculoTestDrives]') AND name = N'IX_VehiculoTestDrives_VendedorAcompananteId')
                BEGIN
                    CREATE INDEX [IX_VehiculoTestDrives_VendedorAcompananteId] ON [VehiculoTestDrives] ([VendedorAcompananteId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[VendedorMetas]') AND name = N'IX_VendedorMetas_UsuarioId')
                BEGIN
                    CREATE INDEX [IX_VendedorMetas_UsuarioId] ON [VendedorMetas] ([UsuarioId]);
                END;
                """);

            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[WhatsAppPlantillas]') AND name = N'IX_WhatsAppPlantillas_Codigo')
                BEGIN
                    CREATE UNIQUE INDEX [IX_WhatsAppPlantillas_Codigo] ON [WhatsAppPlantillas] ([Codigo]);
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VehiculoCustodiaRegistros");

            migrationBuilder.DropTable(
                name: "VehiculoGarantiaReclamos");

            migrationBuilder.DropTable(
                name: "VehiculoGastos");

            migrationBuilder.DropTable(
                name: "VehiculoGestoriaTramites");

            migrationBuilder.DropTable(
                name: "VehiculoInspecciones");

            migrationBuilder.DropTable(
                name: "VehiculoSeparaciones");

            migrationBuilder.DropTable(
                name: "VehiculoSindicaciones");

            migrationBuilder.DropTable(
                name: "VehiculoTestDrives");

            migrationBuilder.DropTable(
                name: "VendedorMetas");

            migrationBuilder.DropTable(
                name: "WhatsAppPlantillas");

            migrationBuilder.DropTable(
                name: "VehiculoGarantias");

            migrationBuilder.DropTable(
                name: "LeadsVehiculos");

            migrationBuilder.DropColumn(
                name: "EsPreEvaluacion",
                table: "SolicitudesFinanciamiento");

            migrationBuilder.DropColumn(
                name: "IngresosMensualesCliente",
                table: "SolicitudesFinanciamiento");

            migrationBuilder.DropColumn(
                name: "LugarTrabajoCliente",
                table: "SolicitudesFinanciamiento");

            migrationBuilder.DropColumn(
                name: "MontoInicial",
                table: "SolicitudesFinanciamiento");

            migrationBuilder.DropColumn(
                name: "PorcentajeInicial",
                table: "SolicitudesFinanciamiento");

            migrationBuilder.DropColumn(
                name: "PrecioVehiculo",
                table: "SolicitudesFinanciamiento");

            migrationBuilder.DropColumn(
                name: "TasaInteresMensual",
                table: "SolicitudesFinanciamiento");

            migrationBuilder.DropColumn(
                name: "PlazoMaximoMesesPorDefecto",
                table: "Financieras");

            migrationBuilder.DropColumn(
                name: "PorcentajeFinanciamientoMaximo",
                table: "Financieras");

            migrationBuilder.DropColumn(
                name: "PorcentajeInicialMinimo",
                table: "Financieras");

            migrationBuilder.DropColumn(
                name: "TasaInteresAnualPorDefecto",
                table: "Financieras");

            migrationBuilder.DropColumn(
                name: "TasaInteresMensualPorDefecto",
                table: "Financieras");

            migrationBuilder.DropColumn(
                name: "CobrarGastosLegalesPorDefecto",
                table: "ConfiguracionEmpresas");

            migrationBuilder.DropColumn(
                name: "CostoActoVentaDefecto",
                table: "ConfiguracionEmpresas");

            migrationBuilder.DropColumn(
                name: "CostoCartaRutaDefecto",
                table: "ConfiguracionEmpresas");

            migrationBuilder.DropColumn(
                name: "CostoOtrosGastosLegalesDefecto",
                table: "ConfiguracionEmpresas");

            migrationBuilder.DropColumn(
                name: "FacturarGastosLegalesPorDefecto",
                table: "ConfiguracionEmpresas");

            migrationBuilder.DropColumn(
                name: "LoginBgPath",
                table: "ConfiguracionEmpresas");

            migrationBuilder.DropColumn(
                name: "LoginSlogan",
                table: "ConfiguracionEmpresas");

            migrationBuilder.DropColumn(
                name: "PorcentajeTraspasoDGII",
                table: "ConfiguracionEmpresas");

            migrationBuilder.AlterColumn<string>(
                name: "TipoMime",
                table: "ExpedientePlantillas",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);
        }
    }
}
