-- Ejecutar en master de la instancia (localdb)\MSSQLLocalDB.
-- Antes de ejecutar, respaldar FacturaproDBdealer.mdf y FacturaproDBdealer_log.ldf.
-- Adjunta los archivos existentes; no elimina ni recrea la base de datos.
USE [master];
GO
IF DB_ID(N'FacturaproDBdealer') IS NULL
BEGIN
    CREATE DATABASE [FacturaproDBdealer]
    ON (FILENAME = N'C:\Users\jreyes\FacturaproDBdealer.mdf'),
       (FILENAME = N'C:\Users\jreyes\FacturaproDBdealer_log.ldf')
    FOR ATTACH;
END;
GO
SELECT name, state_desc
FROM sys.databases
WHERE name = N'FacturaproDBdealer';
GO
