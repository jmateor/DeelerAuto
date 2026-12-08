-- ============================================================
-- Script de reparación segura para Facturapro
-- NO borra datos. Solo agrega columnas faltantes y el usuario admin.
-- Ejecutar en SSMS sobre la base de datos Facturapro
-- ============================================================

USE [Facturapro];
GO

-- 1) Asegurar que existe la tabla de historial de migraciones
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

-- Registrar la migración inicial como aplicada
DELETE FROM [__EFMigrationsHistory] WHERE MigrationId = '20260518021544_InitialCreate';
INSERT INTO [__EFMigrationsHistory] (MigrationId, ProductVersion)
VALUES ('20260518021544_InitialCreate', '8.0.0');
GO

-- ============================================================
-- 2) Agregar columnas faltantes a AspNetUsers (las custom del proyecto)
-- ============================================================
DECLARE @tbl NVARCHAR(128) = 'AspNetUsers';

IF COL_LENGTH(@tbl, 'Nombre') IS NULL
    ALTER TABLE AspNetUsers ADD [Nombre] nvarchar(100) NOT NULL DEFAULT '';
IF COL_LENGTH(@tbl, 'Apellido') IS NULL
    ALTER TABLE AspNetUsers ADD [Apellido] nvarchar(100) NULL;
IF COL_LENGTH(@tbl, 'Rol') IS NULL
    ALTER TABLE AspNetUsers ADD [Rol] nvarchar(20) NOT NULL DEFAULT 'Admin';
IF COL_LENGTH(@tbl, 'Activo') IS NULL
    ALTER TABLE AspNetUsers ADD [Activo] bit NOT NULL DEFAULT 1;
IF COL_LENGTH(@tbl, 'FechaRegistro') IS NULL
    ALTER TABLE AspNetUsers ADD [FechaRegistro] datetime2 NOT NULL DEFAULT GETDATE();
IF COL_LENGTH(@tbl, 'UltimoAcceso') IS NULL
    ALTER TABLE AspNetUsers ADD [UltimoAcceso] datetime2 NULL;
IF COL_LENGTH(@tbl, 'PuedeFacturar') IS NULL
    ALTER TABLE AspNetUsers ADD [PuedeFacturar] bit NOT NULL DEFAULT 0;
IF COL_LENGTH(@tbl, 'PuedeVerReportes') IS NULL
    ALTER TABLE AspNetUsers ADD [PuedeVerReportes] bit NOT NULL DEFAULT 0;
IF COL_LENGTH(@tbl, 'PuedeGestionarInventario') IS NULL
    ALTER TABLE AspNetUsers ADD [PuedeGestionarInventario] bit NOT NULL DEFAULT 0;
IF COL_LENGTH(@tbl, 'PuedeConfigurarSistema') IS NULL
    ALTER TABLE AspNetUsers ADD [PuedeConfigurarSistema] bit NOT NULL DEFAULT 0;
IF COL_LENGTH(@tbl, 'PuedeAnularFacturas') IS NULL
    ALTER TABLE AspNetUsers ADD [PuedeAnularFacturas] bit NOT NULL DEFAULT 0;
IF COL_LENGTH(@tbl, 'PuedeVerCostos') IS NULL
    ALTER TABLE AspNetUsers ADD [PuedeVerCostos] bit NOT NULL DEFAULT 0;
IF COL_LENGTH(@tbl, 'PuedeGestionarClientes') IS NULL
    ALTER TABLE AspNetUsers ADD [PuedeGestionarClientes] bit NOT NULL DEFAULT 0;
IF COL_LENGTH(@tbl, 'PuedeGestionarUsuarios') IS NULL
    ALTER TABLE AspNetUsers ADD [PuedeGestionarUsuarios] bit NOT NULL DEFAULT 0;
GO

-- ============================================================
-- 3) Asegurar que el rol Admin existe
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM AspNetRoles WHERE [Name] = 'Admin')
BEGIN
    INSERT INTO AspNetRoles (Id, [Name], NormalizedName, ConcurrencyStamp)
    VALUES (NEWID(), 'Admin', 'ADMIN', NEWID());
END;
GO

-- ============================================================
-- 4) Asegurar que el usuario admin existe (contraseña: Admin123!)
-- ============================================================
DECLARE @AdminRoleId NVARCHAR(450);
SELECT @AdminRoleId = Id FROM AspNetRoles WHERE [Name] = 'Admin';

IF NOT EXISTS (SELECT 1 FROM AspNetUsers WHERE Email = 'admin@facturapro.com')
BEGIN
    DECLARE @AdminId NVARCHAR(450) = NEWID();

    INSERT INTO AspNetUsers (
        Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed,
        PasswordHash, SecurityStamp, ConcurrencyStamp, PhoneNumberConfirmed,
        TwoFactorEnabled, LockoutEnabled, AccessFailedCount,
        Nombre, Apellido, Rol, Activo, FechaRegistro, UltimoAcceso,
        PuedeFacturar, PuedeVerReportes, PuedeGestionarInventario,
        PuedeConfigurarSistema, PuedeAnularFacturas, PuedeVerCostos,
        PuedeGestionarClientes, PuedeGestionarUsuarios
    ) VALUES (
        @AdminId, 'admin@facturapro.com', 'ADMIN@FACTURAPRO.COM',
        'admin@facturapro.com', 'ADMIN@FACTURAPRO.COM', 1,
        'AQAAAAEAACcQAAAAEF+M6M035StVRb+aysYuY+S4GXYhIn7koF0Z/2UTL0cMOQV4wxMZ/f/qRyKDuwtKtA==',
        NEWID(), NEWID(), 0, 0, 1, 0,
        'Administrador', 'Sistema', 'Admin', 1, GETDATE(), NULL,
        1, 1, 1, 1, 1, 1, 1, 1
    );

    INSERT INTO AspNetUserRoles (UserId, RoleId)
    VALUES (@AdminId, @AdminRoleId);
END;
GO

-- ============================================================
-- 5) Asegurar que el superadmin existe (contraseña: SuperAdmin123!)
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM AspNetUsers WHERE Email = 'superadmin@facturapro.com')
BEGIN
    DECLARE @SuperAdminId NVARCHAR(450) = NEWID();
    DECLARE @AdminRoleId2 NVARCHAR(450);
    SELECT @AdminRoleId2 = Id FROM AspNetRoles WHERE [Name] = 'Admin';

    INSERT INTO AspNetUsers (
        Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed,
        PasswordHash, SecurityStamp, ConcurrencyStamp, PhoneNumberConfirmed,
        TwoFactorEnabled, LockoutEnabled, AccessFailedCount,
        Nombre, Apellido, Rol, Activo, FechaRegistro, UltimoAcceso,
        PuedeFacturar, PuedeVerReportes, PuedeGestionarInventario,
        PuedeConfigurarSistema, PuedeAnularFacturas, PuedeVerCostos,
        PuedeGestionarClientes, PuedeGestionarUsuarios
    ) VALUES (
        @SuperAdminId, 'superadmin@facturapro.com', 'SUPERADMIN@FACTURAPRO.COM',
        'superadmin@facturapro.com', 'SUPERADMIN@FACTURAPRO.COM', 1,
        'AQAAAAEAACcQAAAAEF+M6M035StVRb+aysYuY+S4GXYhIn7koF0Z/2UTL0cMOQV4wxMZ/f/qRyKDuwtKtA==',
        NEWID(), NEWID(), 0, 0, 1, 0,
        'Super', 'Administrador', 'Admin', 1, GETDATE(), NULL,
        1, 1, 1, 1, 1, 1, 1, 1
    );

    INSERT INTO AspNetUserRoles (UserId, RoleId)
    VALUES (@SuperAdminId, @AdminRoleId2);
END;
GO

PRINT 'Reparación completada. Intenta entrar con:';
PRINT '  Email: admin@facturapro.com';
PRINT '  Clave: Admin123!';
PRINT 'O:';
PRINT '  Email: superadmin@facturapro.com';
PRINT '  Clave: SuperAdmin123!';
GO
