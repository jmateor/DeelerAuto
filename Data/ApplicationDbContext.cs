using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Comisiones;
using Facturapro.Models.Entities.DGII;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Factura> Facturas { get; set; }
        public DbSet<FacturaLinea> FacturaLineas { get; set; }
        public DbSet<Producto> Productos { get; set; }
        public DbSet<RangoNumeracion> RangoNumeraciones { get; set; }
        public DbSet<ConfiguracionEmpresa> ConfiguracionEmpresas { get; set; }
        public DbSet<ConfiguracionDispositivo> ConfiguracionDispositivos { get; set; }
        public DbSet<ConfiguracionIntegracion> ConfiguracionIntegraciones { get; set; }
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<Proveedor> Proveedores { get; set; }
        public DbSet<Compra> Compras { get; set; }
        public DbSet<CompraLinea> CompraLineas { get; set; }
        public DbSet<MovimientoInventario> MovimientosInventario { get; set; }
        public DbSet<FacturaAudit> FacturaAudits { get; set; }
        public DbSet<LogAuditoria> LogsAuditoria { get; set; }
        public DbSet<SesionCaja> SesionesCaja { get; set; }

        // Módulo de Sucursales y Almacenes
        public DbSet<Sucursal> Sucursales { get; set; }
        public DbSet<Almacen> Almacenes { get; set; }
        public DbSet<StockAlmacen> StocksAlmacen { get; set; }
        public DbSet<TransferenciaInventario> TransferenciasInventario { get; set; }
        public DbSet<RegistroContribuyente> RegistrosContribuyentes { get; set; }
        public DbSet<CuentaPorCobrar> CuentasPorCobrar { get; set; }
        public DbSet<PagoCuentaPorCobrar> PagosCuentasPorCobrar { get; set; }

        // Fase 2 - Contabilidad
        public DbSet<CuentaContable> CuentasContables { get; set; }
        public DbSet<AsientoContable> AsientosContables { get; set; }
        public DbSet<AsientoContableLinea> AsientosContablesLineas { get; set; }

        // Fase 3 — Contabilidad autónoma: períodos, configuración de mapeo y activos fijos.
        public DbSet<PeriodoContable> PeriodosContables { get; set; }
        public DbSet<ConfiguracionContable> ConfiguracionesContables { get; set; }
        public DbSet<ActivoFijo> ActivosFijos { get; set; }
        public DbSet<DepreciacionMensual> DepreciacionesMensuales { get; set; }

        // Fase 2 - Cotizaciones
        public DbSet<Cotizacion> Cotizaciones { get; set; }
        public DbSet<CotizacionLinea> CotizacionLineas { get; set; }

        // Fase 2 - Cuentas por Pagar
        public DbSet<CuentaPorPagar> CuentasPorPagar { get; set; }
        public DbSet<PagoCuentaPorPagar> PagosCuentasPorPagar { get; set; }

        // AutoDealer Pro - Módulo de Vehículos
        public DbSet<Marca> Marcas { get; set; }
        public DbSet<Modelo> Modelos { get; set; }
        public DbSet<Color> Colores { get; set; }
        public DbSet<Vehiculo> Vehiculos { get; set; }
        public DbSet<VehiculoFoto> VehiculoFotos { get; set; }
        public DbSet<VehiculoDocumento> VehiculoDocumentos { get; set; }
        public DbSet<VehiculoEvento> VehiculoEventos { get; set; }
        public DbSet<ExpedientePlantilla> ExpedientePlantillas { get; set; }
        public DbSet<ExpedientePlantillaToken> ExpedientePlantillaTokens { get; set; }
        public DbSet<VehiculoConsignacion> VehiculoConsignaciones { get; set; }
        public DbSet<VehiculoTradeIn> VehiculoTradeIns { get; set; }
        public DbSet<VehiculoPrecio> VehiculoPrecios { get; set; }
        public DbSet<VehiculoGasto> VehiculoGastos { get; set; }
        public DbSet<VehiculoGestoriaTramite> VehiculoGestoriaTramites { get; set; }
        public DbSet<LeadVehiculo> LeadsVehiculos { get; set; }
        public DbSet<VehiculoTestDrive> VehiculoTestDrives { get; set; }
        public DbSet<VehiculoInspeccion> VehiculoInspecciones { get; set; }
        public DbSet<VehiculoSindicacion> VehiculoSindicaciones { get; set; }
        public DbSet<WhatsAppPlantilla> WhatsAppPlantillas { get; set; }

        // === Módulo de Comisiones (2026-07-23) ===
        public DbSet<ComisionRegla> ComisionReglas { get; set; }
        public DbSet<ComisionCalculo> ComisionCalculos { get; set; }
        public DbSet<ComisionPago> ComisionPagos { get; set; }
        public DbSet<ComisionConfiguracion> ComisionConfiguraciones { get; set; }

        // AutoDealer Pro - KYC del Cliente (expediente documental del cliente)
        public DbSet<ClienteDocumento> ClienteDocumentos { get; set; }
        public DbSet<ClienteNota> ClienteNotas { get; set; }
        public DbSet<ClienteEvento> ClienteEventos { get; set; }

        // AutoDealer Pro - Módulo de Financieras y Solicitudes de Financiamiento
        public DbSet<Financiera> Financieras { get; set; }
        public DbSet<SolicitudFinanciamiento> SolicitudesFinanciamiento { get; set; }
        public DbSet<VehiculoCustodiaRegistro> VehiculoCustodiaRegistros { get; set; }

        // AutoDealer Pro - Módulos Autónomos: Separaciones, Garantías Post-Venta y Gamificación/Metas
        public DbSet<VehiculoSeparacion> VehiculoSeparaciones { get; set; }
        public DbSet<VehiculoGarantia> VehiculoGarantias { get; set; }
        public DbSet<VehiculoGarantiaReclamo> VehiculoGarantiaReclamos { get; set; }
        public DbSet<VendedorMeta> VendedorMetas { get; set; }

        // AutoDealer Pro - Módulo de Tasas de Cambio (BCRD)
        public DbSet<Facturapro.Models.Entities.Currency.TasaCambioHistorico> TasasCambioHistorico { get; set; }

        // AutoDealer Pro - Tablero de Certificación DGII (P0#2-E)
        public DbSet<Facturapro.Models.Entities.DGII.SmokeTestEjecucion> SmokeTestEjecucions { get; set; }
        public DbSet<Facturapro.Models.Entities.DGII.SmokeTestEjecucionDetalle> SmokeTestEjecucionDetalles { get; set; }

        // Portal Web Comercial
        public DbSet<Facturapro.Models.Entities.Portal.ConfiguracionPortal> ConfiguracionPortal { get; set; }
        public DbSet<Facturapro.Models.Entities.Portal.ContactoWeb> ContactosWeb { get; set; }
        public DbSet<Facturapro.Models.Entities.Portal.LeadWeb> LeadsWeb { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuración de FacturaAudit
            modelBuilder.Entity<FacturaAudit>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Accion).IsRequired().HasMaxLength(50);
                entity.Property(e => e.UsuarioId).IsRequired().HasMaxLength(450);
                entity.HasIndex(e => e.FacturaId);
                entity.HasIndex(e => e.Fecha);
            });

            // Configuración de Cliente
            modelBuilder.Entity<Cliente>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Email).HasMaxLength(150);
                entity.Property(e => e.NIF).HasMaxLength(20);
                entity.Property(e => e.RNC).HasMaxLength(11);
                entity.Property(e => e.Apellido).HasMaxLength(30);
                entity.Property(e => e.ProfesionOficio).HasMaxLength(60);
                entity.Property(e => e.Nacionalidad).HasMaxLength(20);
                entity.Property(e => e.RazonSocial).HasMaxLength(50);
                entity.Property(e => e.RegistroMercantil).HasMaxLength(30);
                entity.Property(e => e.NombreRepresentanteLegal).HasMaxLength(50);
                entity.Property(e => e.RNCRepresentanteLegal).HasMaxLength(11);
                entity.Property(e => e.TelefonoRepresentante).HasMaxLength(20);
                entity.Property(e => e.EmailRepresentante).HasMaxLength(150);
                entity.Property(e => e.NumeroLicencia).HasMaxLength(20);
                entity.Property(e => e.RestriccionesLicencia).HasMaxLength(50);
                entity.Property(e => e.NombreContactoEmergencia).HasMaxLength(150);
                entity.Property(e => e.TelefonoContactoEmergencia).HasMaxLength(20);
                entity.Property(e => e.RelacionContactoEmergencia).HasMaxLength(50);
                entity.Property(e => e.NotasRiesgo).HasMaxLength(500);
                entity.Property(e => e.UsuarioAltaId).HasMaxLength(450);
                entity.Property(e => e.UsuarioModificacionId).HasMaxLength(450);
                // Enums como int (default del provider)
                entity.Property(e => e.TipoPersona).HasConversion<int>();
                entity.Property(e => e.EstadoCivil).HasConversion<int?>();
                entity.Property(e => e.Genero).HasConversion<int?>();
                entity.Property(e => e.CategoriaLicencia).HasConversion<int?>();
                entity.Property(e => e.PerfilRiesgo).HasConversion<int?>();

                // Índices (RNC no es único global: una persona puede tener varios perfiles)
                entity.HasIndex(e => e.Email);
                entity.HasIndex(e => e.RNC);
                entity.HasIndex(e => e.TipoPersona);
                entity.HasIndex(e => e.FechaVencimientoLicencia);
                entity.HasIndex(e => e.ListaRiesgo);
            });

            // Configuración de Factura
            modelBuilder.Entity<Factura>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NumeroFactura).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Estado).HasMaxLength(50);
                entity.Property(e => e.EstadoDGII).HasMaxLength(50);
                entity.Property(e => e.eNCF).HasMaxLength(13);
                entity.Property(e => e.TipoECF).HasMaxLength(2);
                entity.HasOne(e => e.Cliente)
                      .WithMany(c => c.Facturas)
                      .HasForeignKey(e => e.ClienteId)
                      .OnDelete(DeleteBehavior.Restrict);
                entity.Property(e => e.Subtotal).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoITBIS).HasColumnType("decimal(18,2)");
                entity.Property(e => e.TotalITBIS).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Total).HasColumnType("decimal(18,2)");
                entity.Property(e => e.TasaCambio).HasColumnType("decimal(18,2)");
                entity.Property(e => e.TotalDOP).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoITBISRetenido).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoISRRetenido).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PorcentajeITBIS).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoEfectivo).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoTarjeta).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoTransferencia).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoCheque).HasColumnType("decimal(18,2)").HasDefaultValue(0);
                entity.Property(e => e.UsuarioId).HasMaxLength(450);
                entity.Property(e => e.NombreVendedor).HasMaxLength(100);

                entity.HasIndex(e => e.NumeroFactura).IsUnique();
                entity.HasIndex(e => e.eNCF).IsUnique();
                entity.HasIndex(e => e.UsuarioId);
                entity.HasIndex(e => e.SesionCajaId);
            });

            // Configuración de FacturaLinea
            modelBuilder.Entity<FacturaLinea>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(500);
                entity.Property(e => e.NombreItem).HasMaxLength(80);
                entity.Property(e => e.UnidadMedida).HasMaxLength(20);
                entity.Property(e => e.PrecioUnitario).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoITBIS).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Subtotal).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Descuento).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoDescuento).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Cantidad).HasPrecision(18, 4);

                entity.HasOne(e => e.Factura)
                      .WithMany(f => f.Lineas)
                      .HasForeignKey(e => e.FacturaId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configuración de RangoNumeracion
            modelBuilder.Entity<RangoNumeracion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TipoECF).IsRequired().HasMaxLength(2);
                entity.Property(e => e.RangoDesde).IsRequired().HasMaxLength(13);
                entity.Property(e => e.RangoHasta).IsRequired().HasMaxLength(13);
                entity.HasIndex(e => new { e.TipoECF, e.Estado });
            });

            // Configuración de ConfiguracionEmpresa
            modelBuilder.Entity<ConfiguracionEmpresa>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.RNCEmisor).IsRequired().HasMaxLength(11);
                entity.Property(e => e.RazonSocialEmisor).IsRequired().HasMaxLength(150);
                entity.Property(e => e.ITBISPorDefecto).HasPrecision(5, 2);
                entity.Property(e => e.MontoVentaMinima).HasPrecision(18, 2);
                entity.Property(e => e.MontoVentaMaxima).HasPrecision(18, 2);
                entity.Property(e => e.MontoCreditoMaximo).HasPrecision(18, 2);
                entity.Property(e => e.MontoMaximoCambio).HasPrecision(18, 2);
                entity.Property(e => e.PorcentajeTraspasoDGII).HasPrecision(5, 2);
                entity.Property(e => e.CostoActoVentaDefecto).HasPrecision(18, 2);
                entity.Property(e => e.CostoCartaRutaDefecto).HasPrecision(18, 2);
                entity.Property(e => e.CostoOtrosGastosLegalesDefecto).HasPrecision(18, 2);
                entity.HasIndex(e => e.RNCEmisor).IsUnique();
            });

            // Configuración de Financiera
            modelBuilder.Entity<Financiera>(entity =>
            {
                entity.Property(e => e.TasaInteresMensualPorDefecto).HasPrecision(5, 2);
                entity.Property(e => e.TasaInteresAnualPorDefecto).HasPrecision(5, 2);
                entity.Property(e => e.PorcentajeFinanciamientoMaximo).HasPrecision(5, 2);
                entity.Property(e => e.PorcentajeInicialMinimo).HasPrecision(5, 2);
            });

            // Configuración de Módulos DMS para evitar ciclos en SQL Server
            modelBuilder.Entity<VehiculoSeparacion>(entity =>
            {
                entity.HasOne(e => e.Vehiculo).WithMany(v => v.Separaciones).HasForeignKey(e => e.VehiculoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Cliente).WithMany().HasForeignKey(e => e.ClienteId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Usuario).WithMany().HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.FacturaVenta).WithMany().HasForeignKey(e => e.FacturaVentaId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<VehiculoGarantia>(entity =>
            {
                entity.HasOne(e => e.Vehiculo).WithMany(v => v.Garantias).HasForeignKey(e => e.VehiculoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Cliente).WithMany().HasForeignKey(e => e.ClienteId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.FacturaVenta).WithMany().HasForeignKey(e => e.FacturaVentaId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.UsuarioEmisor).WithMany().HasForeignKey(e => e.UsuarioEmisorId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<VehiculoGarantiaReclamo>(entity =>
            {
                entity.HasOne(e => e.UsuarioRegistro).WithMany().HasForeignKey(e => e.UsuarioRegistroId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.VehiculoGarantia).WithMany(g => g.Reclamos).HasForeignKey(e => e.VehiculoGarantiaId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<VehiculoCustodiaRegistro>(entity =>
            {
                entity.HasOne(e => e.Vehiculo).WithMany(v => v.RegistrosCustodia).HasForeignKey(e => e.VehiculoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Financiera).WithMany().HasForeignKey(e => e.FinancieraId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Almacen).WithMany().HasForeignKey(e => e.AlmacenId).OnDelete(DeleteBehavior.Restrict);
            });

            // Configuración de Categoria
            modelBuilder.Entity<Categoria>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.Nombre).IsUnique();
            });

            // Actualizar Configuración de Producto para incluir relación con Categoria y código de barras
            modelBuilder.Entity<Producto>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Codigo).HasMaxLength(50);
                entity.Property(e => e.CodigoBarras).HasMaxLength(50);
                entity.Property(e => e.CodigoBarrasImagenUrl).HasMaxLength(500);
                entity.Property(e => e.Ubicacion).HasMaxLength(100);
                entity.Property(e => e.NumeroLote).HasMaxLength(50);
                entity.Property(e => e.UnidadMedida).HasMaxLength(20);
                entity.HasIndex(e => e.Codigo).IsUnique();
                entity.HasIndex(e => e.CodigoBarras).IsUnique();
                entity.Property(e => e.Precio).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PrecioCompra).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Stock).HasColumnType("decimal(18,2)");
                entity.Property(e => e.StockMinimo).HasColumnType("decimal(18,2)");
                entity.Property(e => e.CostoPromedio).HasPrecision(18, 2);
                entity.Property(e => e.PesoPorUnidad).HasPrecision(18, 4);

                entity.HasOne(e => e.Categoria)
                      .WithMany(c => c.Productos)
                      .HasForeignKey(e => e.CategoriaId)
                      .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Proveedor)
                      .WithMany(p => p.Productos)
                      .HasForeignKey(e => e.ProveedorId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            // Configuración de Proveedor
            modelBuilder.Entity<Proveedor>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Documento).HasMaxLength(20);
                entity.Property(e => e.Email).HasMaxLength(150);
                entity.Property(e => e.Telefono).HasMaxLength(50);
                entity.Property(e => e.PersonaContacto).HasMaxLength(100);
                entity.HasIndex(e => e.Nombre).IsUnique();
            });

            // Configuración de Compra
            modelBuilder.Entity<Compra>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NumeroFactura).IsRequired().HasMaxLength(50);
                entity.Property(e => e.SubTotal).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoServicios).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoBienes).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ITBIS).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Descuento).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Total).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoITBISRetenido).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoISRRetenido).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ITBISProporcionalidad).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ITBISCosto).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ITBISPercibido).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ISRPercibido).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ISC).HasColumnType("decimal(18,2)");
                entity.Property(e => e.OtrosImpuestos).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PropinaLegal).HasColumnType("decimal(18,2)");
                entity.HasOne(e => e.Proveedor)
                      .WithMany(p => p.Compras)
                      .HasForeignKey(e => e.ProveedorId)
                      .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.NumeroFactura).IsUnique();
            });

            // Configuración de CompraLinea
            modelBuilder.Entity<CompraLinea>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(200);
                entity.Property(e => e.PrecioUnitario).HasColumnType("decimal(18,2)");
                entity.Property(e => e.DescuentoLinea).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PorcentajeITBIS).HasColumnType("decimal(18,2)");
                entity.Property(e => e.TotalLinea).HasColumnType("decimal(18,2)");
                entity.HasOne(e => e.Compra)
                      .WithMany(c => c.Lineas)
                      .HasForeignKey(e => e.CompraId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Producto)
                      .WithMany()
                      .HasForeignKey(e => e.ProductoId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Configuración de MovimientoInventario
            modelBuilder.Entity<MovimientoInventario>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Motivo).HasMaxLength(500);
                entity.Property(e => e.UsuarioRegistro).HasMaxLength(100);
                entity.Property(e => e.CostoUnitario).HasPrecision(18, 2);
                entity.HasOne(e => e.Producto)
                      .WithMany()
                      .HasForeignKey(e => e.ProductoId)
                      .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Compra)
                      .WithMany()
                      .HasForeignKey(e => e.CompraId)
                      .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Factura)
                      .WithMany()
                      .HasForeignKey(e => e.FacturaId)
                      .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => new { e.ProductoId, e.FechaMovimiento });
            });
            
            // Configuración de LogAuditoria
            modelBuilder.Entity<LogAuditoria>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Usuario).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Modulo).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Accion).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Descripcion).IsRequired();
                entity.HasIndex(e => e.Fecha);
                entity.HasIndex(e => e.Usuario);
                entity.HasIndex(e => e.Modulo);
            });

            // Configuración de ConfiguracionDispositivo
            modelBuilder.Entity<ConfiguracionDispositivo>(entity =>
            {
                entity.HasKey(e => e.Id);
            });

            modelBuilder.Entity<ConfiguracionIntegracion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TasaUSD).HasColumnType("decimal(18,2)");
            });

            // Configuración Módulo Sucursales
            modelBuilder.Entity<Sucursal>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
            });

            modelBuilder.Entity<Almacen>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
                entity.HasOne(d => d.Sucursal)
                    .WithMany(p => p.Almacenes)
                    .HasForeignKey(d => d.SucursalId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<StockAlmacen>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Cantidad).HasColumnType("decimal(18,2)");
                entity.HasOne(d => d.Producto)
                    .WithMany()
                    .HasForeignKey(d => d.ProductoId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(d => d.Almacen)
                    .WithMany(p => p.Stocks)
                    .HasForeignKey(d => d.AlmacenId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => new { e.ProductoId, e.AlmacenId }).IsUnique();
            });

            modelBuilder.Entity<TransferenciaInventario>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Cantidad).HasColumnType("decimal(18,2)");
                entity.HasOne(d => d.AlmacenOrigen)
                    .WithMany()
                    .HasForeignKey(d => d.AlmacenOrigenId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(d => d.AlmacenDestino)
                    .WithMany()
                    .HasForeignKey(d => d.AlmacenDestinoId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(d => d.Producto)
                    .WithMany()
                    .HasForeignKey(d => d.ProductoId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configuración de RegistroContribuyente
            modelBuilder.Entity<RegistroContribuyente>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.RNC).IsRequired().HasMaxLength(20);
                entity.Property(e => e.RazonSocial).HasMaxLength(300);
                entity.Property(e => e.ActividadEconomica).HasMaxLength(300);
                entity.Property(e => e.FechaInicioOperaciones).HasMaxLength(20);
                entity.Property(e => e.Estado).HasMaxLength(20);
                entity.Property(e => e.RegimenPago).HasMaxLength(50);
                entity.HasIndex(e => e.RNC).IsUnique();
            });

            // Configuración de CuentaPorCobrar
            modelBuilder.Entity<CuentaPorCobrar>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NumeroFactura).IsRequired().HasMaxLength(50);
                entity.Property(e => e.MontoOriginal).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoPagado).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Estado).HasMaxLength(20);
                entity.Property(e => e.Notas).HasMaxLength(500);
                entity.HasOne(e => e.Factura)
                    .WithMany()
                    .HasForeignKey(e => e.FacturaId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Cliente)
                    .WithMany()
                    .HasForeignKey(e => e.ClienteId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.ClienteId);
                entity.HasIndex(e => e.Estado);
                entity.HasIndex(e => e.FechaVencimiento);
            });

            // Configuración de PagoCuentaPorCobrar
            modelBuilder.Entity<PagoCuentaPorCobrar>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Monto).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MetodoPago).HasMaxLength(20);
                entity.Property(e => e.NumeroReferencia).HasMaxLength(50);
                entity.Property(e => e.Notas).HasMaxLength(500);
                entity.Property(e => e.UsuarioId).HasMaxLength(450);
                entity.HasOne(e => e.CuentaPorCobrar)
                    .WithMany(c => c.Pagos)
                    .HasForeignKey(e => e.CuentaPorCobrarId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => e.CuentaPorCobrarId);
            });

            // === FASE 2: CONTABILIDAD ===

            // Configuracion de CuentaContable
            modelBuilder.Entity<CuentaContable>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Codigo).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Saldo).HasColumnType("decimal(19,4)");
                entity.Property(e => e.Tipo).HasConversion<int>();
                entity.HasIndex(e => e.Codigo).IsUnique();
                entity.HasOne(e => e.CuentaPadre)
                    .WithMany(e => e.Subcuentas)
                    .HasForeignKey(e => e.CuentaPadreId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.CuentaPadreId);
            });

            // Configuracion de AsientoContable
            modelBuilder.Entity<AsientoContable>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NumeroAsiento).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Concepto).IsRequired().HasMaxLength(500);
                entity.Property(e => e.Tipo).HasConversion<int>();
                entity.Property(e => e.TipoDocumento).HasMaxLength(50);
                entity.Property(e => e.UsuarioId).HasMaxLength(450);
                entity.Property(e => e.TotalDebito).HasColumnType("decimal(19,4)");
                entity.Property(e => e.TotalCredito).HasColumnType("decimal(19,4)");
                entity.HasIndex(e => e.Fecha);
                entity.HasIndex(e => e.Tipo);
            });

            // Configuracion de AsientoContableLinea
            modelBuilder.Entity<AsientoContableLinea>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Descripcion).HasMaxLength(500);
                entity.Property(e => e.Debito).HasColumnType("decimal(19,4)");
                entity.Property(e => e.Credito).HasColumnType("decimal(19,4)");
                entity.HasOne(e => e.AsientoContable)
                    .WithMany(a => a.Lineas)
                    .HasForeignKey(e => e.AsientoContableId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.CuentaContable)
                    .WithMany()
                    .HasForeignKey(e => e.CuentaContableId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.AsientoContableId);
                entity.HasIndex(e => e.CuentaContableId);
            });

            // === FASE 3: PERÍODOS CONTABLES + CONFIGURACIÓN + ACTIVOS FIJOS ===

            modelBuilder.Entity<PeriodoContable>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => new { e.Anio, e.Mes }).IsUnique();
                entity.Property(e => e.MotivoCierre).HasMaxLength(500);
                entity.Property(e => e.UsuarioCierreId).HasMaxLength(450);
            });

            modelBuilder.Entity<ConfiguracionContable>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.TipoAsiento).IsUnique();
                entity.HasOne(e => e.CuentaContable)
                    .WithMany()
                    .HasForeignKey(e => e.CuentaContableId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.Property(e => e.TipoAsiento).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Descripcion).HasMaxLength(200);
                entity.Property(e => e.ModificadoPorId).HasMaxLength(450);
            });

            modelBuilder.Entity<ActivoFijo>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Codigo).IsUnique().HasFilter("[Codigo] IS NOT NULL");
                entity.HasOne(e => e.Vehiculo)
                    .WithMany()
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.CuentaActivo)
                    .WithMany()
                    .HasForeignKey(e => e.CuentaActivoId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.CuentaDepreciacionAcumulada)
                    .WithMany()
                    .HasForeignKey(e => e.CuentaDepreciacionAcumuladaId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.CuentaGastoDepreciacion)
                    .WithMany()
                    .HasForeignKey(e => e.CuentaGastoDepreciacionId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.Property(e => e.CostoAdquisicion).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ValorResidual).HasColumnType("decimal(18,2)");
            });

            modelBuilder.Entity<DepreciacionMensual>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => new { e.ActivoFijoId, e.Anio, e.Mes }).IsUnique();
                entity.HasOne(e => e.ActivoFijo)
                    .WithMany(a => a.Depreciaciones)
                    .HasForeignKey(e => e.ActivoFijoId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.AsientoContable)
                    .WithMany()
                    .HasForeignKey(e => e.AsientoContableId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.Property(e => e.MontoDepreciado).HasColumnType("decimal(18,2)");
                entity.Property(e => e.DepreciacionAcumulada).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ValorEnLibros).HasColumnType("decimal(18,2)");
            });

            // === FASE 2: COTIZACIONES ===

            // Configuracion de Cotizacion
            modelBuilder.Entity<Cotizacion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NumeroCotizacion).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Estado).HasMaxLength(50);
                entity.Property(e => e.Moneda).HasMaxLength(10);
                entity.Property(e => e.Notas).HasMaxLength(500);
                entity.Property(e => e.UsuarioId).HasMaxLength(450);
                entity.Property(e => e.Subtotal).HasColumnType("decimal(19,4)");
                entity.Property(e => e.MontoITBIS).HasColumnType("decimal(19,4)");
                entity.Property(e => e.Total).HasColumnType("decimal(19,4)");
                entity.Property(e => e.TasaCambio).HasColumnType("decimal(18,6)");
                entity.Property(e => e.TotalDOP).HasColumnType("decimal(19,4)");
                entity.HasOne(e => e.Cliente)
                    .WithMany()
                    .HasForeignKey(e => e.ClienteId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Factura)
                    .WithMany()
                    .HasForeignKey(e => e.FacturaId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => e.NumeroCotizacion).IsUnique();
                entity.HasIndex(e => e.ClienteId);
                entity.HasIndex(e => e.FacturaId);
            });

            // Configuracion de CotizacionLinea
            modelBuilder.Entity<CotizacionLinea>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(500);
                entity.Property(e => e.Cantidad).HasColumnType("decimal(19,4)");
                entity.Property(e => e.PrecioUnitario).HasColumnType("decimal(19,4)");
                entity.Property(e => e.Descuento).HasColumnType("decimal(19,4)");
                entity.Property(e => e.Subtotal).HasColumnType("decimal(19,4)");
                entity.Property(e => e.MontoITBIS).HasColumnType("decimal(19,4)");
                entity.HasOne(e => e.Cotizacion)
                    .WithMany(c => c.Lineas)
                    .HasForeignKey(e => e.CotizacionId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Producto)
                    .WithMany()
                    .HasForeignKey(e => e.ProductoId)
                    .OnDelete(DeleteBehavior.SetNull); // Si se borra el producto, no se borran las cotizaciones
                entity.HasIndex(e => e.CotizacionId);
                entity.HasIndex(e => e.ProductoId);
            });

            // === FASE 2: CUENTAS POR PAGAR ===

            // Configuracion de CuentaPorPagar
            modelBuilder.Entity<CuentaPorPagar>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NumeroFactura).IsRequired().HasMaxLength(50);
                entity.Property(e => e.MontoOriginal).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MontoPagado).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Estado).HasMaxLength(20);
                entity.Property(e => e.Notas).HasMaxLength(500);
                entity.HasOne(e => e.Compra)
                    .WithMany()
                    .HasForeignKey(e => e.CompraId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Proveedor)
                    .WithMany()
                    .HasForeignKey(e => e.ProveedorId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.ProveedorId);
                entity.HasIndex(e => e.Estado);
                entity.HasIndex(e => e.FechaVencimiento);
            });

            // Configuracion de PagoCuentaPorPagar
            modelBuilder.Entity<PagoCuentaPorPagar>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Monto).HasColumnType("decimal(18,2)");
                entity.Property(e => e.MetodoPago).HasMaxLength(20);
                entity.Property(e => e.NumeroReferencia).HasMaxLength(50);
                entity.Property(e => e.Notas).HasMaxLength(500);
                entity.Property(e => e.UsuarioId).HasMaxLength(450);
                entity.HasOne(e => e.CuentaPorPagar)
                    .WithMany(c => c.Pagos)
                    .HasForeignKey(e => e.CuentaPorPagarId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => e.CuentaPorPagarId);
            });

            // === AutoDealer Pro - MÓDULO DE VEHÍCULOS ===

            // Marca
            modelBuilder.Entity<Marca>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
                entity.Property(e => e.PaisOrigen).HasMaxLength(80);
                entity.Property(e => e.LogoUrl).HasMaxLength(500);
                entity.HasIndex(e => e.Nombre).IsUnique();
                entity.HasIndex(e => e.Activo);
            });

            // Modelo
            modelBuilder.Entity<Modelo>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
                entity.HasOne(e => e.Marca)
                    .WithMany(m => m.Modelos)
                    .HasForeignKey(e => e.MarcaId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.CategoriaVehiculo)
                    .WithMany()
                    .HasForeignKey(e => e.CategoriaVehiculoId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => new { e.MarcaId, e.Nombre }).IsUnique();
                entity.HasIndex(e => e.Activo);
            });

            // Color
            modelBuilder.Entity<Color>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(50);
                entity.Property(e => e.CodigoHex).HasMaxLength(7);
                entity.HasIndex(e => e.Nombre).IsUnique();
            });

            // Vehiculo
            modelBuilder.Entity<Vehiculo>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.VIN).IsRequired().HasMaxLength(17);
                entity.Property(e => e.Placa).HasMaxLength(15);
                entity.Property(e => e.NumeroMotor).HasMaxLength(50);
                entity.Property(e => e.NumeroChasis).HasMaxLength(50);
                entity.Property(e => e.Cilindrada).HasMaxLength(20);
                entity.Property(e => e.Transmision).HasMaxLength(30);
                entity.Property(e => e.Combustible).HasMaxLength(30);
                entity.Property(e => e.Traccion).HasMaxLength(20);
                entity.Property(e => e.Condicion).HasMaxLength(20);
                entity.Property(e => e.Origen).HasMaxLength(20);
                entity.Property(e => e.Fila).HasMaxLength(10);
                entity.Property(e => e.Posicion).HasMaxLength(10);
                entity.Property(e => e.Estado).HasMaxLength(20);
                entity.Property(e => e.PrecioCompra).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PrecioLista).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PrecioVentaPublico).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PrecioPromocion).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PorcentajeComisionVendedor).HasColumnType("decimal(5,2)");
                entity.Property(e => e.UsuarioRecibioId).HasMaxLength(450);

                // Relaciones
                entity.HasOne(e => e.Marca)
                    .WithMany(m => m.Vehiculos)
                    .HasForeignKey(e => e.MarcaId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Modelo)
                    .WithMany(m => m.Vehiculos)
                    .HasForeignKey(e => e.ModeloId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Color)
                    .WithMany(c => c.Vehiculos)
                    .HasForeignKey(e => e.ColorId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.CategoriaVehiculo)
                    .WithMany()
                    .HasForeignKey(e => e.CategoriaVehiculoId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Proveedor)
                    .WithMany()
                    .HasForeignKey(e => e.ProveedorId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.ClientePropietario)
                    .WithMany()
                    .HasForeignKey(e => e.ClientePropietarioId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Sucursal)
                    .WithMany()
                    .HasForeignKey(e => e.SucursalId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Almacen)
                    .WithMany()
                    .HasForeignKey(e => e.AlmacenId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.UsuarioRecibio)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioRecibioId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.FacturaVenta)
                    .WithMany()
                    .HasForeignKey(e => e.FacturaVentaId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.CotizacionReserva)
                    .WithMany()
                    .HasForeignKey(e => e.CotizacionReservaId)
                    .OnDelete(DeleteBehavior.SetNull);

                // Índices
                entity.HasIndex(e => e.VIN).IsUnique();
                entity.HasIndex(e => e.Placa);
                entity.HasIndex(e => e.Estado);
                entity.HasIndex(e => e.AlmacenId);
                entity.HasIndex(e => e.SucursalId);
                entity.HasIndex(e => new { e.MarcaId, e.ModeloId });
                entity.HasIndex(e => e.FechaIngreso);
                entity.HasIndex(e => e.Activo);
            });

            // VehiculoFoto
            modelBuilder.Entity<VehiculoFoto>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.RutaArchivo).IsRequired().HasMaxLength(500);
                entity.Property(e => e.NombreOriginal).HasMaxLength(200);
                entity.Property(e => e.TipoMime).HasMaxLength(50);
                entity.Property(e => e.Descripcion).HasMaxLength(200);
                entity.Property(e => e.SubidoPorId).HasMaxLength(450);
                entity.HasOne(e => e.Vehiculo)
                    .WithMany(v => v.Fotos)
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.SubidoPor)
                    .WithMany()
                    .HasForeignKey(e => e.SubidoPorId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => e.VehiculoId);
                entity.HasIndex(e => new { e.VehiculoId, e.Orden });
            });

            // VehiculoDocumento
            modelBuilder.Entity<VehiculoDocumento>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TipoDocumento).IsRequired().HasMaxLength(30);
                entity.Property(e => e.NombreArchivo).IsRequired().HasMaxLength(200);
                entity.Property(e => e.RutaArchivo).IsRequired().HasMaxLength(500);
                entity.Property(e => e.TipoMime).HasMaxLength(50);
                entity.Property(e => e.Notas).HasMaxLength(500);
                entity.Property(e => e.SubidoPorId).HasMaxLength(450);
                entity.HasOne(e => e.Vehiculo)
                    .WithMany(v => v.Documentos)
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.SubidoPor)
                    .WithMany()
                    .HasForeignKey(e => e.SubidoPorId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => e.VehiculoId);
                entity.HasIndex(e => e.TipoDocumento);
            });

            // VehiculoEvento (timeline append-only)
            modelBuilder.Entity<VehiculoEvento>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TipoEvento).IsRequired().HasMaxLength(40);
                entity.Property(e => e.EstadoAnterior).HasMaxLength(20);
                entity.Property(e => e.EstadoNuevo).HasMaxLength(20);
                entity.Property(e => e.Descripcion).HasMaxLength(2000);
                entity.Property(e => e.MetadataJson).HasColumnType("nvarchar(max)");
                entity.Property(e => e.UsuarioId).HasMaxLength(450);
                entity.HasOne(e => e.Vehiculo)
                    .WithMany(v => v.Eventos)
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.PatioAnterior)
                    .WithMany()
                    .HasForeignKey(e => e.PatioAnteriorId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.PatioNuevo)
                    .WithMany()
                    .HasForeignKey(e => e.PatioNuevoId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => new { e.VehiculoId, e.Fecha });
                entity.HasIndex(e => e.TipoEvento);
            });

            // VehiculoConsignacion (1:1)
            modelBuilder.Entity<VehiculoConsignacion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ComisionConsignatarioPorcentaje).HasColumnType("decimal(5,2)");
                entity.Property(e => e.PrecioMinimoVenta).HasColumnType("decimal(18,2)");
                entity.Property(e => e.EstadoConsignacion).HasMaxLength(20);
                entity.Property(e => e.ContratoPath).HasMaxLength(500);
                entity.Property(e => e.NotasAcuerdo).HasMaxLength(2000);
                entity.HasOne(e => e.Vehiculo)
                    .WithOne(v => v.Consignacion)
                    .HasForeignKey<VehiculoConsignacion>(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.ProveedorConsignatario)
                    .WithMany()
                    .HasForeignKey(e => e.ProveedorConsignatarioId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.VehiculoId).IsUnique();
                entity.HasIndex(e => e.EstadoConsignacion);
            });

            // VehiculoTradeIn (1:1)
            modelBuilder.Entity<VehiculoTradeIn>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.VehiculoEntregadoVIN).HasMaxLength(17);
                entity.Property(e => e.VehiculoEntregadoDescripcion).HasMaxLength(500);
                entity.Property(e => e.ValoracionTradeIn).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Notas).HasMaxLength(1000);
                entity.HasOne(e => e.Vehiculo)
                    .WithOne(v => v.TradeIn)
                    .HasForeignKey<VehiculoTradeIn>(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.ClienteOrigen)
                    .WithMany()
                    .HasForeignKey(e => e.ClienteOrigenId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.AplicadoAVehiculoNuevo)
                    .WithMany()
                    .HasForeignKey(e => e.AplicadoAVehiculoNuevoId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.VehiculoId).IsUnique();
                entity.HasIndex(e => e.ClienteOrigenId);
            });

            // VehiculoPrecio (histórico)
            modelBuilder.Entity<VehiculoPrecio>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TipoPrecio).IsRequired().HasMaxLength(20);
                entity.Property(e => e.PrecioAnterior).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PrecioNuevo).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Motivo).HasMaxLength(500);
                entity.Property(e => e.UsuarioId).HasMaxLength(450);
                entity.HasOne(e => e.Vehiculo)
                    .WithMany(v => v.HistorialPrecios)
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => new { e.VehiculoId, e.FechaCambio });
                entity.HasIndex(e => e.TipoPrecio);
            });

            // Relación VehiculoDocumento.Cliente (vincula documento de venta al comprador)
            modelBuilder.Entity<VehiculoDocumento>(entity =>
            {
                entity.HasOne(e => e.Cliente)
                    .WithMany()
                    .HasForeignKey(e => e.ClienteId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => e.ClienteId);
            });

            // === KYC DEL CLIENTE — EXPEDIENTE DOCUMENTAL ===

            modelBuilder.Entity<ClienteDocumento>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NombreArchivo).IsRequired().HasMaxLength(255);
                entity.Property(e => e.RutaArchivo).IsRequired().HasMaxLength(500);
                entity.Property(e => e.TipoMime).HasMaxLength(100);
                entity.Property(e => e.Notas).HasMaxLength(500);
                entity.Property(e => e.SubidoPorId).HasMaxLength(450);
                entity.Property(e => e.TipoDocumento).HasConversion<int>();
                entity.Property(e => e.Estado).HasConversion<int>();
                entity.HasOne(e => e.Cliente)
                    .WithMany(c => c.Documentos)
                    .HasForeignKey(e => e.ClienteId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.SubidoPor)
                    .WithMany()
                    .HasForeignKey(e => e.SubidoPorId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => new { e.ClienteId, e.TipoDocumento });
                entity.HasIndex(e => e.FechaVencimiento);
            });

            modelBuilder.Entity<ClienteNota>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Tipo).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(2000);
                entity.Property(e => e.UsuarioId).HasMaxLength(450);
                entity.HasOne(e => e.Cliente)
                    .WithMany(c => c.Notas)
                    .HasForeignKey(e => e.ClienteId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => new { e.ClienteId, e.Fecha });
            });

            modelBuilder.Entity<ClienteEvento>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TipoEvento).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(2000);
                entity.Property(e => e.UsuarioId).HasMaxLength(450);
                entity.HasOne(e => e.Cliente)
                    .WithMany(c => c.Eventos)
                    .HasForeignKey(e => e.ClienteId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => new { e.ClienteId, e.Fecha });
                entity.HasIndex(e => e.TipoEvento);
            });

            // Relación Cliente.TipoCliente (se persiste como int en columna existente)
            // Ya manejada por convención de EF al detectar la propiedad en Cliente.cs

            // Relación FacturaLinea.VehiculoId
            modelBuilder.Entity<FacturaLinea>(entity =>
            {
                entity.HasOne(e => e.Vehiculo)
                    .WithMany()
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => e.VehiculoId);
            });

            // Relación CotizacionLinea.VehiculoId
            modelBuilder.Entity<CotizacionLinea>(entity =>
            {
                entity.HasOne(e => e.Vehiculo)
                    .WithMany()
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => e.VehiculoId);
            });

            // ====================================================================
            // MÓDULO COMISIONES (2026-07-23)
            // ====================================================================

            modelBuilder.Entity<ComisionRegla>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.UsuarioId).IsRequired().HasMaxLength(450);
                entity.Property(e => e.Porcentaje).HasColumnType("decimal(5,2)").IsRequired();
                entity.Property(e => e.Notas).HasMaxLength(500);
                entity.Property(e => e.CreadoPorId).HasMaxLength(450);
                entity.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.CreadoPor)
                    .WithMany()
                    .HasForeignKey(e => e.CreadoPorId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => new { e.UsuarioId, e.VigenteDesde });
                entity.HasIndex(e => e.Activo);
            });

            modelBuilder.Entity<ComisionCalculo>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.VendedorUsuarioId).IsRequired().HasMaxLength(450);
                entity.Property(e => e.PrecioBase).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(e => e.PorcentajeAplicado).HasColumnType("decimal(5,2)").IsRequired();
                entity.Property(e => e.MontoComision).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(e => e.DetalleCalculo).HasMaxLength(200);
                entity.Property(e => e.MotivoCancelacion).HasMaxLength(500);
                entity.Property(e => e.CalculadoPorId).HasMaxLength(450);
                entity.HasOne(e => e.Factura)
                    .WithMany()
                    .HasForeignKey(e => e.FacturaId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Vehiculo)
                    .WithMany()
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Vendedor)
                    .WithMany()
                    .HasForeignKey(e => e.VendedorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.ComisionPago)
                    .WithMany(p => p.Comisiones)
                    .HasForeignKey(e => e.ComisionPagoId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => e.FacturaId);
                entity.HasIndex(e => new { e.VendedorUsuarioId, e.Estado });
                entity.HasIndex(e => e.FechaCalculo);
            });

            modelBuilder.Entity<ComisionPago>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MontoTotal).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(e => e.MetodoPago).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Referencia).HasMaxLength(200);
                entity.Property(e => e.Notas).HasMaxLength(1000);
                entity.Property(e => e.PagadoPorId).IsRequired().HasMaxLength(450);
                entity.Property(e => e.VendedorUsuarioId).IsRequired().HasMaxLength(450);
                entity.HasOne(e => e.PagadoPor)
                    .WithMany()
                    .HasForeignKey(e => e.PagadoPorId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Vendedor)
                    .WithMany()
                    .HasForeignKey(e => e.VendedorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.FechaPago);
                entity.HasIndex(e => e.VendedorUsuarioId);
            });

            modelBuilder.Entity<ComisionConfiguracion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.PorcentajeDefault).HasColumnType("decimal(5,2)").IsRequired();
                entity.Property(e => e.MonedaBase).IsRequired().HasMaxLength(10);
                entity.Property(e => e.ModificadoPorId).HasMaxLength(450);
            });

            // === P0#2-E: Tablero de Certificación DGII ===
            modelBuilder.Entity<SmokeTestEjecucion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Ambiente).IsRequired().HasMaxLength(20);
                entity.Property(e => e.UsuarioId).HasMaxLength(450);
                entity.Property(e => e.Notas).HasMaxLength(500);
                entity.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => e.FechaInicio);
                entity.HasIndex(e => e.Ambiente);
            });

            modelBuilder.Entity<SmokeTestEjecucionDetalle>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TipoECF).IsRequired().HasMaxLength(10);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Descripcion).HasMaxLength(500);
                entity.Property(e => e.TrackId).HasMaxLength(100);
                entity.Property(e => e.ENCF).HasMaxLength(20);
                entity.Property(e => e.Error).HasMaxLength(1000);
                entity.HasOne(e => e.Ejecucion)
                    .WithMany(p => p.Detalles)
                    .HasForeignKey(e => e.SmokeTestEjecucionId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => new { e.SmokeTestEjecucionId, e.TipoECF });
            });

            // AutoDealer Pro - VehiculoGasto (Landed Cost & Detailing)
            modelBuilder.Entity<VehiculoGasto>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TipoGasto).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Concepto).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Monto).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(e => e.Moneda).IsRequired().HasMaxLength(10);
                entity.Property(e => e.TasaCambio).HasColumnType("decimal(18,4)");
                entity.Property(e => e.MontoDOP).HasColumnType("decimal(18,2)");
                entity.Property(e => e.TallerOTercero).HasMaxLength(150);
                entity.Property(e => e.NumeroFacturaNCF).HasMaxLength(50);
                entity.Property(e => e.ComprobanteUrl).HasMaxLength(500);
                entity.Property(e => e.Notas).HasMaxLength(1000);
                entity.Property(e => e.UsuarioRegistroId).HasMaxLength(450);

                entity.HasOne(e => e.Vehiculo)
                    .WithMany(v => v.Gastos)
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Proveedor)
                    .WithMany()
                    .HasForeignKey(e => e.ProveedorId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.Property(e => e.UsuarioRegistroId).HasMaxLength(450);

                entity.HasOne(e => e.Vehiculo)
                    .WithMany(v => v.Gastos)
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Proveedor)
                    .WithMany()
                    .HasForeignKey(e => e.ProveedorId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(e => e.UsuarioRegistro)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioRegistroId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.VehiculoId);
                entity.HasIndex(e => e.TipoGasto);
                entity.HasIndex(e => e.FechaGasto);
            });

            // AutoDealer Pro - VehiculoGestoriaTramite (DGII Gestoría)
            modelBuilder.Entity<VehiculoGestoriaTramite>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TipoTramite).IsRequired().HasMaxLength(50);
                entity.Property(e => e.EstadoTramite).IsRequired().HasMaxLength(30);
                entity.Property(e => e.NumeroReciboDGII).HasMaxLength(50);
                entity.Property(e => e.MontoImpuestoDGII).HasColumnType("decimal(18,2)");
                entity.Property(e => e.HonorariosGestoria).HasColumnType("decimal(18,2)");
                entity.Property(e => e.GestorResponsable).HasMaxLength(100);
                entity.Property(e => e.AgenciaDGII).HasMaxLength(100);
                entity.Property(e => e.MatriculaNuevaUrl).HasMaxLength(500);
                entity.Property(e => e.Notas).HasMaxLength(1000);
                entity.Property(e => e.UsuarioRegistroId).HasMaxLength(450);

                entity.HasOne(e => e.Vehiculo)
                    .WithMany(v => v.TramitesGestoria)
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Cliente)
                    .WithMany()
                    .HasForeignKey(e => e.ClienteId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(e => e.UsuarioRegistro)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioRegistroId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.VehiculoId);
                entity.HasIndex(e => e.TipoTramite);
                entity.HasIndex(e => e.EstadoTramite);
                entity.HasIndex(e => e.FechaInicio);
            });

            // AutoDealer Pro - LeadVehiculo (CRM Automotriz)
            modelBuilder.Entity<LeadVehiculo>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Apellido).HasMaxLength(100);
                entity.Property(e => e.Telefono).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Email).HasMaxLength(150);
                entity.Property(e => e.RncCedula).HasMaxLength(20);
                entity.Property(e => e.CanalOrigen).IsRequired().HasMaxLength(50);
                entity.Property(e => e.EtapaPipeline).IsRequired().HasMaxLength(30);
                entity.Property(e => e.MarcaInteres).HasMaxLength(100);
                entity.Property(e => e.ModeloInteres).HasMaxLength(100);
                entity.Property(e => e.PresupuestoMaximo).HasColumnType("decimal(18,2)");
                entity.Property(e => e.VendedorAsignadoId).HasMaxLength(450);
                entity.Property(e => e.MotivoPerdida).HasMaxLength(500);
                entity.Property(e => e.Notas).HasMaxLength(1000);
                entity.Property(e => e.ProximaAccionDetalle).HasMaxLength(250);

                entity.HasOne(e => e.VehiculoInteres)
                    .WithMany(v => v.LeadsAsociados)
                    .HasForeignKey(e => e.VehiculoInteresId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(e => e.VendedorAsignado)
                    .WithMany()
                    .HasForeignKey(e => e.VendedorAsignadoId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(e => e.ClienteConvertido)
                    .WithMany()
                    .HasForeignKey(e => e.ClienteConvertidoId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.EtapaPipeline);
                entity.HasIndex(e => e.CanalOrigen);
                entity.HasIndex(e => e.FechaCreacion);
                entity.HasIndex(e => e.VendedorAsignadoId);
            });

            // AutoDealer Pro - VehiculoTestDrive (Pruebas de Manejo)
            modelBuilder.Entity<VehiculoTestDrive>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NombreConductor).IsRequired().HasMaxLength(150);
                entity.Property(e => e.NumeroLicencia).IsRequired().HasMaxLength(30);
                entity.Property(e => e.FotoLicenciaUrl).HasMaxLength(500);
                entity.Property(e => e.NivelCombustibleInicial).HasMaxLength(20);
                entity.Property(e => e.VendedorAcompananteId).HasMaxLength(450);
                entity.Property(e => e.Estado).IsRequired().HasMaxLength(30);
                entity.Property(e => e.Observaciones).HasMaxLength(1000);
                entity.Property(e => e.CartaResponsabilidadFirmadaUrl).HasMaxLength(500);

                entity.HasOne(e => e.Vehiculo)
                    .WithMany(v => v.TestDrives)
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Lead)
                    .WithMany()
                    .HasForeignKey(e => e.LeadId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(e => e.Cliente)
                    .WithMany()
                    .HasForeignKey(e => e.ClienteId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(e => e.VendedorAcompanante)
                    .WithMany()
                    .HasForeignKey(e => e.VendedorAcompananteId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.VehiculoId);
                entity.HasIndex(e => e.Estado);
                entity.HasIndex(e => e.FechaHoraInicio);
            });

            // AutoDealer Pro - VehiculoInspeccion (Inspección y Daños SVG)
            modelBuilder.Entity<VehiculoInspeccion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TipoInspeccion).IsRequired().HasMaxLength(50);
                entity.Property(e => e.NivelCombustible).HasMaxLength(20);
                entity.Property(e => e.BateriaEstado).HasMaxLength(30);
                entity.Property(e => e.NeumaticosEstado).HasMaxLength(30);
                entity.Property(e => e.ResultadoAprobacion).IsRequired().HasMaxLength(30);
                entity.Property(e => e.ObservacionesGenerales).HasMaxLength(1000);
                entity.Property(e => e.InspectorUsuarioId).HasMaxLength(450);

                entity.HasOne(e => e.Vehiculo)
                    .WithMany(v => v.Inspecciones)
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.InspectorUsuario)
                    .WithMany()
                    .HasForeignKey(e => e.InspectorUsuarioId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.VehiculoId);
                entity.HasIndex(e => e.TipoInspeccion);
                entity.HasIndex(e => e.FechaInspeccion);
                entity.HasIndex(e => e.ResultadoAprobacion);
            });

            // AutoDealer Pro - VehiculoSindicacion (Multicanal)
            modelBuilder.Entity<VehiculoSindicacion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Portal).IsRequired().HasMaxLength(50);
                entity.Property(e => e.EstadoPublicacion).IsRequired().HasMaxLength(30);
                entity.Property(e => e.UrlPublicacionExterna).HasMaxLength(500);
                entity.Property(e => e.IdPublicacionExterna).HasMaxLength(100);
                entity.Property(e => e.MensajeRespuestaApi).HasMaxLength(500);
                entity.Property(e => e.PrecioPublicado).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Moneda).IsRequired().HasMaxLength(10);

                entity.HasOne(e => e.Vehiculo)
                    .WithMany(v => v.Sindicaciones)
                    .HasForeignKey(e => e.VehiculoId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => new { e.VehiculoId, e.Portal }).IsUnique();
                entity.HasIndex(e => e.Portal);
                entity.HasIndex(e => e.EstadoPublicacion);
            });

            // AutoDealer Pro - WhatsAppPlantilla
            modelBuilder.Entity<WhatsAppPlantilla>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Codigo).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Categoria).IsRequired().HasMaxLength(50);
                entity.Property(e => e.VariablesDisponibles).HasMaxLength(200);

                entity.HasIndex(e => e.Codigo).IsUnique();

                // Plantillas iniciales predeterminadas para dealers
                entity.HasData(
                    new WhatsAppPlantilla
                    {
                        Id = 1,
                        Codigo = CodigosPlantillasWhatsApp.BienvenidaLead,
                        Nombre = "Bienvenida a Nuevo Prospecto (Lead)",
                        Categoria = "CRM",
                        ContenidoMensaje = "¡Hola {NombreCliente}! 👋 Gracias por tu interés en nuestro {Marca} {Modelo} {Anio} en AutoDealer Pro. 🚗✨ El precio es de {Precio}. ¿Te gustaría agendar una prueba de manejo o recibir fotos en detalle?",
                        VariablesDisponibles = "{NombreCliente}, {Marca}, {Modelo}, {Anio}, {Precio}, {Vendedor}, {LinkPortal}"
                    },
                    new WhatsAppPlantilla
                    {
                        Id = 2,
                        Codigo = CodigosPlantillasWhatsApp.ConfirmacionTestDrive,
                        Nombre = "Confirmación de Prueba de Manejo (Test Drive)",
                        Categoria = "CRM",
                        ContenidoMensaje = "Estimado/a {NombreCliente}, confirmamos tu Test Drive para el {Marca} {Modelo} {Anio}. 🏎️ Te esperamos en nuestro showroom. Tu asesor {Vendedor} estará listo para acompañarte. 📍 ¡Trae tu licencia vigente!",
                        VariablesDisponibles = "{NombreCliente}, {Marca}, {Modelo}, {Anio}, {Vendedor}, {TelefonoDealer}"
                    },
                    new WhatsAppPlantilla
                    {
                        Id = 3,
                        Codigo = CodigosPlantillasWhatsApp.FelicidadesEntrega,
                        Nombre = "Felicidades por Entrega de Vehículo",
                        Categoria = "Ventas",
                        ContenidoMensaje = "🎉 ¡Felicidades {NombreCliente}! Hoy te llevas a casa tu nuevo {Marca} {Modelo} {Anio}. 🚘 Disfruta cada kilómetro con la garantía y respaldo de AutoDealer Pro. ¡Estamos a tu orden para tus mantenimientos!",
                        VariablesDisponibles = "{NombreCliente}, {Marca}, {Modelo}, {Anio}, {Vendedor}"
                    },
                    new WhatsAppPlantilla
                    {
                        Id = 4,
                        Codigo = CodigosPlantillasWhatsApp.RecordatorioMarbeteMantenimiento,
                        Nombre = "Aviso de Mantenimiento / Renovación Marbete",
                        Categoria = "PostVenta",
                        ContenidoMensaje = "Hola {NombreCliente}, te saludamos de AutoDealer Pro. Te recordamos que tu {Marca} {Modelo} está próximo a su servicio preventivo / renovación de marbete DGII. 📋 Contáctanos para agendar tu cita.",
                        VariablesDisponibles = "{NombreCliente}, {Marca}, {Modelo}, {TelefonoDealer}"
                    }
                );
            });
        }
    }
}
