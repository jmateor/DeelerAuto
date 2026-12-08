-- ====================================================================
-- MIGRACIÓN MANUAL: Tablas para Separaciones, Garantías y Metas Vendedor
-- Base de Datos: FacturaproDBdealer
-- ====================================================================

-- 1. Tabla VehiculoSeparaciones
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'VehiculoSeparaciones')
BEGIN
    CREATE TABLE [VehiculoSeparaciones] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [NumeroRecibo] NVARCHAR(50) NOT NULL,
        [VehiculoId] INT NOT NULL,
        [ClienteId] INT NOT NULL,
        [UsuarioId] NVARCHAR(450) NOT NULL,
        [MontoAbono] DECIMAL(18,2) NOT NULL,
        [PrecioTotalPactado] DECIMAL(18,2) NOT NULL,
        [MetodoPago] NVARCHAR(50) NOT NULL DEFAULT 'Efectivo',
        [ReferenciaPago] NVARCHAR(100) NULL,
        [FechaSeparacion] DATETIME2 NOT NULL DEFAULT GETDATE(),
        [FechaLimite] DATETIME2 NOT NULL,
        [Estado] NVARCHAR(30) NOT NULL DEFAULT 'Activa',
        [FacturaVentaId] INT NULL,
        [Notas] NVARCHAR(1000) NULL,
        [FechaResolucion] DATETIME2 NULL,
        CONSTRAINT [FK_VehiculoSeparaciones_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VehiculoSeparaciones_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VehiculoSeparaciones_AspNetUsers_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [AspNetUsers]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VehiculoSeparaciones_Facturas_FacturaVentaId] FOREIGN KEY ([FacturaVentaId]) REFERENCES [Facturas]([Id]) ON DELETE NO ACTION
    );

    CREATE INDEX [IX_VehiculoSeparaciones_VehiculoId] ON [VehiculoSeparaciones]([VehiculoId]);
    CREATE INDEX [IX_VehiculoSeparaciones_ClienteId] ON [VehiculoSeparaciones]([ClienteId]);
    CREATE INDEX [IX_VehiculoSeparaciones_Estado] ON [VehiculoSeparaciones]([Estado]);
END
GO

-- 2. Tabla VehiculoGarantias
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'VehiculoGarantias')
BEGIN
    CREATE TABLE [VehiculoGarantias] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [NumeroCertificado] NVARCHAR(50) NOT NULL,
        [VehiculoId] INT NOT NULL,
        [ClienteId] INT NOT NULL,
        [FacturaVentaId] INT NULL,
        [TipoCobertura] NVARCHAR(100) NOT NULL DEFAULT 'Motor & Transmisión',
        [MesesGarantia] INT NOT NULL DEFAULT 3,
        [KilometrajeLimite] INT NOT NULL DEFAULT 5000,
        [KilometrajeInicial] INT NOT NULL DEFAULT 0,
        [FechaInicio] DATETIME2 NOT NULL DEFAULT GETDATE(),
        [FechaVencimiento] DATETIME2 NOT NULL,
        [Estado] NVARCHAR(30) NOT NULL DEFAULT 'Vigente',
        [ClausulasEspeciales] NVARCHAR(2000) NULL,
        [UsuarioEmisorId] NVARCHAR(450) NOT NULL,
        CONSTRAINT [FK_VehiculoGarantias_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VehiculoGarantias_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VehiculoGarantias_Facturas_FacturaVentaId] FOREIGN KEY ([FacturaVentaId]) REFERENCES [Facturas]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VehiculoGarantias_AspNetUsers_UsuarioEmisorId] FOREIGN KEY ([UsuarioEmisorId]) REFERENCES [AspNetUsers]([Id]) ON DELETE NO ACTION
    );

    CREATE INDEX [IX_VehiculoGarantias_VehiculoId] ON [VehiculoGarantias]([VehiculoId]);
    CREATE INDEX [IX_VehiculoGarantias_ClienteId] ON [VehiculoGarantias]([ClienteId]);
    CREATE INDEX [IX_VehiculoGarantias_Estado] ON [VehiculoGarantias]([Estado]);
END
GO

-- 3. Tabla VehiculoGarantiaReclamos
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'VehiculoGarantiaReclamos')
BEGIN
    CREATE TABLE [VehiculoGarantiaReclamos] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [VehiculoGarantiaId] INT NOT NULL,
        [NumeroOrden] NVARCHAR(50) NOT NULL,
        [FechaReclamo] DATETIME2 NOT NULL DEFAULT GETDATE(),
        [KilometrajeActual] INT NOT NULL DEFAULT 0,
        [FallaReportada] NVARCHAR(1000) NOT NULL,
        [DiagnosticoTecnico] NVARCHAR(1000) NULL,
        [TallerAsignado] NVARCHAR(150) NULL,
        [CostoReparacion] DECIMAL(18,2) NOT NULL DEFAULT 0,
        [ImputacionGasto] NVARCHAR(50) NOT NULL DEFAULT 'GastoDealer',
        [Estado] NVARCHAR(30) NOT NULL DEFAULT 'Abierto',
        [SolucionAplicada] NVARCHAR(1000) NULL,
        [FechaResolucion] DATETIME2 NULL,
        [UsuarioRegistroId] NVARCHAR(450) NOT NULL,
        CONSTRAINT [FK_VehiculoGarantiaReclamos_VehiculoGarantias_VehiculoGarantiaId] FOREIGN KEY ([VehiculoGarantiaId]) REFERENCES [VehiculoGarantias]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_VehiculoGarantiaReclamos_AspNetUsers_UsuarioRegistroId] FOREIGN KEY ([UsuarioRegistroId]) REFERENCES [AspNetUsers]([Id]) ON DELETE NO ACTION
    );

    CREATE INDEX [IX_VehiculoGarantiaReclamos_VehiculoGarantiaId] ON [VehiculoGarantiaReclamos]([VehiculoGarantiaId]);
    CREATE INDEX [IX_VehiculoGarantiaReclamos_Estado] ON [VehiculoGarantiaReclamos]([Estado]);
END
GO

-- 4. Tabla VendedorMetas
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'VendedorMetas')
BEGIN
    CREATE TABLE [VendedorMetas] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UsuarioId] NVARCHAR(450) NOT NULL,
        [Mes] INT NOT NULL,
        [Anio] INT NOT NULL,
        [MetaUnidades] INT NOT NULL DEFAULT 5,
        [MetaMontoFacturado] DECIMAL(18,2) NOT NULL DEFAULT 5000000.00,
        [BonoCumplimiento] DECIMAL(18,2) NOT NULL DEFAULT 25000.00,
        [FechaAsignacion] DATETIME2 NOT NULL DEFAULT GETDATE(),
        [Notas] NVARCHAR(500) NULL,
        CONSTRAINT [FK_VendedorMetas_AspNetUsers_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [AspNetUsers]([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_VendedorMetas_UsuarioId_Mes_Anio] ON [VendedorMetas]([UsuarioId], [Mes], [Anio]);
END
GO
