-- ============================================================================
-- AutoDealer Pro - Actualización de Columnas para Módulo de Pre-Evaluación y Financieras
-- Base de Datos: FacturaproDBdealer / MSSQLLocalDB
-- ============================================================================

-- 1. Agregar columnas a Financieras
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Financieras' AND COLUMN_NAME = 'TasaInteresMensualPorDefecto')
BEGIN
    ALTER TABLE [Financieras] ADD [TasaInteresMensualPorDefecto] DECIMAL(18,2) NOT NULL CONSTRAINT DF_Financieras_TasaMensual DEFAULT 1.30;
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Financieras' AND COLUMN_NAME = 'TasaInteresAnualPorDefecto')
BEGIN
    ALTER TABLE [Financieras] ADD [TasaInteresAnualPorDefecto] DECIMAL(18,2) NOT NULL CONSTRAINT DF_Financieras_TasaAnual DEFAULT 15.60;
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Financieras' AND COLUMN_NAME = 'PlazoMaximoMesesPorDefecto')
BEGIN
    ALTER TABLE [Financieras] ADD [PlazoMaximoMesesPorDefecto] INT NOT NULL CONSTRAINT DF_Financieras_PlazoMax DEFAULT 60;
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Financieras' AND COLUMN_NAME = 'PorcentajeFinanciamientoMaximo')
BEGIN
    ALTER TABLE [Financieras] ADD [PorcentajeFinanciamientoMaximo] DECIMAL(18,2) NOT NULL CONSTRAINT DF_Financieras_PctFinanciamiento DEFAULT 85.0;
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Financieras' AND COLUMN_NAME = 'PorcentajeInicialMinimo')
BEGIN
    ALTER TABLE [Financieras] ADD [PorcentajeInicialMinimo] DECIMAL(18,2) NOT NULL CONSTRAINT DF_Financieras_PctInicialMin DEFAULT 15.0;
END
GO

-- 2. Agregar columnas a SolicitudesFinanciamiento
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SolicitudesFinanciamiento' AND COLUMN_NAME = 'PrecioVehiculo')
BEGIN
    ALTER TABLE [SolicitudesFinanciamiento] ADD [PrecioVehiculo] DECIMAL(18,2) NULL;
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SolicitudesFinanciamiento' AND COLUMN_NAME = 'MontoInicial')
BEGIN
    ALTER TABLE [SolicitudesFinanciamiento] ADD [MontoInicial] DECIMAL(18,2) NULL;
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SolicitudesFinanciamiento' AND COLUMN_NAME = 'PorcentajeInicial')
BEGIN
    ALTER TABLE [SolicitudesFinanciamiento] ADD [PorcentajeInicial] DECIMAL(8,2) NULL;
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SolicitudesFinanciamiento' AND COLUMN_NAME = 'TasaInteresMensual')
BEGIN
    ALTER TABLE [SolicitudesFinanciamiento] ADD [TasaInteresMensual] DECIMAL(8,4) NULL;
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SolicitudesFinanciamiento' AND COLUMN_NAME = 'IngresosMensualesCliente')
BEGIN
    ALTER TABLE [SolicitudesFinanciamiento] ADD [IngresosMensualesCliente] DECIMAL(18,2) NULL;
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SolicitudesFinanciamiento' AND COLUMN_NAME = 'LugarTrabajoCliente')
BEGIN
    ALTER TABLE [SolicitudesFinanciamiento] ADD [LugarTrabajoCliente] NVARCHAR(200) NULL;
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SolicitudesFinanciamiento' AND COLUMN_NAME = 'EsPreEvaluacion')
BEGIN
    ALTER TABLE [SolicitudesFinanciamiento] ADD [EsPreEvaluacion] BIT NOT NULL CONSTRAINT DF_Solicitudes_EsPreEval DEFAULT 0;
END
GO

-- 3. Sembrar financieras dominicanas por defecto si la tabla está vacía
IF NOT EXISTS (SELECT 1 FROM [Financieras])
BEGIN
    INSERT INTO [Financieras] ([Nombre], [RNC], [Telefono], [Email], [Contacto], [TasaInteresMensualPorDefecto], [TasaInteresAnualPorDefecto], [PlazoMaximoMesesPorDefecto], [PorcentajeFinanciamientoMaximo], [PorcentajeInicialMinimo], [Activo], [FechaAlta])
    VALUES 
    (N'Banco Popular Dominicano (AutoCrédito)', N'101010101', N'809-544-5555', N'autocredito@bpd.com.do', N'Oficial de Negocios Vehicular', 1.25, 15.00, 72, 85.00, 15.00, 1, GETDATE()),
    (N'Banco BHD (AutoCrédito BHD)', N'101020202', N'809-243-3232', N'vehiculos@bhd.com.do', N'Ejecutivo Financiero', 1.30, 15.60, 60, 80.00, 20.00, 1, GETDATE()),
    (N'Banco Reservas (AutoPréstamo Banreservas)', N'101030303', N'809-960-2121', N'autoprestamos@banreservas.com', N'Oficial de Crédito', 1.15, 13.80, 72, 85.00, 15.00, 1, GETDATE()),
    (N'Scotiabank República Dominicana', N'101040404', N'809-567-7268', N'vehicular@scotiabank.com.do', N'Gestor de Crédito', 1.35, 16.20, 60, 80.00, 20.00, 1, GETDATE()),
    (N'Financiera CreceAuto (Crédito Propio Dealer)', N'131050505', N'809-555-0199', N'credito@autodealerpro.com', N'Gerente de Financiamiento Interno', 1.50, 18.00, 48, 75.00, 25.00, 1, GETDATE());
END
GO
