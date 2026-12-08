-- ============================================================================
-- Migración manual: AddClienteKyc
-- Fecha: 2026-07-22
-- Propósito: Agregar 23 campos KYC a Clientes, 3 tablas nuevas (ClienteDocumentos,
--            ClienteNotas, ClienteEventos) y FK VehiculoDocumentos.ClienteId.
-- ============================================================================

-- 1. Drop índices únicos existentes en Clientes
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_Email' AND object_id = OBJECT_ID('Clientes'))
    DROP INDEX IX_Clientes_Email ON Clientes;

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_RNC' AND object_id = OBJECT_ID('Clientes'))
    DROP INDEX IX_Clientes_RNC ON Clientes;

-- 2. Clientes: 23 nuevos campos KYC
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'TipoPersona')
BEGIN
    ALTER TABLE Clientes ADD TipoPersona INT NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'Apellido')
    ALTER TABLE Clientes ADD Apellido NVARCHAR(30) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'FechaNacimiento')
    ALTER TABLE Clientes ADD FechaNacimiento DATETIME2 NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'EstadoCivil')
    ALTER TABLE Clientes ADD EstadoCivil INT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'ProfesionOficio')
    ALTER TABLE Clientes ADD ProfesionOficio NVARCHAR(60) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'Genero')
    ALTER TABLE Clientes ADD Genero INT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'Nacionalidad')
    ALTER TABLE Clientes ADD Nacionalidad NVARCHAR(20) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'RazonSocial')
    ALTER TABLE Clientes ADD RazonSocial NVARCHAR(50) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'RegistroMercantil')
    ALTER TABLE Clientes ADD RegistroMercantil NVARCHAR(30) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'NombreRepresentanteLegal')
    ALTER TABLE Clientes ADD NombreRepresentanteLegal NVARCHAR(50) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'RNCRepresentanteLegal')
    ALTER TABLE Clientes ADD RNCRepresentanteLegal NVARCHAR(11) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'TelefonoRepresentante')
    ALTER TABLE Clientes ADD TelefonoRepresentante NVARCHAR(20) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'EmailRepresentante')
    ALTER TABLE Clientes ADD EmailRepresentante NVARCHAR(150) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'NumeroLicencia')
    ALTER TABLE Clientes ADD NumeroLicencia NVARCHAR(20) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'CategoriaLicencia')
    ALTER TABLE Clientes ADD CategoriaLicencia INT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'FechaEmisionLicencia')
    ALTER TABLE Clientes ADD FechaEmisionLicencia DATETIME2 NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'FechaVencimientoLicencia')
    ALTER TABLE Clientes ADD FechaVencimientoLicencia DATETIME2 NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'RestriccionesLicencia')
    ALTER TABLE Clientes ADD RestriccionesLicencia NVARCHAR(50) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'NombreContactoEmergencia')
    ALTER TABLE Clientes ADD NombreContactoEmergencia NVARCHAR(150) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'TelefonoContactoEmergencia')
    ALTER TABLE Clientes ADD TelefonoContactoEmergencia NVARCHAR(20) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'RelacionContactoEmergencia')
    ALTER TABLE Clientes ADD RelacionContactoEmergencia NVARCHAR(50) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'ScoreCrediticio')
    ALTER TABLE Clientes ADD ScoreCrediticio INT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'PerfilRiesgo')
    ALTER TABLE Clientes ADD PerfilRiesgo INT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'NotasRiesgo')
    ALTER TABLE Clientes ADD NotasRiesgo NVARCHAR(500) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'ListaRiesgo')
    ALTER TABLE Clientes ADD ListaRiesgo BIT NOT NULL DEFAULT 0;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'UsuarioAltaId')
    ALTER TABLE Clientes ADD UsuarioAltaId NVARCHAR(450) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'FechaModificacion')
    ALTER TABLE Clientes ADD FechaModificacion DATETIME2 NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Clientes') AND name = 'UsuarioModificacionId')
    ALTER TABLE Clientes ADD UsuarioModificacionId NVARCHAR(450) NULL;

-- 3. Crear tabla ClienteDocumentos
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'ClienteDocumentos')
BEGIN
    CREATE TABLE ClienteDocumentos (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ClienteId INT NOT NULL,
        TipoDocumento INT NOT NULL,
        NombreArchivo NVARCHAR(255) NOT NULL,
        RutaArchivo NVARCHAR(500) NOT NULL,
        TipoMime NVARCHAR(100) NULL,
        TamanoBytes BIGINT NOT NULL,
        FechaEmision DATETIME2 NULL,
        FechaVencimiento DATETIME2 NULL,
        Estado INT NOT NULL,
        Notas NVARCHAR(500) NULL,
        SubidoPorId NVARCHAR(450) NULL,
        FechaSubida DATETIME2 NOT NULL,
        CONSTRAINT FK_ClienteDocumentos_Clientes_ClienteId
            FOREIGN KEY (ClienteId) REFERENCES Clientes(Id) ON DELETE CASCADE,
        CONSTRAINT FK_ClienteDocumentos_AspNetUsers_SubidoPorId
            FOREIGN KEY (SubidoPorId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL
    );

    CREATE INDEX IX_ClienteDocumentos_ClienteId_TipoDocumento ON ClienteDocumentos(ClienteId, TipoDocumento);
    CREATE INDEX IX_ClienteDocumentos_SubidoPorId ON ClienteDocumentos(SubidoPorId);
    CREATE INDEX IX_ClienteDocumentos_FechaVencimiento ON ClienteDocumentos(FechaVencimiento);
END;

-- 4. Crear tabla ClienteNotas
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'ClienteNotas')
BEGIN
    CREATE TABLE ClienteNotas (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ClienteId INT NOT NULL,
        Tipo NVARCHAR(50) NOT NULL,
        Descripcion NVARCHAR(2000) NOT NULL,
        UsuarioId NVARCHAR(450) NULL,
        Fecha DATETIME2 NOT NULL,
        CONSTRAINT FK_ClienteNotas_Clientes_ClienteId
            FOREIGN KEY (ClienteId) REFERENCES Clientes(Id) ON DELETE CASCADE,
        CONSTRAINT FK_ClienteNotas_AspNetUsers_UsuarioId
            FOREIGN KEY (UsuarioId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL
    );

    CREATE INDEX IX_ClienteNotas_ClienteId_Fecha ON ClienteNotas(ClienteId, Fecha);
    CREATE INDEX IX_ClienteNotas_UsuarioId ON ClienteNotas(UsuarioId);
END;

-- 5. Crear tabla ClienteEventos
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'ClienteEventos')
BEGIN
    CREATE TABLE ClienteEventos (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ClienteId INT NOT NULL,
        TipoEvento NVARCHAR(50) NOT NULL,
        Descripcion NVARCHAR(2000) NOT NULL,
        UsuarioId NVARCHAR(450) NULL,
        Fecha DATETIME2 NOT NULL,
        CONSTRAINT FK_ClienteEventos_Clientes_ClienteId
            FOREIGN KEY (ClienteId) REFERENCES Clientes(Id) ON DELETE CASCADE,
        CONSTRAINT FK_ClienteEventos_AspNetUsers_UsuarioId
            FOREIGN KEY (UsuarioId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL
    );

    CREATE INDEX IX_ClienteEventos_ClienteId_Fecha ON ClienteEventos(ClienteId, Fecha);
    CREATE INDEX IX_ClienteEventos_TipoEvento ON ClienteEventos(TipoEvento);
    CREATE INDEX IX_ClienteEventos_UsuarioId ON ClienteEventos(UsuarioId);
END;

-- 6. VehiculoDocumentos: agregar ClienteId + FK
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('VehiculoDocumentos') AND name = 'ClienteId')
BEGIN
    ALTER TABLE VehiculoDocumentos ADD ClienteId INT NULL;

    ALTER TABLE VehiculoDocumentos
        ADD CONSTRAINT FK_VehiculoDocumentos_Clientes_ClienteId
        FOREIGN KEY (ClienteId) REFERENCES Clientes(Id) ON DELETE SET NULL;

    CREATE INDEX IX_VehiculoDocumentos_ClienteId ON VehiculoDocumentos(ClienteId);
END;

-- 7. Índices en Clientes
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_Email' AND object_id = OBJECT_ID('Clientes'))
    CREATE INDEX IX_Clientes_Email ON Clientes(Email);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_RNC' AND object_id = OBJECT_ID('Clientes'))
    CREATE INDEX IX_Clientes_RNC ON Clientes(RNC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_TipoPersona' AND object_id = OBJECT_ID('Clientes'))
    CREATE INDEX IX_Clientes_TipoPersona ON Clientes(TipoPersona);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_FechaVencimientoLicencia' AND object_id = OBJECT_ID('Clientes'))
    CREATE INDEX IX_Clientes_FechaVencimientoLicencia ON Clientes(FechaVencimientoLicencia);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_ListaRiesgo' AND object_id = OBJECT_ID('Clientes'))
    CREATE INDEX IX_Clientes_ListaRiesgo ON Clientes(ListaRiesgo);
