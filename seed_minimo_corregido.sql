SET QUOTED_IDENTIFIER ON;
GO

-- ========================================================
-- SEED MINIMO CORREGIDO PARA DESBLOQUEAR POS - FacturaproDB
-- ========================================================

-- 1. SUCURSAL
INSERT INTO Sucursales (Nombre, Direccion, Telefono, RNC_Especifico, EsPrincipal, Activo, FechaRegistro)
VALUES ('Sucursal Principal', 'Calle Principal #123', '809-555-0000', '000000000', 1, 1, GETDATE());
DECLARE @SucursalId INT = SCOPE_IDENTITY();

-- 2. ALMACEN (Principal)
INSERT INTO Almacenes (Nombre, SucursalId, EsPrincipalAlmacen, Activo, FechaRegistro)
VALUES ('Almacen Central', @SucursalId, 1, 1, GETDATE());
DECLARE @AlmacenId INT = SCOPE_IDENTITY();

-- 3. CLIENTES
INSERT INTO Clientes (Nombre, Email, RNC, NIF, Direccion, Ciudad, CodigoPostal, Pais, Telefono, FechaAlta, Activo, TipoCliente, TipoPersona, Apellido, Nacionalidad)
VALUES
('Consumidor Final', 'cliente@facturapro.com', '000000000', NULL, 'N/A', 'Santo Domingo', NULL, 'República Dominicana', 'N/A', GETDATE(), 1, 1, 1, 'Final', 'Dominicana'),
('Juan Pérez', 'juan.perez@test.com', '00112345678', NULL, 'Calle A #1', 'Santo Domingo', NULL, 'República Dominicana', '809-555-1111', GETDATE(), 1, 1, 1, 'Pérez', 'Dominicana');

-- 4. CATEGORIA
INSERT INTO Categorias (Nombre, Descripcion, Activo, FechaCreacion)
VALUES ('General', 'Productos y servicios de uso general', 1, GETDATE());
DECLARE @CategoriaId INT = SCOPE_IDENTITY();

-- 5. PROVEEDOR
INSERT INTO Proveedores (Nombre, Documento, Direccion, Email, Telefono, PersonaContacto, Activo, FechaCreacion, EsExtranjero)
VALUES ('Proveedor Local', '000000000', 'Zona Industrial', 'proveedor@test.com', '809-555-2222', 'Contacto Proveedor', 1, GETDATE(), 0);
DECLARE @ProveedorId INT = SCOPE_IDENTITY();

-- 6. PRODUCTOS (sin RowVersion, es timestamp)
INSERT INTO Productos (
    Codigo, Nombre, Descripcion, Precio, Stock, CategoriaId, Activo, FechaCreacion,
    CodigoBarras, CodigoBarrasImagenUrl, PrecioCompra, CostoPromedio, TipoProducto,
    StockMinimo, Ubicacion, ProveedorId, ControlaStock, FechaVencimiento, NumeroLote,
    PesoPorUnidad, UnidadMedida, Icono
)
VALUES
('PROD-001', 'Producto de Prueba 1', 'Descripcion del producto 1', 100.00, 100, @CategoriaId, 1, GETDATE(),
 NULL, NULL, 50.00, 50.00, 'Articulo', 0, NULL, @ProveedorId, 1, NULL, NULL, NULL, 'UNIDAD', NULL),
('PROD-002', 'Producto de Prueba 2', 'Descripcion del producto 2', 250.00, 50, @CategoriaId, 1, GETDATE(),
 NULL, NULL, 120.00, 120.00, 'Articulo', 0, NULL, @ProveedorId, 1, NULL, NULL, NULL, 'UNIDAD', NULL);

-- 7. STOCKS EN ALMACEN (sin RowVersion)
DECLARE @Prod1 INT, @Prod2 INT;
SELECT @Prod1 = Id FROM Productos WHERE Codigo = 'PROD-001';
SELECT @Prod2 = Id FROM Productos WHERE Codigo = 'PROD-002';

INSERT INTO StocksAlmacen (ProductoId, AlmacenId, Cantidad, UltimaActualizacion)
VALUES
(@Prod1, @AlmacenId, 100, GETDATE()),
(@Prod2, @AlmacenId, 50, GETDATE());

-- 8. CONFIGURACION EMPRESA
INSERT INTO ConfiguracionEmpresas (
    RNCEmisor, RazonSocialEmisor, DireccionEmisor, Municipio, Provincia, TelefonoEmisor,
    CorreoEmisor, CorreoContador, NombreComercial, ActividadEconomica,
    RutaCertificado, PasswordCertificado, FechaVencimientoCertificado, HuellaCertificado,
    UrlAPIProduccion, UrlAPIPruebas, APIKey, APISecret, ModoPruebas, Multimoneda,
    UsarCaja, CuentaIngresosEfectivo, CuentaSalidasEfectivo, ContabilidadAutomatica,
    CuentaVentas, CuentaITBISPercibido, CuentaCuentasPorCobrar, CuentaEfectivo,
    CuentaInventario, CuentaITBISCreditoFiscal, CuentaCuentasPorPagar, CuentaGastosCompra,
    CuentaCostoVentas, ITBISPorDefecto, TipoIngresosPorDefecto, TipoTicket,
    MostrarLogo, MostrarDescripcion, MostrarCodigoBarras, MostrarNCF, MostrarImpuestos,
    PiePagina, TamanoFuentePie, AnchoTicketTermico,
    PermitirVentasCredito, ImprimirAutomatico, ClienteObligatorio, DescuentoCantidad,
    StockNegativo, UsarValoresDefecto, DecimalesPrecios, RedondeoTotales, Moneda, SimboloMoneda,
    TipoComprobanteDefecto, TipoIngresoPorDefecto, TipoPagoPorDefecto,
    MontoVentaMinima, MontoVentaMaxima, MontoCreditoMaximo, DiasPlazoCredito,
    DiasVencimientoRango, PorcentajeAlertaAgotamiento, StockMinimoAlerta,
    DiasAlertaVencimiento, DiasAlertaRangoVencimiento, PorcentajeAlertaRangoAgotamiento,
    AlertaCreditoMaximo, AlertaVentaMaxima, NotificacionSonido, NotificacionPopup,
    NotificacionEmail, AceptarEfectivo, AceptarTarjeta, AceptarTransferencia,
    AceptarSinpe, AceptarCredito, AceptarMixto, MetodoPagoPorDefecto, MostrarOpcionesPago,
    PermitirCambio, PreguntarCambio, MontoMaximoCambio, FechaActualizacion
)
VALUES (
    '000000000', 'EMPRESA DE PRUEBA SRL', 'Calle Principal #123', 'Santo Domingo', 'Distrito Nacional', '809-555-0000',
    'info@empresa.com', NULL, 'Empresa Prueba', NULL,
    NULL, NULL, NULL, NULL,
    NULL, NULL, NULL, NULL, 0, 0,
    1, NULL, NULL, 0,
    NULL, NULL, NULL, NULL,
    NULL, NULL, NULL, NULL,
    NULL, 18, '01', 'thermal',
    1, 1, 1, 0, 1,
    'Gracias por su compra', 'medium', 80,
    1, 1, 0, 1,
    0, 1, 2, 'none', 'DOP', 'prefix',
    'E31', '01', 1,
    0, 0, 0, 30,
    30, 0, 0,
    0, 0, 0,
    0, 0, 1, 1,
    0, 1, 1, 1,
    1, 1, 1, 'Efectivo', 1,
    1, 1, 100, GETDATE()
);

-- 9. RANGO DGII
INSERT INTO RangoNumeraciones (TipoECF, RangoDesde, RangoHasta, NumeroActual, FechaVencimiento, Estado, Activo, Observaciones, FechaCreacion)
VALUES ('E31', 1, 999999, 1, DATEADD(YEAR, 1, GETDATE()), 0, 1, 'Rango de prueba', GETDATE());

PRINT 'Seed minimo aplicado exitosamente.';
