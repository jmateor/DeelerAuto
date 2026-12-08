-- Script para agregar columnas de Gastos Legales Vehiculares a ConfiguracionEmpresas
-- Idempotente: Verifica si la columna existe antes de agregarla

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('ConfiguracionEmpresas') AND name = 'PorcentajeTraspasoDGII')
BEGIN
    ALTER TABLE ConfiguracionEmpresas ADD PorcentajeTraspasoDGII DECIMAL(18, 2) NOT NULL DEFAULT 2.0;
    PRINT 'Columna PorcentajeTraspasoDGII agregada exitosamente';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('ConfiguracionEmpresas') AND name = 'CostoActoVentaDefecto')
BEGIN
    ALTER TABLE ConfiguracionEmpresas ADD CostoActoVentaDefecto DECIMAL(18, 2) NOT NULL DEFAULT 3500.0;
    PRINT 'Columna CostoActoVentaDefecto agregada exitosamente';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('ConfiguracionEmpresas') AND name = 'CostoCartaRutaDefecto')
BEGIN
    ALTER TABLE ConfiguracionEmpresas ADD CostoCartaRutaDefecto DECIMAL(18, 2) NOT NULL DEFAULT 1500.0;
    PRINT 'Columna CostoCartaRutaDefecto agregada exitosamente';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('ConfiguracionEmpresas') AND name = 'CostoOtrosGastosLegalesDefecto')
BEGIN
    ALTER TABLE ConfiguracionEmpresas ADD CostoOtrosGastosLegalesDefecto DECIMAL(18, 2) NOT NULL DEFAULT 0.0;
    PRINT 'Columna CostoOtrosGastosLegalesDefecto agregada exitosamente';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('ConfiguracionEmpresas') AND name = 'CobrarGastosLegalesPorDefecto')
BEGIN
    ALTER TABLE ConfiguracionEmpresas ADD CobrarGastosLegalesPorDefecto BIT NOT NULL DEFAULT 1;
    PRINT 'Columna CobrarGastosLegalesPorDefecto agregada exitosamente';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('ConfiguracionEmpresas') AND name = 'FacturarGastosLegalesPorDefecto')
BEGIN
    ALTER TABLE ConfiguracionEmpresas ADD FacturarGastosLegalesPorDefecto BIT NOT NULL DEFAULT 1;
    PRINT 'Columna FacturarGastosLegalesPorDefecto agregada exitosamente';
END

PRINT 'Actualización de esquema de ConfiguracionEmpresas completada.';
