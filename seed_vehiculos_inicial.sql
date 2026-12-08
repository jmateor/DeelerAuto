-- =============================================================================
-- AutoDealer Pro - Script de Inicialización (Seed) del Módulo de Vehículos
-- Fecha: 2026-07-21
-- Descripción: Carga datos iniciales de catálogos de vehículos:
--   * 15 marcas comunes
--   * ~30 modelos base
--   * 10 colores
--   * 7 categorías de tipo de vehículo
--   * Asigna permisos de vehículos a usuarios Admin/Gerente existentes
-- =============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

BEGIN TRANSACTION;

BEGIN TRY

-- =============================================================================
-- 1. CATEGORÍAS DE TIPO DE VEHÍCULO
--    (Reutiliza la tabla Categorias existente)
-- =============================================================================
IF NOT EXISTS (SELECT 1 FROM Categorias WHERE Nombre = 'Sedán')
    INSERT INTO Categorias (Nombre, Descripcion, Activo, FechaCreacion) VALUES (N'Sedán', N'Automóvil de turismo de 4-5 puertas con 3 volúmenes', 1, GETDATE());

IF NOT EXISTS (SELECT 1 FROM Categorias WHERE Nombre = 'SUV')
    INSERT INTO Categorias (Nombre, Descripcion, Activo, FechaCreacion) VALUES (N'SUV', N'Sport Utility Vehicle — vehículo utilitario deportivo', 1, GETDATE());

IF NOT EXISTS (SELECT 1 FROM Categorias WHERE Nombre = 'Pickup')
    INSERT INTO Categorias (Nombre, Descripcion, Activo, FechaCreacion) VALUES (N'Pickup', N'Camioneta de carga con plataforma trasera', 1, GETDATE());

IF NOT EXISTS (SELECT 1 FROM Categorias WHERE Nombre = 'Camioneta')
    INSERT INTO Categorias (Nombre, Descripcion, Activo, FechaCreacion) VALUES (N'Camioneta', N'Camioneta SUV o van familiar', 1, GETDATE());

IF NOT EXISTS (SELECT 1 FROM Categorias WHERE Nombre = 'Moto')
    INSERT INTO Categorias (Nombre, Descripcion, Activo, FechaCreacion) VALUES (N'Moto', N'Motocicleta de dos ruedas', 1, GETDATE());

IF NOT EXISTS (SELECT 1 FROM Categorias WHERE Nombre = 'Cuatrimoto')
    INSERT INTO Categorias (Nombre, Descripcion, Activo, FechaCreacion) VALUES (N'Cuatrimoto', N'Vehículo todoterreno de 4 ruedas', 1, GETDATE());

IF NOT EXISTS (SELECT 1 FROM Categorias WHERE Nombre = 'Maquinaria')
    INSERT INTO Categorias (Nombre, Descripcion, Activo, FechaCreacion) VALUES (N'Maquinaria', N'Maquinaria pesada, agrícola o industrial', 1, GETDATE());

-- =============================================================================
-- 2. MARCAS (15 principales)
-- =============================================================================
DECLARE @Marcas TABLE (Nombre NVARCHAR(100), Pais NVARCHAR(80));
INSERT INTO @Marcas VALUES
    (N'Toyota',         N'Japón'),
    (N'Honda',          N'Japón'),
    (N'Nissan',         N'Japón'),
    (N'Hyundai',        N'Corea del Sur'),
    (N'Kia',            N'Corea del Sur'),
    (N'Ford',           N'Estados Unidos'),
    (N'Chevrolet',      N'Estados Unidos'),
    (N'Dodge',          N'Estados Unidos'),
    (N'Jeep',           N'Estados Unidos'),
    (N'BMW',            N'Alemania'),
    (N'Mercedes-Benz',  N'Alemania'),
    (N'Audi',           N'Alemania'),
    (N'Volkswagen',     N'Alemania'),
    (N'Mazda',          N'Japón'),
    (N'Mitsubishi',     N'Japón');

DECLARE @MarcaId INT;
DECLARE marca_cursor CURSOR FOR SELECT Nombre, Pais FROM @Marcas;
DECLARE @MarcaNombre NVARCHAR(100), @MarcaPais NVARCHAR(80);

OPEN marca_cursor;
FETCH NEXT FROM marca_cursor INTO @MarcaNombre, @MarcaPais;

WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM Marcas WHERE Nombre = @MarcaNombre)
    BEGIN
        INSERT INTO Marcas (Nombre, PaisOrigen, Activo, FechaCreacion)
        VALUES (@MarcaNombre, @MarcaPais, 1, GETDATE());
    END
    FETCH NEXT FROM marca_cursor INTO @MarcaNombre, @MarcaPais;
END
CLOSE marca_cursor;
DEALLOCATE marca_cursor;

-- =============================================================================
-- 3. MODELOS (30 base - 2 por marca principal)
-- =============================================================================
DECLARE @Modelos TABLE (MarcaNombre NVARCHAR(100), ModeloNombre NVARCHAR(100), TipoVehiculo NVARCHAR(50));
INSERT INTO @Modelos VALUES
    (N'Toyota',         N'Corolla',          N'Sedán'),
    (N'Toyota',         N'RAV4',             N'SUV'),
    (N'Honda',          N'Civic',            N'Sedán'),
    (N'Honda',          N'CR-V',             N'SUV'),
    (N'Nissan',         N'Sentra',           N'Sedán'),
    (N'Nissan',         N'Frontier',         N'Pickup'),
    (N'Hyundai',        N'Accent',           N'Sedán'),
    (N'Hyundai',        N'Tucson',           N'SUV'),
    (N'Kia',            N'Rio',              N'Sedán'),
    (N'Kia',            N'Sportage',         N'SUV'),
    (N'Ford',           N'Escape',           N'SUV'),
    (N'Ford',          N'Ranger',           N'Pickup'),
    (N'Chevrolet',      N'Onix',             N'Sedán'),
    (N'Chevrolet',      N'Trailblazer',      N'SUV'),
    (N'Dodge',          N'Journey',          N'SUV'),
    (N'Dodge',          N'Ram 1500',         N'Pickup'),
    (N'Jeep',           N'Wrangler',         N'SUV'),
    (N'Jeep',           N'Grand Cherokee',   N'SUV'),
    (N'BMW',            N'Serie 3',          N'Sedán'),
    (N'BMW',            N'X5',               N'SUV'),
    (N'Mercedes-Benz',  N'Clase C',          N'Sedán'),
    (N'Mercedes-Benz',  N'GLE',              N'SUV'),
    (N'Audi',           N'A4',               N'Sedán'),
    (N'Audi',           N'Q5',               N'SUV'),
    (N'Volkswagen',     N'Jetta',            N'Sedán'),
    (N'Volkswagen',     N'Tiguan',           N'SUV'),
    (N'Mazda',          N'Mazda 3',          N'Sedán'),
    (N'Mazda',          N'CX-5',             N'SUV'),
    (N'Mitsubishi',     N'Lancer',           N'Sedán'),
    (N'Mitsubishi',     N'Outlander',        N'SUV');

DECLARE @ModeloMarca NVARCHAR(100), @ModeloNombre NVARCHAR(100), @TipoNombre NVARCHAR(50);
DECLARE @MarcaIdLocal INT, @CatId INT;

DECLARE modelo_cursor CURSOR FOR SELECT MarcaNombre, ModeloNombre, TipoVehiculo FROM @Modelos;
OPEN modelo_cursor;
FETCH NEXT FROM modelo_cursor INTO @ModeloMarca, @ModeloNombre, @TipoNombre;

WHILE @@FETCH_STATUS = 0
BEGIN
    SELECT @MarcaIdLocal = Id FROM Marcas WHERE Nombre = @ModeloMarca;
    SELECT @CatId = Id FROM Categorias WHERE Nombre = @TipoNombre;

    IF @MarcaIdLocal IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM Modelos WHERE MarcaId = @MarcaIdLocal AND Nombre = @ModeloNombre)
    BEGIN
        INSERT INTO Modelos (Nombre, MarcaId, CategoriaVehiculoId, Activo, FechaCreacion)
        VALUES (@ModeloNombre, @MarcaIdLocal, @CatId, 1, GETDATE());
    END
    FETCH NEXT FROM modelo_cursor INTO @ModeloMarca, @ModeloNombre, @TipoNombre;
END
CLOSE modelo_cursor;
DEALLOCATE modelo_cursor;

-- =============================================================================
-- 4. COLORES (10 base)
-- =============================================================================
DECLARE @Colores TABLE (Nombre NVARCHAR(50), CodigoHex NVARCHAR(7));
INSERT INTO @Colores VALUES
    (N'Blanco',          N'#FFFFFF'),
    (N'Negro',           N'#000000'),
    (N'Gris Plata',      N'#C0C0C0'),
    (N'Gris Oscuro',     N'#404040'),
    (N'Rojo Carmesí',     N'#C8102E'),
    (N'Azul Marino',     N'#0A1F44'),
    (N'Plata',           N'#D3D3D3'),
    (N'Beige',           N'#D2B48C'),
    (N'Verde Esmeralda', N'#046A38'),
    (N'Amarillo',        N'#FFD700');

DECLARE @ColorNombre NVARCHAR(50), @ColorHex NVARCHAR(7);
DECLARE color_cursor CURSOR FOR SELECT Nombre, CodigoHex FROM @Colores;
OPEN color_cursor;
FETCH NEXT FROM color_cursor INTO @ColorNombre, @ColorHex;

WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM Colores WHERE Nombre = @ColorNombre)
    BEGIN
        INSERT INTO Colores (Nombre, CodigoHex, Activo) VALUES (@ColorNombre, @ColorHex, 1);
    END
    FETCH NEXT FROM color_cursor INTO @ColorNombre, @ColorHex;
END
CLOSE color_cursor;
DEALLOCATE color_cursor;

-- =============================================================================
-- 5. PERMISOS DE VEHÍCULOS A USUARIOS EXISTENTES
--    Otorga los 3 flags a Admin y Gerente (los vendedores los reciben después)
-- =============================================================================
UPDATE AspNetUsers
SET PuedeGestionarVehiculos = 1,
    PuedeAprobarPreciosVehiculo = 1,
    PuedeGenerarContratos = 1
WHERE UserName LIKE '%admin%' OR UserName LIKE '%gerente%';

COMMIT TRANSACTION;

DECLARE @cntMarcas INT = (SELECT COUNT(*) FROM Marcas);
DECLARE @cntModelos INT = (SELECT COUNT(*) FROM Modelos);
DECLARE @cntColores INT = (SELECT COUNT(*) FROM Colores);
DECLARE @cntCategorias INT = (SELECT COUNT(*) FROM Categorias WHERE Nombre IN ('Sedán','SUV','Pickup','Camioneta','Moto','Cuatrimoto','Maquinaria'));

PRINT 'Seed del módulo de vehículos aplicado correctamente.';
PRINT '  Marcas insertadas: ' + CAST(@cntMarcas AS NVARCHAR(10));
PRINT '  Modelos insertados: ' + CAST(@cntModelos AS NVARCHAR(10));
PRINT '  Colores insertados: ' + CAST(@cntColores AS NVARCHAR(10));
PRINT '  Categorías de tipo vehículo: ' + CAST(@cntCategorias AS NVARCHAR(10));

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrorSeverity INT = ERROR_SEVERITY();
    DECLARE @ErrorState INT = ERROR_STATE();

    RAISERROR (@ErrorMessage, @ErrorSeverity, @ErrorState);
END CATCH;
GO
