-- ========================================================
-- SEED MINIMO PARA DESBLOQUEAR POS - FacturaproDB
-- Ejecutar en SSMS sobre FacturaproDB despues de la migracion
-- ========================================================

-- 1. SUCURSAL
INSERT INTO Sucursales (Nombre, Direccion, Telefono, RNC_Especifico, Activo)
VALUES ('Sucursal Principal', 'Calle Principal #123, Santo Domingo', '809-555-0000', '000000000', 1);
DECLARE @SucursalId INT = SCOPE_IDENTITY();

-- 2. ALMACEN (Principal)
INSERT INTO Almacenes (Nombre, Direccion, SucursalId, EsPrincipalAlmacen, Activo)
VALUES ('Almacen Central', 'Calle Principal #123, Bodega A', @SucursalId, 1, 1);
DECLARE @AlmacenId INT = SCOPE_IDENTITY();

-- 3. CLIENTES
INSERT INTO Clientes (Nombre, Telefono, Email, Direccion, TipoIdentificacion, Identificacion, EsAgenteRetencion, Activo)
VALUES
('Consumidor Final', 'N/A', 'N/A', 'N/A', 'RNC', '000000000', 0, 1),
('Juan Pérez', '809-555-1111', 'juan@test.com', 'Calle A #1', 'Cedula', '001-1234567-8', 0, 1);

-- 4. CATEGORIA
INSERT INTO Categorias (Nombre, Descripcion, Activo)
VALUES ('General', 'Productos de uso general', 1);
DECLARE @CategoriaId INT = SCOPE_IDENTITY();

-- 5. PROVEEDOR (opcional, para completar relaciones)
INSERT INTO Proveedores (Nombre, Telefono, Email, Direccion, RNC, Activo)
VALUES ('Proveedor Local', '809-555-2222', 'proveedor@test.com', 'Zona Industrial', '000000000', 1);
DECLARE @ProveedorId INT = SCOPE_IDENTITY();

-- 6. PRODUCTOS
INSERT INTO Productos (Codigo, Nombre, Descripcion, CategoriaId, Precio, CostoUnitario, CostoPromedio, Stock, ControlaStock, Tipo, UnidadMedida, ITBISIncluido, PorcentajeITBIS, Activo, ProveedorId)
VALUES
('PROD-001', 'Producto de Prueba 1', 'Descripcion del producto 1', @CategoriaId, 100.00, 50.00, 50.00, 100, 1, 'Articulo', 'UNIDAD', 0, 18, 1, @ProveedorId),
('PROD-002', 'Producto de Prueba 2', 'Descripcion del producto 2', @CategoriaId, 250.00, 120.00, 120.00, 50, 1, 'Articulo', 'UNIDAD', 0, 18, 1, @ProveedorId);

-- 7. STOCKS EN ALMACEN
DECLARE @Prod1 INT, @Prod2 INT;
SELECT @Prod1 = Id FROM Productos WHERE Codigo = 'PROD-001';
SELECT @Prod2 = Id FROM Productos WHERE Codigo = 'PROD-002';

INSERT INTO StocksAlmacen (ProductoId, AlmacenId, Cantidad, UltimaActualizacion)
VALUES
(@Prod1, @AlmacenId, 100, GETDATE()),
(@Prod2, @AlmacenId, 50, GETDATE());

-- 8. CONFIGURACION EMPRESA (minima para operar)
INSERT INTO ConfiguracionEmpresas (
    RNCEmisor, RazonSocialEmisor, NombreComercialEmisor, DireccionEmisor, TelefonoEmisor, EmailEmisor,
    TipoComprobanteDefecto, TipoIngresoPorDefecto, TipoPagoPorDefecto,
    MontoVentaMinima, MontoVentaMaxima, MontoCreditoMaximo, DiasPlazoCredito,
    DecimalesPrecios, RedondeoTotales, Moneda, SimboloMoneda,
    PermitirVentasCredito, ImprimirAutomatico, ClienteObligatorio, DescuentoCantidad, StockNegativo, UsarValoresDefecto,
    ITBISPorDefecto, MostrarLogo, MostrarDescripcion, MostrarCodigoBarras, MostrarNCF, MostrarImpuestos,
    TamanoFuentePie, TipoTicket, AnchoTicketTermico, PiePagina
)
VALUES (
    '000000000', 'EMPRESA DE PRUEBA SRL', 'Empresa Prueba', 'Calle Principal #123', '809-555-0000', 'info@empresa.com',
    'E31', '01', 1,
    0, 0, 0, 30,
    2, 'none', 'DOP', 'prefix',
    1, 1, 0, 1, 0, 1,
    18, 1, 1, 1, 0, 1,
    'medium', 'thermal', 80,
    'Gracias por su compra'
);

-- 9. RANGO DGII (de prueba, para NCF)
INSERT INTO RangoNumeraciones (
    TipoECF, SecuenciaInicio, SecuenciaFin, ProximoNumero,
    FechaAutorizacion, FechaVencimiento, Estado
)
VALUES (
    'E31', 1, 999999, 1,
    GETDATE(), DATEADD(YEAR, 1, GETDATE()), 0 -- EstadoRango.Activo = 0
);

PRINT 'Seed minimo aplicado exitosamente.';
