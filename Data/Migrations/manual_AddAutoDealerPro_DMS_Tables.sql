-- ============================================================================
-- AutoDealer Pro - Script de creación de tablas del Sistema DMS (Fases 1 a 6)
-- Base de Datos: FacturaproDBdealer / MSSQLLocalDB
-- ============================================================================

-- 1. Tabla VehiculoGastos (Landed Cost & Reacondicionamiento)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'VehiculoGastos')
BEGIN
    CREATE TABLE [VehiculoGastos] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [VehiculoId] INT NOT NULL,
        [TipoGasto] NVARCHAR(50) NOT NULL,
        [Concepto] NVARCHAR(200) NOT NULL,
        [Monto] DECIMAL(18,2) NOT NULL,
        [Moneda] NVARCHAR(10) NOT NULL DEFAULT 'DOP',
        [TasaCambio] DECIMAL(18,4) NOT NULL DEFAULT 1.0,
        [MontoDOP] DECIMAL(18,2) NOT NULL DEFAULT 0.0,
        [EsCapitalizableAlCosto] BIT NOT NULL DEFAULT 1,
        [ProveedorId] INT NULL,
        [TallerOTercero] NVARCHAR(150) NULL,
        [NumeroFacturaNCF] NVARCHAR(50) NULL,
        [FechaGasto] DATETIME2 NOT NULL DEFAULT GETDATE(),
        [ComprobanteUrl] NVARCHAR(500) NULL,
        [Notas] NVARCHAR(1000) NULL,
        [UsuarioRegistroId] NVARCHAR(450) NULL,
        [FechaRegistro] DATETIME2 NOT NULL DEFAULT GETDATE(),
        CONSTRAINT [FK_VehiculoGastos_Vehiculos] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_VehiculoGastos_Proveedores] FOREIGN KEY ([ProveedorId]) REFERENCES [Proveedores]([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_VehiculoGastos_AspNetUsers] FOREIGN KEY ([UsuarioRegistroId]) REFERENCES [AspNetUsers]([Id]) ON DELETE SET NULL
    );
    CREATE INDEX [IX_VehiculoGastos_VehiculoId] ON [VehiculoGastos]([VehiculoId]);
    CREATE INDEX [IX_VehiculoGastos_TipoGasto] ON [VehiculoGastos]([TipoGasto]);
    CREATE INDEX [IX_VehiculoGastos_FechaGasto] ON [VehiculoGastos]([FechaGasto]);
    PRINT 'Tabla VehiculoGastos creada exitosamente.';
END
GO

-- 2. Tabla VehiculoGestoriaTramites (Gestoría DGII 2% y Traspasos)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'VehiculoGestoriaTramites')
BEGIN
    CREATE TABLE [VehiculoGestoriaTramites] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [VehiculoId] INT NOT NULL,
        [ClienteId] INT NULL,
        [TipoTramite] NVARCHAR(50) NOT NULL,
        [EstadoTramite] NVARCHAR(30) NOT NULL,
        [NumeroReciboDGII] NVARCHAR(50) NULL,
        [MontoImpuestoDGII] DECIMAL(18,2) NOT NULL DEFAULT 0.0,
        [HonorariosGestoria] DECIMAL(18,2) NOT NULL DEFAULT 0.0,
        [FechaInicio] DATETIME2 NOT NULL DEFAULT GETDATE(),
        [FechaEstimadaEntrega] DATETIME2 NULL,
        [FechaFinalizacion] DATETIME2 NULL,
        [GestorResponsable] NVARCHAR(100) NULL,
        [AgenciaDGII] NVARCHAR(100) NULL DEFAULT 'DGII Local',
        [MatriculaNuevaUrl] NVARCHAR(500) NULL,
        [Notas] NVARCHAR(1000) NULL,
        [FechaRegistro] DATETIME2 NOT NULL DEFAULT GETDATE(),
        [UsuarioRegistroId] NVARCHAR(450) NULL,
        CONSTRAINT [FK_VehiculoGestoriaTramites_Vehiculos] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_VehiculoGestoriaTramites_Clientes] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes]([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_VehiculoGestoriaTramites_AspNetUsers] FOREIGN KEY ([UsuarioRegistroId]) REFERENCES [AspNetUsers]([Id]) ON DELETE SET NULL
    );
    CREATE INDEX [IX_VehiculoGestoriaTramites_VehiculoId] ON [VehiculoGestoriaTramites]([VehiculoId]);
    CREATE INDEX [IX_VehiculoGestoriaTramites_TipoTramite] ON [VehiculoGestoriaTramites]([TipoTramite]);
    CREATE INDEX [IX_VehiculoGestoriaTramites_EstadoTramite] ON [VehiculoGestoriaTramites]([EstadoTramite]);
    CREATE INDEX [IX_VehiculoGestoriaTramites_FechaInicio] ON [VehiculoGestoriaTramites]([FechaInicio]);
    PRINT 'Tabla VehiculoGestoriaTramites creada exitosamente.';
END
GO

-- 3. Tabla LeadsVehiculos (CRM Pipeline Automotriz)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'LeadsVehiculos')
BEGIN
    CREATE TABLE [LeadsVehiculos] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Nombre] NVARCHAR(100) NOT NULL,
        [Apellido] NVARCHAR(100) NULL,
        [Telefono] NVARCHAR(50) NOT NULL,
        [Email] NVARCHAR(150) NULL,
        [RncCedula] NVARCHAR(20) NULL,
        [CanalOrigen] NVARCHAR(50) NOT NULL,
        [EtapaPipeline] NVARCHAR(30) NOT NULL,
        [VehiculoInteresId] INT NULL,
        [MarcaInteres] NVARCHAR(100) NULL,
        [ModeloInteres] NVARCHAR(100) NULL,
        [PresupuestoMaximo] DECIMAL(18,2) NULL,
        [VendedorAsignadoId] NVARCHAR(450) NULL,
        [MotivoPerdida] NVARCHAR(500) NULL,
        [Notas] NVARCHAR(1000) NULL,
        [FechaCreacion] DATETIME2 NOT NULL DEFAULT GETDATE(),
        [FechaUltimoContacto] DATETIME2 NULL,
        [ProximaAccionFecha] DATETIME2 NULL,
        [ProximaAccionDetalle] NVARCHAR(250) NULL,
        [ClienteConvertidoId] INT NULL,
        [Activo] BIT NOT NULL DEFAULT 1,
        CONSTRAINT [FK_LeadsVehiculos_Vehiculos] FOREIGN KEY ([VehiculoInteresId]) REFERENCES [Vehiculos]([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_LeadsVehiculos_AspNetUsers] FOREIGN KEY ([VendedorAsignadoId]) REFERENCES [AspNetUsers]([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_LeadsVehiculos_Clientes] FOREIGN KEY ([ClienteConvertidoId]) REFERENCES [Clientes]([Id]) ON DELETE SET NULL
    );
    CREATE INDEX [IX_LeadsVehiculos_EtapaPipeline] ON [LeadsVehiculos]([EtapaPipeline]);
    CREATE INDEX [IX_LeadsVehiculos_CanalOrigen] ON [LeadsVehiculos]([CanalOrigen]);
    CREATE INDEX [IX_LeadsVehiculos_FechaCreacion] ON [LeadsVehiculos]([FechaCreacion]);
    CREATE INDEX [IX_LeadsVehiculos_VendedorAsignadoId] ON [LeadsVehiculos]([VendedorAsignadoId]);
    PRINT 'Tabla LeadsVehiculos creada exitosamente.';
END
GO

-- 4. Tabla VehiculoTestDrives (Pruebas de Manejo)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'VehiculoTestDrives')
BEGIN
    CREATE TABLE [VehiculoTestDrives] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [VehiculoId] INT NOT NULL,
        [LeadId] INT NULL,
        [ClienteId] INT NULL,
        [NombreConductor] NVARCHAR(150) NOT NULL,
        [NumeroLicencia] NVARCHAR(30) NOT NULL,
        [VencimientoLicencia] DATETIME2 NULL,
        [FotoLicenciaUrl] NVARCHAR(500) NULL,
        [FechaHoraInicio] DATETIME2 NOT NULL DEFAULT GETDATE(),
        [FechaHoraFin] DATETIME2 NULL,
        [KilometrajeInicial] INT NOT NULL DEFAULT 0,
        [KilometrajeFinal] INT NULL,
        [NivelCombustibleInicial] NVARCHAR(20) NOT NULL DEFAULT '1/2',
        [VendedorAcompananteId] NVARCHAR(450) NULL,
        [Estado] NVARCHAR(30) NOT NULL DEFAULT 'Programado',
        [CalificacionInteres] INT NOT NULL DEFAULT 5,
        [Observaciones] NVARCHAR(1000) NULL,
        [CartaResponsabilidadFirmadaUrl] NVARCHAR(500) NULL,
        [FechaRegistro] DATETIME2 NOT NULL DEFAULT GETDATE(),
        CONSTRAINT [FK_VehiculoTestDrives_Vehiculos] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_VehiculoTestDrives_Leads] FOREIGN KEY ([LeadId]) REFERENCES [LeadsVehiculos]([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_VehiculoTestDrives_Clientes] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes]([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_VehiculoTestDrives_AspNetUsers] FOREIGN KEY ([VendedorAcompananteId]) REFERENCES [AspNetUsers]([Id]) ON DELETE SET NULL
    );
    CREATE INDEX [IX_VehiculoTestDrives_VehiculoId] ON [VehiculoTestDrives]([VehiculoId]);
    CREATE INDEX [IX_VehiculoTestDrives_Estado] ON [VehiculoTestDrives]([Estado]);
    CREATE INDEX [IX_VehiculoTestDrives_FechaHoraInicio] ON [VehiculoTestDrives]([FechaHoraInicio]);
    PRINT 'Tabla VehiculoTestDrives creada exitosamente.';
END
GO

-- 5. Tabla VehiculoInspecciones (Inspección y Peritaje SVG)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'VehiculoInspecciones')
BEGIN
    CREATE TABLE [VehiculoInspecciones] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [VehiculoId] INT NOT NULL,
        [TipoInspeccion] NVARCHAR(50) NOT NULL,
        [FechaInspeccion] DATETIME2 NOT NULL DEFAULT GETDATE(),
        [Kilometraje] INT NOT NULL DEFAULT 0,
        [NivelCombustible] NVARCHAR(20) NOT NULL DEFAULT '1/2',
        [BateriaEstado] NVARCHAR(30) NOT NULL DEFAULT 'Buena',
        [NeumaticosEstado] NVARCHAR(30) NOT NULL DEFAULT 'Bueno',
        [TieneGatoYHerramientas] BIT NOT NULL DEFAULT 1,
        [TieneGomaRepuesto] BIT NOT NULL DEFAULT 1,
        [TieneBotiquinYTriangulo] BIT NOT NULL DEFAULT 1,
        [TieneManualesYDosLlaves] BIT NOT NULL DEFAULT 1,
        [TieneAlfombrasOriginales] BIT NOT NULL DEFAULT 1,
        [TieneTuercaSeguridad] BIT NOT NULL DEFAULT 0,
        [PuntuacionGeneral] INT NOT NULL DEFAULT 90,
        [ResultadoAprobacion] NVARCHAR(30) NOT NULL DEFAULT 'Aprobado',
        [DiagramaDanosJson] NVARCHAR(MAX) NULL,
        [ChecklistJson] NVARCHAR(MAX) NULL,
        [FirmaInspectorUrl] NVARCHAR(500) NULL,
        [FirmaClienteUrl] NVARCHAR(500) NULL,
        [ObservacionesGenerales] NVARCHAR(1000) NULL,
        [InspectorUsuarioId] NVARCHAR(450) NULL,
        [FechaRegistro] DATETIME2 NOT NULL DEFAULT GETDATE(),
        CONSTRAINT [FK_VehiculoInspecciones_Vehiculos] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_VehiculoInspecciones_AspNetUsers] FOREIGN KEY ([InspectorUsuarioId]) REFERENCES [AspNetUsers]([Id]) ON DELETE SET NULL
    );
    CREATE INDEX [IX_VehiculoInspecciones_VehiculoId] ON [VehiculoInspecciones]([VehiculoId]);
    CREATE INDEX [IX_VehiculoInspecciones_TipoInspeccion] ON [VehiculoInspecciones]([TipoInspeccion]);
    CREATE INDEX [IX_VehiculoInspecciones_FechaInspeccion] ON [VehiculoInspecciones]([FechaInspeccion]);
    CREATE INDEX [IX_VehiculoInspecciones_ResultadoAprobacion] ON [VehiculoInspecciones]([ResultadoAprobacion]);
    PRINT 'Tabla VehiculoInspecciones creada exitosamente.';
END
GO

-- 6. Tabla VehiculoSindicaciones (Multicanal)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'VehiculoSindicaciones')
BEGIN
    CREATE TABLE [VehiculoSindicaciones] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [VehiculoId] INT NOT NULL,
        [Portal] NVARCHAR(50) NOT NULL,
        [EstadoPublicacion] NVARCHAR(30) NOT NULL DEFAULT 'Sincronizado',
        [UrlPublicacionExterna] NVARCHAR(500) NULL,
        [IdPublicacionExterna] NVARCHAR(100) NULL,
        [FechaUltimaSincronizacion] DATETIME2 NULL,
        [MensajeRespuestaApi] NVARCHAR(500) NULL,
        [PrecioPublicado] DECIMAL(18,2) NOT NULL DEFAULT 0.0,
        [Moneda] NVARCHAR(10) NOT NULL DEFAULT 'USD',
        [HabilitarAutoSync] BIT NOT NULL DEFAULT 1,
        [FechaCreacion] DATETIME2 NOT NULL DEFAULT GETDATE(),
        CONSTRAINT [FK_VehiculoSindicaciones_Vehiculos] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos]([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [IX_VehiculoSindicaciones_Vehiculo_Portal] ON [VehiculoSindicaciones]([VehiculoId], [Portal]);
    CREATE INDEX [IX_VehiculoSindicaciones_Portal] ON [VehiculoSindicaciones]([Portal]);
    CREATE INDEX [IX_VehiculoSindicaciones_EstadoPublicacion] ON [VehiculoSindicaciones]([EstadoPublicacion]);
    PRINT 'Tabla VehiculoSindicaciones creada exitosamente.';
END
GO

-- 7. Tabla WhatsAppPlantillas
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'WhatsAppPlantillas')
BEGIN
    CREATE TABLE [WhatsAppPlantillas] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Codigo] NVARCHAR(50) NOT NULL,
        [Nombre] NVARCHAR(100) NOT NULL,
        [Categoria] NVARCHAR(50) NOT NULL DEFAULT 'CRM',
        [ContenidoMensaje] NVARCHAR(MAX) NOT NULL,
        [VariablesDisponibles] NVARCHAR(200) NOT NULL,
        [Activo] BIT NOT NULL DEFAULT 1
    );
    CREATE UNIQUE INDEX [IX_WhatsAppPlantillas_Codigo] ON [WhatsAppPlantillas]([Codigo]);
    PRINT 'Tabla WhatsAppPlantillas creada exitosamente.';
END
GO
