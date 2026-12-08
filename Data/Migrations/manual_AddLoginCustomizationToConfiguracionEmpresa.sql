-- Script de migración manual para añadir personalización del Login
IF NOT EXISTS (
    SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_NAME = 'ConfiguracionEmpresas' AND COLUMN_NAME = 'LoginBgPath'
)
BEGIN
    ALTER TABLE ConfiguracionEmpresas ADD LoginBgPath NVARCHAR(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_NAME = 'ConfiguracionEmpresas' AND COLUMN_NAME = 'LoginSlogan'
)
BEGIN
    ALTER TABLE ConfiguracionEmpresas ADD LoginSlogan NVARCHAR(200) NULL;
END;
