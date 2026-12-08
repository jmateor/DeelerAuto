-- =========================================================================
-- MIGRACIÓN MANUAL: Creación de la tabla VehiculoCustodiaRegistros
-- Dealer Management System (DMS) - Custodia de Vehículos Reposeídos
-- =========================================================================

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'VehiculoCustodiaRegistros')
BEGIN
    CREATE TABLE [dbo].[VehiculoCustodiaRegistros] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [VehiculoId] INT NOT NULL,
        [FinancieraId] INT NOT NULL,
        [NumeroCasoExpediente] NVARCHAR(100) NULL,
        [ClienteDeudorNombre] NVARCHAR(200) NOT NULL,
        [ClienteDeudorRncCedula] NVARCHAR(30) NULL,
        [ClienteDeudorTelefono] NVARCHAR(30) NULL,
        [FechaIngreso] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        [FechaVencimientoGracia] DATETIME2 NOT NULL,
        [FechaLiberacionReal] DATETIME2 NULL,
        [EstadoCustodia] NVARCHAR(30) NOT NULL DEFAULT N'EnCustodia',
        [MotorEnciende] BIT NOT NULL DEFAULT 1,
        [CondicionMecanica] NVARCHAR(50) NOT NULL DEFAULT N'Operativo',
        [NivelCombustible] NVARCHAR(30) NOT NULL DEFAULT N'UnCuarto',
        [KilometrajeEntrada] INT NOT NULL DEFAULT 0,
        [TieneLlaveOriginal] BIT NOT NULL DEFAULT 1,
        [TieneCopiaLlave] BIT NOT NULL DEFAULT 0,
        [TieneMatriculaOriginal] BIT NOT NULL DEFAULT 0,
        [TieneMarbeteAlDia] BIT NOT NULL DEFAULT 0,
        [TieneSeguroVigente] BIT NOT NULL DEFAULT 0,
        [TarifaDiariaParqueo] DECIMAL(18,2) NOT NULL DEFAULT 0.00,
        [AlmacenId] INT NOT NULL,
        [Fila] NVARCHAR(20) NULL,
        [Posicion] NVARCHAR(20) NULL,
        [FotoExteriorFrente] NVARCHAR(500) NULL,
        [FotoExteriorTrasera] NVARCHAR(500) NULL,
        [FotoExteriorLateralIzq] NVARCHAR(500) NULL,
        [FotoExteriorLateralDer] NVARCHAR(500) NULL,
        [FotoInteriorTablero] NVARCHAR(500) NULL,
        [FotoInteriorAsientos] NVARCHAR(500) NULL,
        [FotoMotor] NVARCHAR(500) NULL,
        [FotoActaIncautacion] NVARCHAR(500) NULL,
        [ObservacionesRecepcion] NVARCHAR(2000) NULL,
        [ObservacionesLiberacion] NVARCHAR(2000) NULL,
        [UsuarioRecibioId] NVARCHAR(450) NULL,
        [UsuarioLiberoId] NVARCHAR(450) NULL,
        
        CONSTRAINT [FK_VehiculoCustodiaRegistros_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_VehiculoCustodiaRegistros_Financieras_FinancieraId] FOREIGN KEY ([FinancieraId]) REFERENCES [Financieras]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VehiculoCustodiaRegistros_Almacenes_AlmacenId] FOREIGN KEY ([AlmacenId]) REFERENCES [Almacenes]([Id]) ON DELETE NO ACTION
    );

    CREATE INDEX [IX_VehiculoCustodiaRegistros_VehiculoId] ON [dbo].[VehiculoCustodiaRegistros]([VehiculoId]);
    CREATE INDEX [IX_VehiculoCustodiaRegistros_FinancieraId] ON [dbo].[VehiculoCustodiaRegistros]([FinancieraId]);
    CREATE INDEX [IX_VehiculoCustodiaRegistros_AlmacenId] ON [dbo].[VehiculoCustodiaRegistros]([AlmacenId]);
    CREATE INDEX [IX_VehiculoCustodiaRegistros_EstadoCustodia] ON [dbo].[VehiculoCustodiaRegistros]([EstadoCustodia]);
    CREATE INDEX [IX_VehiculoCustodiaRegistros_FechaVencimientoGracia] ON [dbo].[VehiculoCustodiaRegistros]([FechaVencimientoGracia]);

    PRINT 'Tabla VehiculoCustodiaRegistros creada exitosamente con sus indices y llaves foraneas.';
END
ELSE
BEGIN
    PRINT 'La tabla VehiculoCustodiaRegistros ya existe.';
END
GO
