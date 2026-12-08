IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [AsientosContables] (
    [Id] int NOT NULL IDENTITY,
    [NumeroAsiento] nvarchar(50) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [Concepto] nvarchar(500) NOT NULL,
    [Tipo] int NOT NULL,
    [DocumentoId] int NULL,
    [TipoDocumento] nvarchar(50) NULL,
    [TotalDebito] decimal(19,4) NOT NULL,
    [TotalCredito] decimal(19,4) NOT NULL,
    [UsuarioId] nvarchar(450) NULL,
    [FechaCreacion] datetime2 NOT NULL,
    CONSTRAINT [PK_AsientosContables] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    [Apellido] nvarchar(100) NULL,
    [Rol] nvarchar(20) NOT NULL,
    [Activo] bit NOT NULL,
    [FechaRegistro] datetime2 NOT NULL,
    [UltimoAcceso] datetime2 NULL,
    [PuedeFacturar] bit NOT NULL,
    [PuedeVerReportes] bit NOT NULL,
    [PuedeGestionarInventario] bit NOT NULL,
    [PuedeConfigurarSistema] bit NOT NULL,
    [PuedeAnularFacturas] bit NOT NULL,
    [PuedeVerCostos] bit NOT NULL,
    [PuedeGestionarClientes] bit NOT NULL,
    [PuedeGestionarUsuarios] bit NOT NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Categorias] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(100) NOT NULL,
    [Descripcion] nvarchar(500) NULL,
    [Activo] bit NOT NULL,
    [FechaCreacion] datetime2 NOT NULL,
    CONSTRAINT [PK_Categorias] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Clientes] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(200) NOT NULL,
    [Email] nvarchar(150) NULL,
    [RNC] nvarchar(11) NULL,
    [NIF] nvarchar(20) NULL,
    [Direccion] nvarchar(200) NULL,
    [Ciudad] nvarchar(50) NULL,
    [CodigoPostal] nvarchar(10) NULL,
    [Pais] nvarchar(50) NULL,
    [Telefono] nvarchar(20) NULL,
    [FechaAlta] datetime2 NOT NULL,
    [Activo] bit NOT NULL,
    CONSTRAINT [PK_Clientes] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [ConfiguracionDispositivos] (
    [Id] int NOT NULL IDENTITY,
    [HabilitarImpresora] bit NOT NULL,
    [AnchoPapel] nvarchar(max) NOT NULL,
    [CorteAutomatico] bit NOT NULL,
    [AbrirCajon] bit NOT NULL,
    [ImprimirCopia] bit NOT NULL,
    [HabilitarLector] bit NOT NULL,
    [ModoEscaneo] nvarchar(max) NOT NULL,
    [SufijoLectura] nvarchar(max) NOT NULL,
    [SonidoEscaneo] bit NOT NULL,
    [HabilitarPantallaCliente] bit NOT NULL,
    [PuertoPantallaCliente] nvarchar(max) NULL,
    [FechaActualizacion] datetime2 NOT NULL,
    CONSTRAINT [PK_ConfiguracionDispositivos] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [ConfiguracionEmpresas] (
    [Id] int NOT NULL IDENTITY,
    [RNCEmisor] nvarchar(11) NOT NULL,
    [RazonSocialEmisor] nvarchar(150) NOT NULL,
    [DireccionEmisor] nvarchar(100) NOT NULL,
    [Municipio] nvarchar(50) NULL,
    [Provincia] nvarchar(50) NULL,
    [TelefonoEmisor] nvarchar(50) NULL,
    [CorreoEmisor] nvarchar(150) NULL,
    [NombreComercial] nvarchar(50) NULL,
    [ActividadEconomica] nvarchar(50) NULL,
    [RutaCertificado] nvarchar(500) NULL,
    [PasswordCertificado] nvarchar(max) NULL,
    [FechaVencimientoCertificado] datetime2 NULL,
    [HuellaCertificado] nvarchar(max) NULL,
    [UrlAPIProduccion] nvarchar(500) NULL,
    [UrlAPIPruebas] nvarchar(500) NULL,
    [APIKey] nvarchar(500) NULL,
    [APISecret] nvarchar(500) NULL,
    [ModoPruebas] bit NOT NULL,
    [Multimoneda] bit NOT NULL,
    [UsarCaja] bit NOT NULL,
    [CuentaIngresosEfectivo] nvarchar(100) NULL,
    [CuentaSalidasEfectivo] nvarchar(100) NULL,
    [ITBISPorDefecto] decimal(18,2) NOT NULL,
    [TipoIngresosPorDefecto] nvarchar(max) NOT NULL,
    [TipoTicket] nvarchar(20) NOT NULL,
    [MostrarLogo] bit NOT NULL,
    [MostrarDescripcion] bit NOT NULL,
    [MostrarCodigoBarras] bit NOT NULL,
    [MostrarNCF] bit NOT NULL,
    [MostrarImpuestos] bit NOT NULL,
    [PiePagina] nvarchar(200) NULL,
    [TamanoFuentePie] nvarchar(20) NOT NULL,
    [PermitirVentasCredito] bit NOT NULL,
    [ImprimirAutomático] bit NOT NULL,
    [ClienteObligatorio] bit NOT NULL,
    [DescuentoCantidad] bit NOT NULL,
    [StockNegativo] bit NOT NULL,
    [UsarValoresDefecto] bit NOT NULL,
    [DecimalesPrecios] int NOT NULL,
    [RedondeoTotales] nvarchar(10) NULL,
    [Moneda] nvarchar(3) NOT NULL,
    [SimboloMoneda] nvarchar(10) NOT NULL,
    [TipoComprobanteDefecto] nvarchar(3) NOT NULL,
    [TipoIngresoPorDefecto] nvarchar(max) NOT NULL,
    [TipoPagoPorDefecto] int NOT NULL,
    [MontoVentaMinima] decimal(18,2) NOT NULL,
    [MontoVentaMaxima] decimal(18,2) NOT NULL,
    [MontoCreditoMaximo] decimal(18,2) NOT NULL,
    [DiasPlazoCredito] int NOT NULL,
    [DiasVencimientoRango] int NOT NULL,
    [PorcentajeAlertaAgotamiento] int NOT NULL,
    [StockMinimoAlerta] int NOT NULL,
    [DiasAlertaVencimiento] int NOT NULL,
    [AlertaCreditoMaximo] bit NOT NULL,
    [AlertaVentaMaxima] bit NOT NULL,
    [NotificacionSonido] bit NOT NULL,
    [NotificacionPopup] bit NOT NULL,
    [NotificacionEmail] bit NOT NULL,
    [AceptarEfectivo] bit NOT NULL,
    [AceptarTarjeta] bit NOT NULL,
    [AceptarTransferencia] bit NOT NULL,
    [AceptarSinpe] bit NOT NULL,
    [AceptarCredito] bit NOT NULL,
    [AceptarMixto] bit NOT NULL,
    [MetodoPagoPorDefecto] int NOT NULL,
    [MostrarOpcionesPago] bit NOT NULL,
    [PermitirCambio] bit NOT NULL,
    [PreguntarCambio] bit NOT NULL,
    [MontoMaximoCambio] decimal(18,2) NOT NULL,
    [FechaActualizacion] datetime2 NOT NULL,
    CONSTRAINT [PK_ConfiguracionEmpresas] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [ConfiguracionIntegraciones] (
    [Id] int NOT NULL IDENTITY,
    [EmailHabilitado] bit NOT NULL,
    [SmtpServer] nvarchar(100) NULL,
    [SmtpPort] int NOT NULL,
    [SmtpUser] nvarchar(100) NULL,
    [SmtpPassword] nvarchar(max) NULL,
    [SmtpUseSSL] bit NOT NULL,
    [WhatsAppHabilitado] bit NOT NULL,
    [WhatsAppApiKey] nvarchar(200) NULL,
    [WhatsAppPhoneId] nvarchar(100) NULL,
    [DgiiValidacionHabilitada] bit NOT NULL,
    [GoogleDriveHabilitado] bit NOT NULL,
    [PasarelaPagoHabilitada] bit NOT NULL,
    [PasarelaProveedor] nvarchar(max) NULL,
    [TasaUSD] decimal(18,2) NOT NULL,
    [FechaActualizacion] datetime2 NOT NULL,
    CONSTRAINT [PK_ConfiguracionIntegraciones] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [CuentasContables] (
    [Id] int NOT NULL IDENTITY,
    [Codigo] nvarchar(20) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    [Tipo] int NOT NULL,
    [Nivel] int NOT NULL,
    [CuentaPadreId] int NULL,
    [Saldo] decimal(19,4) NOT NULL,
    [Activo] bit NOT NULL,
    CONSTRAINT [PK_CuentasContables] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CuentasContables_CuentasContables_CuentaPadreId] FOREIGN KEY ([CuentaPadreId]) REFERENCES [CuentasContables] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [LogsAuditoria] (
    [Id] int NOT NULL IDENTITY,
    [Usuario] nvarchar(100) NOT NULL,
    [Modulo] nvarchar(50) NOT NULL,
    [Accion] nvarchar(50) NOT NULL,
    [EntidadId] nvarchar(50) NULL,
    [Descripcion] nvarchar(max) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [IpAddress] nvarchar(45) NULL,
    [Nivel] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_LogsAuditoria] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Proveedores] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(200) NOT NULL,
    [Documento] nvarchar(20) NULL,
    [Direccion] nvarchar(200) NULL,
    [Email] nvarchar(150) NULL,
    [Telefono] nvarchar(50) NULL,
    [PersonaContacto] nvarchar(100) NULL,
    [Activo] bit NOT NULL,
    [FechaCreacion] datetime2 NOT NULL,
    CONSTRAINT [PK_Proveedores] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [RangoNumeraciones] (
    [Id] int NOT NULL IDENTITY,
    [TipoECF] nvarchar(2) NOT NULL,
    [RangoDesde] nvarchar(13) NOT NULL,
    [RangoHasta] nvarchar(13) NOT NULL,
    [NumeroActual] bigint NOT NULL,
    [FechaVencimiento] datetime2 NOT NULL,
    [Estado] int NOT NULL,
    [Activo] bit NOT NULL,
    [Observaciones] nvarchar(500) NULL,
    [FechaCreacion] datetime2 NOT NULL,
    CONSTRAINT [PK_RangoNumeraciones] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [RegistrosContribuyentes] (
    [Id] int NOT NULL IDENTITY,
    [RNC] nvarchar(20) NOT NULL,
    [RazonSocial] nvarchar(300) NULL,
    [ActividadEconomica] nvarchar(300) NULL,
    [FechaInicioOperaciones] nvarchar(20) NULL,
    [Estado] nvarchar(20) NULL,
    [RegimenPago] nvarchar(50) NULL,
    CONSTRAINT [PK_RegistrosContribuyentes] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Sucursales] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(100) NOT NULL,
    [Direccion] nvarchar(200) NOT NULL,
    [Telefono] nvarchar(50) NOT NULL,
    [RNC_Especifico] nvarchar(11) NOT NULL,
    [EsPrincipal] bit NOT NULL,
    [Activo] bit NOT NULL,
    [FechaRegistro] datetime2 NOT NULL,
    CONSTRAINT [PK_Sucursales] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [FacturaAudits] (
    [Id] int NOT NULL IDENTITY,
    [FacturaId] int NOT NULL,
    [UsuarioId] nvarchar(450) NOT NULL,
    [Accion] nvarchar(50) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [Detalles] nvarchar(max) NULL,
    [ApplicationUserId] nvarchar(450) NULL,
    CONSTRAINT [PK_FacturaAudits] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_FacturaAudits_AspNetUsers_ApplicationUserId] FOREIGN KEY ([ApplicationUserId]) REFERENCES [AspNetUsers] ([Id])
);
GO

CREATE TABLE [SesionesCaja] (
    [Id] int NOT NULL IDENTITY,
    [UsuarioId] nvarchar(450) NOT NULL,
    [FechaApertura] datetime2 NOT NULL,
    [FechaCierre] datetime2 NULL,
    [MontoInicial] decimal(18,2) NOT NULL,
    [MontoFinalCalculado] decimal(18,2) NOT NULL,
    [MontoFinalDeclarado] decimal(18,2) NULL,
    [Estado] nvarchar(20) NOT NULL,
    [Notas] nvarchar(max) NULL,
    CONSTRAINT [PK_SesionesCaja] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_SesionesCaja_AspNetUsers_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Facturas] (
    [Id] int NOT NULL IDENTITY,
    [NumeroFactura] nvarchar(50) NOT NULL,
    [eNCF] nvarchar(13) NULL,
    [TipoECF] nvarchar(2) NULL,
    [NCFModificado] nvarchar(13) NULL,
    [VersionXML] nvarchar(max) NULL,
    [RNCEmisor] nvarchar(11) NULL,
    [TipoIngresos] nvarchar(max) NULL,
    [TipoPago] int NOT NULL,
    [RutaXMLFirmado] nvarchar(500) NULL,
    [XMLFirmado] nvarchar(max) NULL,
    [RutaPDF] nvarchar(500) NULL,
    [FirmaDigital] nvarchar(max) NULL,
    [FechaHoraFirma] datetime2 NULL,
    [EstadoDGII] nvarchar(50) NULL,
    [MensajeDGII] nvarchar(max) NULL,
    [ClienteId] int NOT NULL,
    [FechaEmision] datetime2 NOT NULL,
    [FechaVencimiento] datetime2 NOT NULL,
    [Subtotal] decimal(18,2) NOT NULL,
    [PorcentajeITBIS] decimal(18,2) NOT NULL,
    [MontoITBIS] decimal(18,2) NOT NULL,
    [TotalITBIS] decimal(18,2) NOT NULL,
    [MontoITBISRetenido] decimal(18,2) NOT NULL,
    [MontoISRRetenido] decimal(18,2) NOT NULL,
    [Total] decimal(18,2) NOT NULL,
    [Moneda] nvarchar(10) NOT NULL,
    [TasaCambio] decimal(18,2) NOT NULL,
    [TotalDOP] decimal(18,2) NOT NULL,
    [MontoEfectivo] decimal(18,2) NOT NULL,
    [MontoTarjeta] decimal(18,2) NOT NULL,
    [MontoTransferencia] decimal(18,2) NOT NULL,
    [MontoCheque] decimal(18,2) NOT NULL DEFAULT 0.0,
    [Estado] nvarchar(50) NOT NULL,
    [UsuarioId] nvarchar(450) NULL,
    [SesionCajaId] int NULL,
    [NombreVendedor] nvarchar(100) NULL,
    [Notas] nvarchar(1000) NULL,
    [TipoAnulacion] nvarchar(2) NULL,
    [MotivoAnulacion] nvarchar(200) NULL,
    [FechaCreacion] datetime2 NOT NULL,
    CONSTRAINT [PK_Facturas] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Facturas_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [AsientosContablesLineas] (
    [Id] int NOT NULL IDENTITY,
    [AsientoContableId] int NOT NULL,
    [CuentaContableId] int NOT NULL,
    [Descripcion] nvarchar(500) NULL,
    [Debito] decimal(19,4) NOT NULL,
    [Credito] decimal(19,4) NOT NULL,
    CONSTRAINT [PK_AsientosContablesLineas] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AsientosContablesLineas_AsientosContables_AsientoContableId] FOREIGN KEY ([AsientoContableId]) REFERENCES [AsientosContables] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AsientosContablesLineas_CuentasContables_CuentaContableId] FOREIGN KEY ([CuentaContableId]) REFERENCES [CuentasContables] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Compras] (
    [Id] int NOT NULL IDENTITY,
    [NumeroFactura] nvarchar(50) NOT NULL,
    [ProveedorId] int NOT NULL,
    [FechaCompra] datetime2 NOT NULL,
    [FechaRecepcion] datetime2 NULL,
    [NCF] nvarchar(13) NULL,
    [TipoGasto] nvarchar(2) NULL,
    [FechaPago] datetime2 NULL,
    [Estado] int NOT NULL,
    [SubTotal] decimal(18,2) NOT NULL,
    [MontoServicios] decimal(18,2) NOT NULL,
    [MontoBienes] decimal(18,2) NOT NULL,
    [ITBIS] decimal(18,2) NOT NULL,
    [Descuento] decimal(18,2) NOT NULL,
    [Total] decimal(18,2) NOT NULL,
    [MontoITBISRetenido] decimal(18,2) NOT NULL,
    [MontoISRRetenido] decimal(18,2) NOT NULL,
    [NCFModificado] nvarchar(13) NULL,
    [ITBISProporcionalidad] decimal(18,2) NOT NULL,
    [ITBISCosto] decimal(18,2) NOT NULL,
    [ITBISPercibido] decimal(18,2) NOT NULL,
    [TipoRetencionISR] int NULL,
    [ISRPercibido] decimal(18,2) NOT NULL,
    [ISC] decimal(18,2) NOT NULL,
    [OtrosImpuestos] decimal(18,2) NOT NULL,
    [PropinaLegal] decimal(18,2) NOT NULL,
    [FormaPago] nvarchar(2) NOT NULL,
    [Notas] nvarchar(500) NULL,
    [FechaCreacion] datetime2 NOT NULL,
    CONSTRAINT [PK_Compras] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Compras_Proveedores_ProveedorId] FOREIGN KEY ([ProveedorId]) REFERENCES [Proveedores] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Productos] (
    [Id] int NOT NULL IDENTITY,
    [Codigo] nvarchar(50) NOT NULL,
    [Nombre] nvarchar(200) NOT NULL,
    [Descripcion] nvarchar(2000) NULL,
    [Precio] decimal(18,2) NOT NULL,
    [Stock] decimal(18,2) NOT NULL,
    [CategoriaId] int NULL,
    [Activo] bit NOT NULL,
    [FechaCreacion] datetime2 NOT NULL,
    [CodigoBarras] nvarchar(50) NULL,
    [CodigoBarrasImagenUrl] nvarchar(500) NULL,
    [PrecioCompra] decimal(18,2) NOT NULL,
    [CostoPromedio] decimal(18,2) NOT NULL,
    [TipoProducto] int NOT NULL,
    [StockMinimo] decimal(18,2) NOT NULL,
    [Ubicacion] nvarchar(100) NULL,
    [ProveedorId] int NULL,
    [ControlaStock] bit NOT NULL,
    [FechaVencimiento] datetime2 NULL,
    [NumeroLote] nvarchar(50) NULL,
    [PesoPorUnidad] decimal(18,2) NULL,
    [UnidadMedida] nvarchar(20) NOT NULL,
    [Icono] nvarchar(50) NULL,
    CONSTRAINT [PK_Productos] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Productos_Categorias_CategoriaId] FOREIGN KEY ([CategoriaId]) REFERENCES [Categorias] ([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_Productos_Proveedores_ProveedorId] FOREIGN KEY ([ProveedorId]) REFERENCES [Proveedores] ([Id]) ON DELETE SET NULL
);
GO

CREATE TABLE [Almacenes] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(100) NOT NULL,
    [SucursalId] int NOT NULL,
    [EsPrincipalAlmacen] bit NOT NULL,
    [Activo] bit NOT NULL,
    [FechaRegistro] datetime2 NOT NULL,
    CONSTRAINT [PK_Almacenes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Almacenes_Sucursales_SucursalId] FOREIGN KEY ([SucursalId]) REFERENCES [Sucursales] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Cotizaciones] (
    [Id] int NOT NULL IDENTITY,
    [NumeroCotizacion] nvarchar(50) NOT NULL,
    [ClienteId] int NOT NULL,
    [FechaEmision] datetime2 NOT NULL,
    [FechaVencimiento] datetime2 NOT NULL,
    [Subtotal] decimal(19,4) NOT NULL,
    [MontoITBIS] decimal(19,4) NOT NULL,
    [Total] decimal(19,4) NOT NULL,
    [Moneda] nvarchar(10) NOT NULL,
    [TasaCambio] decimal(18,6) NOT NULL,
    [TotalDOP] decimal(19,4) NOT NULL,
    [Estado] nvarchar(50) NOT NULL,
    [FacturaId] int NULL,
    [Notas] nvarchar(500) NULL,
    [UsuarioId] nvarchar(450) NULL,
    CONSTRAINT [PK_Cotizaciones] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Cotizaciones_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Cotizaciones_Facturas_FacturaId] FOREIGN KEY ([FacturaId]) REFERENCES [Facturas] ([Id]) ON DELETE SET NULL
);
GO

CREATE TABLE [CuentasPorCobrar] (
    [Id] int NOT NULL IDENTITY,
    [FacturaId] int NOT NULL,
    [ClienteId] int NOT NULL,
    [NumeroFactura] nvarchar(50) NOT NULL,
    [MontoOriginal] decimal(18,2) NOT NULL,
    [MontoPagado] decimal(18,2) NOT NULL,
    [FechaEmision] datetime2 NOT NULL,
    [FechaVencimiento] datetime2 NOT NULL,
    [Estado] nvarchar(20) NOT NULL,
    [Notas] nvarchar(500) NULL,
    [FechaRegistro] datetime2 NOT NULL,
    CONSTRAINT [PK_CuentasPorCobrar] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CuentasPorCobrar_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CuentasPorCobrar_Facturas_FacturaId] FOREIGN KEY ([FacturaId]) REFERENCES [Facturas] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [FacturaLineas] (
    [Id] int NOT NULL IDENTITY,
    [FacturaId] int NOT NULL,
    [NumeroLinea] int NOT NULL,
    [Descripcion] nvarchar(500) NOT NULL,
    [NombreItem] nvarchar(80) NULL,
    [IndicadorFacturacion] int NOT NULL,
    [IndicadorBienoServicio] int NOT NULL,
    [Cantidad] decimal(18,2) NOT NULL,
    [UnidadMedida] nvarchar(20) NULL,
    [PrecioUnitario] decimal(18,2) NOT NULL,
    [Descuento] decimal(18,2) NOT NULL,
    [MontoDescuento] decimal(18,2) NOT NULL,
    [MontoITBIS] decimal(18,2) NOT NULL,
    [Subtotal] decimal(18,2) NOT NULL,
    [Orden] int NOT NULL,
    CONSTRAINT [PK_FacturaLineas] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_FacturaLineas_Facturas_FacturaId] FOREIGN KEY ([FacturaId]) REFERENCES [Facturas] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [CuentasPorPagar] (
    [Id] int NOT NULL IDENTITY,
    [CompraId] int NOT NULL,
    [ProveedorId] int NOT NULL,
    [NumeroFactura] nvarchar(50) NOT NULL,
    [MontoOriginal] decimal(18,2) NOT NULL,
    [MontoPagado] decimal(18,2) NOT NULL,
    [FechaEmision] datetime2 NOT NULL,
    [FechaVencimiento] datetime2 NOT NULL,
    [Estado] nvarchar(20) NOT NULL,
    [Notas] nvarchar(500) NULL,
    [FechaRegistro] datetime2 NOT NULL,
    CONSTRAINT [PK_CuentasPorPagar] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CuentasPorPagar_Compras_CompraId] FOREIGN KEY ([CompraId]) REFERENCES [Compras] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CuentasPorPagar_Proveedores_ProveedorId] FOREIGN KEY ([ProveedorId]) REFERENCES [Proveedores] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [CompraLineas] (
    [Id] int NOT NULL IDENTITY,
    [CompraId] int NOT NULL,
    [ProductoId] int NOT NULL,
    [Descripcion] nvarchar(200) NOT NULL,
    [Cantidad] int NOT NULL,
    [PrecioUnitario] decimal(18,2) NOT NULL,
    [DescuentoLinea] decimal(18,2) NOT NULL,
    [PorcentajeITBIS] decimal(18,2) NOT NULL,
    [TotalLinea] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_CompraLineas] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CompraLineas_Compras_CompraId] FOREIGN KEY ([CompraId]) REFERENCES [Compras] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_CompraLineas_Productos_ProductoId] FOREIGN KEY ([ProductoId]) REFERENCES [Productos] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [MovimientosInventario] (
    [Id] int NOT NULL IDENTITY,
    [ProductoId] int NOT NULL,
    [TipoMovimiento] int NOT NULL,
    [Cantidad] int NOT NULL,
    [StockAnterior] int NOT NULL,
    [StockNuevo] int NOT NULL,
    [Motivo] nvarchar(500) NULL,
    [CompraId] int NULL,
    [FacturaId] int NULL,
    [UsuarioRegistro] nvarchar(100) NULL,
    [FechaMovimiento] datetime2 NOT NULL,
    [CostoUnitario] decimal(18,2) NULL,
    CONSTRAINT [PK_MovimientosInventario] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_MovimientosInventario_Compras_CompraId] FOREIGN KEY ([CompraId]) REFERENCES [Compras] ([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_MovimientosInventario_Facturas_FacturaId] FOREIGN KEY ([FacturaId]) REFERENCES [Facturas] ([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_MovimientosInventario_Productos_ProductoId] FOREIGN KEY ([ProductoId]) REFERENCES [Productos] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [StocksAlmacen] (
    [Id] int NOT NULL IDENTITY,
    [ProductoId] int NOT NULL,
    [AlmacenId] int NOT NULL,
    [Cantidad] decimal(18,2) NOT NULL,
    [UltimaActualizacion] datetime2 NOT NULL,
    CONSTRAINT [PK_StocksAlmacen] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_StocksAlmacen_Almacenes_AlmacenId] FOREIGN KEY ([AlmacenId]) REFERENCES [Almacenes] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_StocksAlmacen_Productos_ProductoId] FOREIGN KEY ([ProductoId]) REFERENCES [Productos] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [TransferenciasInventario] (
    [Id] int NOT NULL IDENTITY,
    [AlmacenOrigenId] int NOT NULL,
    [AlmacenDestinoId] int NOT NULL,
    [ProductoId] int NOT NULL,
    [Cantidad] decimal(18,2) NOT NULL,
    [FechaTransferencia] datetime2 NOT NULL,
    [UsuarioId] nvarchar(450) NOT NULL,
    [Estado] nvarchar(50) NOT NULL,
    [Notas] nvarchar(500) NOT NULL,
    CONSTRAINT [PK_TransferenciasInventario] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TransferenciasInventario_Almacenes_AlmacenDestinoId] FOREIGN KEY ([AlmacenDestinoId]) REFERENCES [Almacenes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TransferenciasInventario_Almacenes_AlmacenOrigenId] FOREIGN KEY ([AlmacenOrigenId]) REFERENCES [Almacenes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TransferenciasInventario_Productos_ProductoId] FOREIGN KEY ([ProductoId]) REFERENCES [Productos] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [CotizacionLineas] (
    [Id] int NOT NULL IDENTITY,
    [CotizacionId] int NOT NULL,
    [NumeroLinea] int NOT NULL,
    [Descripcion] nvarchar(500) NOT NULL,
    [Cantidad] decimal(19,4) NOT NULL,
    [PrecioUnitario] decimal(19,4) NOT NULL,
    [Descuento] decimal(19,4) NOT NULL,
    [Subtotal] decimal(19,4) NOT NULL,
    [MontoITBIS] decimal(19,4) NOT NULL,
    [IndicadorITBIS] int NOT NULL,
    [Orden] int NOT NULL,
    CONSTRAINT [PK_CotizacionLineas] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CotizacionLineas_Cotizaciones_CotizacionId] FOREIGN KEY ([CotizacionId]) REFERENCES [Cotizaciones] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [PagosCuentasPorCobrar] (
    [Id] int NOT NULL IDENTITY,
    [CuentaPorCobrarId] int NOT NULL,
    [Monto] decimal(18,2) NOT NULL,
    [MetodoPago] nvarchar(20) NOT NULL,
    [NumeroReferencia] nvarchar(50) NULL,
    [Notas] nvarchar(500) NULL,
    [FechaPago] datetime2 NOT NULL,
    [UsuarioId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_PagosCuentasPorCobrar] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PagosCuentasPorCobrar_CuentasPorCobrar_CuentaPorCobrarId] FOREIGN KEY ([CuentaPorCobrarId]) REFERENCES [CuentasPorCobrar] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [PagosCuentasPorPagar] (
    [Id] int NOT NULL IDENTITY,
    [CuentaPorPagarId] int NOT NULL,
    [Monto] decimal(18,2) NOT NULL,
    [MetodoPago] nvarchar(20) NOT NULL,
    [NumeroReferencia] nvarchar(50) NULL,
    [Notas] nvarchar(500) NULL,
    [FechaPago] datetime2 NOT NULL,
    [UsuarioId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_PagosCuentasPorPagar] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PagosCuentasPorPagar_CuentasPorPagar_CuentaPorPagarId] FOREIGN KEY ([CuentaPorPagarId]) REFERENCES [CuentasPorPagar] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_Almacenes_SucursalId] ON [Almacenes] ([SucursalId]);
GO

CREATE INDEX [IX_AsientosContables_Fecha] ON [AsientosContables] ([Fecha]);
GO

CREATE INDEX [IX_AsientosContables_Tipo] ON [AsientosContables] ([Tipo]);
GO

CREATE INDEX [IX_AsientosContablesLineas_AsientoContableId] ON [AsientosContablesLineas] ([AsientoContableId]);
GO

CREATE INDEX [IX_AsientosContablesLineas_CuentaContableId] ON [AsientosContablesLineas] ([CuentaContableId]);
GO

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
GO

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
GO

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
GO

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO

CREATE UNIQUE INDEX [IX_Categorias_Nombre] ON [Categorias] ([Nombre]);
GO

CREATE UNIQUE INDEX [IX_Clientes_Email] ON [Clientes] ([Email]) WHERE [Email] IS NOT NULL;
GO

CREATE UNIQUE INDEX [IX_Clientes_RNC] ON [Clientes] ([RNC]) WHERE [RNC] IS NOT NULL;
GO

CREATE INDEX [IX_CompraLineas_CompraId] ON [CompraLineas] ([CompraId]);
GO

CREATE INDEX [IX_CompraLineas_ProductoId] ON [CompraLineas] ([ProductoId]);
GO

CREATE UNIQUE INDEX [IX_Compras_NumeroFactura] ON [Compras] ([NumeroFactura]);
GO

CREATE INDEX [IX_Compras_ProveedorId] ON [Compras] ([ProveedorId]);
GO

CREATE UNIQUE INDEX [IX_ConfiguracionEmpresas_RNCEmisor] ON [ConfiguracionEmpresas] ([RNCEmisor]);
GO

CREATE INDEX [IX_Cotizaciones_ClienteId] ON [Cotizaciones] ([ClienteId]);
GO

CREATE INDEX [IX_Cotizaciones_FacturaId] ON [Cotizaciones] ([FacturaId]);
GO

CREATE UNIQUE INDEX [IX_Cotizaciones_NumeroCotizacion] ON [Cotizaciones] ([NumeroCotizacion]);
GO

CREATE INDEX [IX_CotizacionLineas_CotizacionId] ON [CotizacionLineas] ([CotizacionId]);
GO

CREATE UNIQUE INDEX [IX_CuentasContables_Codigo] ON [CuentasContables] ([Codigo]);
GO

CREATE INDEX [IX_CuentasContables_CuentaPadreId] ON [CuentasContables] ([CuentaPadreId]);
GO

CREATE INDEX [IX_CuentasPorCobrar_ClienteId] ON [CuentasPorCobrar] ([ClienteId]);
GO

CREATE INDEX [IX_CuentasPorCobrar_Estado] ON [CuentasPorCobrar] ([Estado]);
GO

CREATE INDEX [IX_CuentasPorCobrar_FacturaId] ON [CuentasPorCobrar] ([FacturaId]);
GO

CREATE INDEX [IX_CuentasPorCobrar_FechaVencimiento] ON [CuentasPorCobrar] ([FechaVencimiento]);
GO

CREATE INDEX [IX_CuentasPorPagar_CompraId] ON [CuentasPorPagar] ([CompraId]);
GO

CREATE INDEX [IX_CuentasPorPagar_Estado] ON [CuentasPorPagar] ([Estado]);
GO

CREATE INDEX [IX_CuentasPorPagar_FechaVencimiento] ON [CuentasPorPagar] ([FechaVencimiento]);
GO

CREATE INDEX [IX_CuentasPorPagar_ProveedorId] ON [CuentasPorPagar] ([ProveedorId]);
GO

CREATE INDEX [IX_FacturaAudits_ApplicationUserId] ON [FacturaAudits] ([ApplicationUserId]);
GO

CREATE INDEX [IX_FacturaAudits_FacturaId] ON [FacturaAudits] ([FacturaId]);
GO

CREATE INDEX [IX_FacturaAudits_Fecha] ON [FacturaAudits] ([Fecha]);
GO

CREATE INDEX [IX_FacturaLineas_FacturaId] ON [FacturaLineas] ([FacturaId]);
GO

CREATE INDEX [IX_Facturas_ClienteId] ON [Facturas] ([ClienteId]);
GO

CREATE UNIQUE INDEX [IX_Facturas_eNCF] ON [Facturas] ([eNCF]) WHERE [eNCF] IS NOT NULL;
GO

CREATE UNIQUE INDEX [IX_Facturas_NumeroFactura] ON [Facturas] ([NumeroFactura]);
GO

CREATE INDEX [IX_Facturas_SesionCajaId] ON [Facturas] ([SesionCajaId]);
GO

CREATE INDEX [IX_Facturas_UsuarioId] ON [Facturas] ([UsuarioId]);
GO

CREATE INDEX [IX_LogsAuditoria_Fecha] ON [LogsAuditoria] ([Fecha]);
GO

CREATE INDEX [IX_LogsAuditoria_Modulo] ON [LogsAuditoria] ([Modulo]);
GO

CREATE INDEX [IX_LogsAuditoria_Usuario] ON [LogsAuditoria] ([Usuario]);
GO

CREATE INDEX [IX_MovimientosInventario_CompraId] ON [MovimientosInventario] ([CompraId]);
GO

CREATE INDEX [IX_MovimientosInventario_FacturaId] ON [MovimientosInventario] ([FacturaId]);
GO

CREATE INDEX [IX_MovimientosInventario_ProductoId_FechaMovimiento] ON [MovimientosInventario] ([ProductoId], [FechaMovimiento]);
GO

CREATE INDEX [IX_PagosCuentasPorCobrar_CuentaPorCobrarId] ON [PagosCuentasPorCobrar] ([CuentaPorCobrarId]);
GO

CREATE INDEX [IX_PagosCuentasPorPagar_CuentaPorPagarId] ON [PagosCuentasPorPagar] ([CuentaPorPagarId]);
GO

CREATE INDEX [IX_Productos_CategoriaId] ON [Productos] ([CategoriaId]);
GO

CREATE UNIQUE INDEX [IX_Productos_Codigo] ON [Productos] ([Codigo]);
GO

CREATE UNIQUE INDEX [IX_Productos_CodigoBarras] ON [Productos] ([CodigoBarras]) WHERE [CodigoBarras] IS NOT NULL;
GO

CREATE INDEX [IX_Productos_ProveedorId] ON [Productos] ([ProveedorId]);
GO

CREATE UNIQUE INDEX [IX_Proveedores_Nombre] ON [Proveedores] ([Nombre]);
GO

CREATE INDEX [IX_RangoNumeraciones_TipoECF_Estado] ON [RangoNumeraciones] ([TipoECF], [Estado]);
GO

CREATE UNIQUE INDEX [IX_RegistrosContribuyentes_RNC] ON [RegistrosContribuyentes] ([RNC]);
GO

CREATE INDEX [IX_SesionesCaja_UsuarioId] ON [SesionesCaja] ([UsuarioId]);
GO

CREATE INDEX [IX_StocksAlmacen_AlmacenId] ON [StocksAlmacen] ([AlmacenId]);
GO

CREATE UNIQUE INDEX [IX_StocksAlmacen_ProductoId_AlmacenId] ON [StocksAlmacen] ([ProductoId], [AlmacenId]);
GO

CREATE INDEX [IX_TransferenciasInventario_AlmacenDestinoId] ON [TransferenciasInventario] ([AlmacenDestinoId]);
GO

CREATE INDEX [IX_TransferenciasInventario_AlmacenOrigenId] ON [TransferenciasInventario] ([AlmacenOrigenId]);
GO

CREATE INDEX [IX_TransferenciasInventario_ProductoId] ON [TransferenciasInventario] ([ProductoId]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260518021544_InitialCreate', N'8.0.0');
GO

COMMIT;
GO

