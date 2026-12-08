using Facturapro.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Facturapro.Controllers
{
    /// <summary>
    /// Centro de Ayuda del sistema.
    /// Muestra tarjetas con la funcionalidad de cada módulo,
    /// con búsqueda, filtros por categoría y guías paso a paso.
    /// </summary>
    [Authorize]
    public class AyudaController : Controller
    {
        private readonly ILogger<AyudaController> _logger;

        public AyudaController(ILogger<AyudaController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Catálogo principal de ayuda.
        /// </summary>
        /// <param name="buscar">Texto de búsqueda (título, descripción, etiquetas).</param>
        /// <param name="categoria">Slug de la categoría para filtrar.</param>
        public IActionResult Index(string? buscar, string? categoria)
        {
            var todasTarjetas = ObtenerTarjetas();
            var tarjetasFiltradas = todasTarjetas;

            // Filtrar por categoría
            if (!string.IsNullOrWhiteSpace(categoria) && categoria != "todas")
            {
                tarjetasFiltradas = tarjetasFiltradas.Where(t =>
                    t.CategoriaSlug.Equals(categoria, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            // Filtrar por búsqueda
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var termino = buscar.Trim().ToLowerInvariant();
                tarjetasFiltradas = tarjetasFiltradas.Where(t =>
                    t.Titulo.ToLowerInvariant().Contains(termino) ||
                    t.DescripcionCorta.ToLowerInvariant().Contains(termino) ||
                    t.Categoria.ToLowerInvariant().Contains(termino) ||
                    t.Etiquetas.Any(e => e.ToLowerInvariant().Contains(termino))
                ).ToList();
            }

            var categorias = ObtenerCategorias(todasTarjetas);

            var viewModel = new AyudaViewModel
            {
                Tarjetas = tarjetasFiltradas,
                Categorias = categorias,
                BusquedaActual = buscar,
                CategoriaActual = categoria ?? "todas"
            };

            return View(viewModel);
        }

        /// <summary>
        /// Detalle de una tarjeta de ayuda.
        /// </summary>
        /// <param name="id">Id de la tarjeta.</param>
        public IActionResult Detalle(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return RedirectToAction(nameof(Index));

            var tarjeta = ObtenerTarjetas()
                .FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

            if (tarjeta == null)
                return RedirectToAction(nameof(Index));

            return View(tarjeta);
        }

        // ----------------------------------------------------------------
        // Datos del catálogo de ayuda.
        // ----------------------------------------------------------------

        private List<AyudaCategoriaViewModel> ObtenerCategorias(List<AyudaTarjetaViewModel> tarjetas)
        {
            var baseCategorias = new List<(string Nombre, string Slug, string Icono, string Color)>
            {
                ("Todas", "todas", "ri-apps-2-line", "primary"),
                ("Vehículos", "vehiculos", "ri-car-line", "purple"),
                ("Financiamiento", "financiamiento", "ri-bank-line", "teal"),
                ("Expedientes", "expedientes", "ri-folder-shield-2-line", "purple"),
                ("Facturación", "facturacion", "ri-file-list-3-line", "success"),
                ("Punto de Venta", "pos", "ri-store-2-line", "warning"),
                ("Inventario", "inventario", "ri-box-3-line", "info"),
                ("Clientes", "clientes", "ri-user-star-line", "danger"),
                ("Cuentas", "cuentas", "ri-bank-card-line", "secondary"),
                ("Reportes", "reportes", "ri-bar-chart-2-line", "dark"),
                ("DGII", "dgii", "ri-government-line", "primary"),
                ("Contabilidad", "contabilidad", "ri-bank-card-2-line", "info")
            };

            return baseCategorias.Select(c => new AyudaCategoriaViewModel
            {
                Nombre = c.Nombre,
                Slug = c.Slug,
                Icono = c.Icono,
                Color = c.Color,
                Cantidad = c.Slug == "todas" ? tarjetas.Count : tarjetas.Count(t => t.CategoriaSlug.Equals(c.Slug, StringComparison.OrdinalIgnoreCase))
            }).ToList();
        }

        private List<AyudaTarjetaViewModel> ObtenerTarjetas() => new()
        {
            // ============== FACTURACIÓN ==============
            new()
            {
                Id = "crear-factura",
                Titulo = "Crear una Factura",
                DescripcionCorta = "Emite facturas con o sin e-CF según el tipo de comprobante que elijas.",
                Icono = "ri-file-add-line",
                Categoria = "Facturación",
                CategoriaSlug = "facturacion",
                ModuloDestino = "Facturación",
                ControladorDestino = "Facturas",
                AccionDestino = "Create",
                ColorAcento = "success",
                TiempoEstimadoMinutos = 5,
                Nivel = "Básico",
                Etiquetas = new() { "factura", "e-CF", "DGII", "RNC", "cliente" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Facturación - Nueva Factura",
                            Descripcion = "Desde el menú lateral, haz clic en 'Facturación' y luego en el botón 'Nueva Factura'." },
                    new() { Numero = 2, Titulo = "Seleccionar cliente",
                            Descripcion = "Busca un cliente existente por RNC/Cédula o nombre. Si no existe, créalo desde Clientes." },
                    new() { Numero = 3, Titulo = "Elegir tipo de comprobante",
                            Descripcion = "Crédito Fiscal (E31) para empresas con RNC, Consumo (E32) para consumidor final, o Sin factura fiscal (recibo interno)." },
                    new() { Numero = 4, Titulo = "Agregar productos",
                            Descripcion = "Busca productos por nombre, código o escanea el código de barras. Ajusta cantidades y descuentos." },
                    new() { Numero = 5, Titulo = "Revisar totales y guardar",
                            Descripcion = "Verifica subtotal, ITBIS y total. Haz clic en 'Guardar' para emitir la factura.",
                            Tip = "Si elegiste e-CF, el sistema asignará el próximo número del rango DGII disponible." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo facturar sin RNC del cliente?",
                            Respuesta = "Sí. Selecciona 'Consumo (E32)' o 'Sin factura fiscal' para ventas a consumidor final." },
                    new() { Pregunta = "¿Cómo anulo una factura emitida?",
                            Respuesta = "En el detalle de la factura, haz clic en 'Anular'. Se creará una Nota de Crédito automáticamente." }
                }
            },
            new()
            {
                Id = "nota-credito",
                Titulo = "Emitir Nota de Crédito",
                DescripcionCorta = "Devoluciones y ajustes que disminuyen el valor de una factura.",
                Icono = "ri-arrow-go-back-line",
                Categoria = "Facturación",
                CategoriaSlug = "facturacion",
                ModuloDestino = "Facturación",
                ControladorDestino = "Facturas",
                AccionDestino = "Index",
                ColorAcento = "success",
                TiempoEstimadoMinutos = 3,
                Nivel = "Intermedio",
                Etiquetas = new() { "nota de crédito", "devolución", "anulación", "NC" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Abrir la factura original",
                            Descripcion = "Ve a Facturación y abre el detalle de la factura que deseas ajustar." },
                    new() { Numero = 2, Titulo = "Clic en 'Anular' o 'Nota de Crédito'",
                            Descripcion = "Selecciona la acción correspondiente. El sistema generará el comprobante reverso." },
                    new() { Numero = 3, Titulo = "Indicar motivo",
                            Descripcion = "Especifica el motivo: devolución, descuento posterior, error en precio, etc." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿La Nota de Crédito se envía a DGII?",
                            Respuesta = "Sí, si la factura original fue e-CF, la NC también se reporta (E34)." }
                }
            },
            new()
            {
                Id = "cotizacion",
                Titulo = "Crear Cotización",
                DescripcionCorta = "Proformas para clientes que luego puedes convertir a factura.",
                Icono = "ri-file-text-line",
                Categoria = "Facturación",
                CategoriaSlug = "facturacion",
                ModuloDestino = "Cotizaciones",
                ControladorDestino = "Cotizaciones",
                AccionDestino = "Create",
                ColorAcento = "success",
                TiempoEstimadoMinutos = 4,
                Nivel = "Básico",
                Etiquetas = new() { "cotización", "proforma", "presupuesto" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Cotizaciones - Nueva",
                            Descripcion = "Desde el menú, accede a Cotizaciones y haz clic en 'Nueva Cotización'." },
                    new() { Numero = 2, Titulo = "Completar datos del cliente y productos",
                            Descripcion = "Selecciona cliente, agrega productos con cantidades y precios." },
                    new() { Numero = 3, Titulo = "Definir vigencia",
                            Descripcion = "Indica cuántos días será válida la cotización." },
                    new() { Numero = 4, Titulo = "Guardar o convertir a factura",
                            Descripcion = "Puedes guardarla como PDF/enviarla por WhatsApp, o convertirla directamente a factura.",
                            Tip = "Al convertir, los productos y cliente se mantienen." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿La cotización descuenta stock?",
                            Respuesta = "No. Solo las facturas emitidas y las devoluciones afectan el inventario." }
                }
            },
            new()
            {
                Id = "compras",
                Titulo = "Registrar una Compra",
                DescripcionCorta = "Registra compras a proveedores para el 606 y Cuentas por Pagar.",
                Icono = "ri-shopping-cart-line",
                Categoria = "Facturación",
                CategoriaSlug = "facturacion",
                ModuloDestino = "Compras",
                ControladorDestino = "Compras",
                AccionDestino = "Create",
                ColorAcento = "success",
                TiempoEstimadoMinutos = 6,
                Nivel = "Intermedio",
                Etiquetas = new() { "compra", "proveedor", "606", "NCF proveedor" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Compras - Nueva Compra",
                            Descripcion = "Desde el menú Compras, haz clic en 'Nueva Compra'." },
                    new() { Numero = 2, Titulo = "Seleccionar proveedor",
                            Descripcion = "Busca o crea un proveedor. Si tiene RNC, el sistema autocompletará datos DGII." },
                    new() { Numero = 3, Titulo = "Ingresar NCF del proveedor",
                            Descripcion = "Captura el número de comprobante fiscal (B01, B02, B11, etc.) que el proveedor te entregó." },
                    new() { Numero = 4, Titulo = "Agregar productos y costos",
                            Descripcion = "Carga los productos comprados. Esto actualizará el costo promedio y el stock." },
                    new() { Numero = 5, Titulo = "Elegir condición de pago",
                            Descripcion = "Contado (CxP inmediato) o Crédito (genera cuenta por pagar con plazo).",
                            Tip = "Las compras a crédito se reflejan automáticamente en Cuentas por Pagar." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Qué pasa con el ITBIS de las compras?",
                            Respuesta = "Se guarda como crédito fiscal. El reporte 606 lo incluye para tu declaración." }
                }
            },

            // ============== PUNTO DE VENTA ==============
            new()
            {
                Id = "pos-vender",
                Titulo = "Realizar una Venta en POS",
                DescripcionCorta = "Cobra rápido: escanea, elige productos, cobra y emite factura.",
                Icono = "ri-store-2-line",
                Categoria = "Punto de Venta",
                CategoriaSlug = "pos",
                ModuloDestino = "Punto de Venta",
                ControladorDestino = "POS",
                AccionDestino = "Index",
                ColorAcento = "warning",
                TiempoEstimadoMinutos = 3,
                Nivel = "Básico",
                Etiquetas = new() { "POS", "venta rápida", "caja", "cobrar" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Abrir caja",
                            Descripcion = "Si no hay sesión abierta, ingresa el monto inicial para abrir la caja del día." },
                    new() { Numero = 2, Titulo = "Agregar productos al carrito",
                            Descripcion = "Escanea el código de barras o busca por nombre. Ajusta cantidades con + y -." },
                    new() { Numero = 3, Titulo = "Elegir tipo de factura",
                            Descripcion = "Consumidor final (E32), Crédito Fiscal (E31 con RNC), o Recibo interno sin factura." },
                    new() { Numero = 4, Titulo = "Cobrar",
                            Descripcion = "Efectivo, tarjeta, transferencia o mixto. El sistema calcula el cambio automáticamente." },
                    new() { Numero = 5, Titulo = "Imprimir o enviar",
                            Descripcion = "Imprime el ticket o envíalo por WhatsApp/email al cliente.",
                            Tip = "Las ventas a crédito se registran en Cuentas por Cobrar." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo vender sin abrir caja?",
                            Respuesta = "No. Primero debes abrir una sesión de caja con el monto inicial." },
                    new() { Pregunta = "¿Cómo proceso pagos mixtos?",
                            Respuesta = "En el paso 'Cobrar', divide el total entre efectivo y tarjeta/transferencia." }
                }
            },
            new()
            {
                Id = "cierre-caja",
                Titulo = "Cerrar Caja (Cuadre)",
                DescripcionCorta = "Al final del día, cuenta el efectivo y compara con lo calculado por el sistema.",
                Icono = "ri-cash-line",
                Categoria = "Punto de Venta",
                CategoriaSlug = "pos",
                ModuloDestino = "Cierre de Caja",
                ControladorDestino = "POS",
                AccionDestino = "Cierre",
                ColorAcento = "warning",
                TiempoEstimadoMinutos = 5,
                Nivel = "Básico",
                Etiquetas = new() { "cierre", "cuadre", "arqueo", "caja" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a POS - Cierre de Caja",
                            Descripcion = "Cuando termines la jornada, accede al cierre desde el menú POS." },
                    new() { Numero = 2, Titulo = "Contar efectivo físico",
                            Descripcion = "Cuenta el efectivo en la caja registradora y anota el monto total." },
                    new() { Numero = 3, Titulo = "Ingresar monto declarado",
                            Descripcion = "Escribe el efectivo contado. El sistema mostrará la diferencia con el calculado." },
                    new() { Numero = 4, Titulo = "Confirmar y cerrar",
                            Descripcion = "Revisa el resumen (ventas, facturas, diferencias) y confirma el cierre.",
                            Tip = "El cierre queda registrado y auditable. No se puede reabrir." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Qué pasa si hay diferencia?",
                            Respuesta = "El sistema registra la diferencia (sobrante o faltante) y la refleja en el reporte de cierres." }
                }
            },
            new()
            {
                Id = "devolucion-pos",
                Titulo = "Procesar una Devolución",
                DescripcionCorta = "Devuelve productos desde el POS y genera la Nota de Crédito.",
                Icono = "ri-arrow-left-right-line",
                Categoria = "Punto de Venta",
                CategoriaSlug = "pos",
                ModuloDestino = "Devoluciones",
                ControladorDestino = "POS",
                AccionDestino = "Devolucion",
                ColorAcento = "warning",
                TiempoEstimadoMinutos = 4,
                Nivel = "Intermedio",
                Etiquetas = new() { "devolución", "nota de crédito", "reembolso" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a POS - Devoluciones",
                            Descripcion = "Accede desde el menú POS a la sección de devoluciones." },
                    new() { Numero = 2, Titulo = "Buscar factura original",
                            Descripcion = "Ingresa el número de factura o escanea el código de barras del ticket." },
                    new() { Numero = 3, Titulo = "Seleccionar productos a devolver",
                            Descripcion = "Marca los productos y cantidades a devolver. El stock se reversará." },
                    new() { Numero = 4, Titulo = "Confirmar y emitir NC",
                            Descripcion = "El sistema emite la Nota de Crédito y registra el reembolso." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Devuelven el dinero al cliente?",
                            Respuesta = "Sí, en la misma forma de pago original (efectivo inmediato, o nota de crédito en tarjeta)." }
                }
            },

            // ============== INVENTARIO ==============
            new()
            {
                Id = "productos-crud",
                Titulo = "Gestionar Productos",
                DescripcionCorta = "Crea, edita, importa y exporta tu catálogo de productos.",
                Icono = "ri-box-3-line",
                Categoria = "Inventario",
                CategoriaSlug = "inventario",
                ModuloDestino = "Productos",
                ControladorDestino = "Productos",
                AccionDestino = "Index",
                ColorAcento = "info",
                TiempoEstimadoMinutos = 7,
                Nivel = "Básico",
                Etiquetas = new() { "producto", "catálogo", "importar", "exportar" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Productos",
                            Descripcion = "Desde el menú lateral, accede a Productos." },
                    new() { Numero = 2, Titulo = "Crear nuevo producto",
                            Descripcion = "Clic en 'Nuevo Producto'. Completa: nombre, código, categoría, precios, stock, ITBIS." },
                    new() { Numero = 3, Titulo = "Editar o desactivar",
                            Descripcion = "Desde la lista, haz clic en el ícono de lápiz. Puedes desactivar sin eliminar." },
                    new() { Numero = 4, Titulo = "Importar masivo (CSV)",
                            Descripcion = "Clic en 'Importar', descarga la plantilla, llénala y súbela.",
                            Tip = "El CSV debe estar en UTF-8 para que Excel muestre correctamente tildes y ñ." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Cómo asigno un código de barras?",
                            Respuesta = "En el campo 'Código de barras' del producto. Puedes escanearlo o escribirlo." }
                }
            },
            new()
            {
                Id = "categorias",
                Titulo = "Organizar por Categorías",
                DescripcionCorta = "Agrupa productos para buscarlos y filtrarlos más rápido.",
                Icono = "ri-price-tag-3-line",
                Categoria = "Inventario",
                CategoriaSlug = "inventario",
                ModuloDestino = "Categorías",
                ControladorDestino = "Categorias",
                AccionDestino = "Index",
                ColorAcento = "info",
                TiempoEstimadoMinutos = 2,
                Nivel = "Básico",
                Etiquetas = new() { "categoría", "organizar", "filtros" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Productos - Categorías",
                            Descripcion = "Desde Productos, accede al submenú Categorías." },
                    new() { Numero = 2, Titulo = "Nueva categoría",
                            Descripcion = "Clic en 'Nueva Categoría', asigna nombre y descripción." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo tener subcategorías?",
                            Respuesta = "Sí, al crear/editar una categoría puedes asignarle una categoría padre." }
                }
            },
            new()
            {
                Id = "sucursales",
                Titulo = "Sucursales y Almacenes",
                DescripcionCorta = "Maneja múltiples tiendas y trasfiere stock entre almacenes.",
                Icono = "ri-building-2-line",
                Categoria = "Inventario",
                CategoriaSlug = "inventario",
                ModuloDestino = "Sucursales",
                ControladorDestino = "Sucursales",
                AccionDestino = "Index",
                ColorAcento = "info",
                TiempoEstimadoMinutos = 8,
                Nivel = "Avanzado",
                Etiquetas = new() { "sucursal", "almacén", "transferencia", "multi-tienda" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Crear sucursal",
                            Descripcion = "Ir a Sucursales - Nueva. Asigna nombre, RNC, dirección." },
                    new() { Numero = 2, Titulo = "Crear almacenes por sucursal",
                            Descripcion = "Cada sucursal puede tener uno o más almacenes (ej: 'Mostrador', 'Bodega')." },
                    new() { Numero = 3, Titulo = "Asignar stock",
                            Descripcion = "El stock se gestiona por almacén. Al vender en POS, se descuenta del almacén activo." },
                    new() { Numero = 4, Titulo = "Transferir entre almacenes",
                            Descripcion = "Crea una transferencia indicando origen, destino, productos y cantidades.",
                            Tip = "Las transferencias se autorizan en origen y se reciben en destino." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo tener la misma factura en dos sucursales?",
                            Respuesta = "Cada sucursal tiene su propia numeración si así lo configuras, o comparten rango." }
                }
            },

            // ============== CLIENTES ==============
            new()
            {
                Id = "clientes-crud",
                Titulo = "Gestionar Clientes",
                DescripcionCorta = "Crea, busca y consulta clientes con validación DGII.",
                Icono = "ri-user-star-line",
                Categoria = "Clientes",
                CategoriaSlug = "clientes",
                ModuloDestino = "Clientes",
                ControladorDestino = "Clientes",
                AccionDestino = "Index",
                ColorAcento = "danger",
                TiempoEstimadoMinutos = 4,
                Nivel = "Básico",
                Etiquetas = new() { "cliente", "RNC", "cédula", "DGII" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Clientes",
                            Descripcion = "Desde el menú lateral, accede a Clientes." },
                    new() { Numero = 2, Titulo = "Nuevo cliente",
                            Descripcion = "Clic en 'Nuevo Cliente'. Ingresa RNC/Cédula y nombre." },
                    new() { Numero = 3, Titulo = "Validar contra DGII",
                            Descripcion = "Si configuraste el servicio DGII, el sistema autocompletará razón social y estado.",
                            Tip = "RNC válido = razón social confiable para emitir Crédito Fiscal." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Qué pasa si el RNC no existe en DGII?",
                            Respuesta = "El sistema te avisa y permite guardar el cliente igual, pero marcándolo como 'No validado'." }
                }
            },
            new()
            {
                Id = "registro-contribuyentes",
                Titulo = "Registro de Contribuyentes",
                DescripcionCorta = "Sincroniza la base de DGII para tener RNCs actualizados.",
                Icono = "ri-government-line",
                Categoria = "Clientes",
                CategoriaSlug = "clientes",
                ModuloDestino = "Registro de Contribuyentes",
                ControladorDestino = "Clientes",
                AccionDestino = "RegistroContribuyentes",
                ColorAcento = "danger",
                TiempoEstimadoMinutos = 10,
                Nivel = "Avanzado",
                Etiquetas = new() { "DGII", "RNC", "contribuyentes", "sincronización" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Clientes - Registro Contribuyentes",
                            Descripcion = "Desde el menú Clientes, accede al submenú Registro." },
                    new() { Numero = 2, Titulo = "Importar archivo DGII",
                            Descripcion = "Sube el archivo de RNCs publicado por DGII (formato CSV/TXT)." },
                    new() { Numero = 3, Titulo = "Buscar y validar",
                            Descripcion = "Usa el buscador para validar RNCs al crear clientes o facturas." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Cada cuánto debo actualizar?",
                            Respuesta = "DGII publica mensualmente. Recomendamos actualizar al inicio de cada mes." }
                }
            },

            // ============== CUENTAS ==============
            new()
            {
                Id = "cuentas-por-cobrar",
                Titulo = "Cuentas por Cobrar",
                DescripcionCorta = "Gestiona facturas a crédito y registra los pagos que recibes.",
                Icono = "ri-hand-coin-line",
                Categoria = "Cuentas",
                CategoriaSlug = "cuentas",
                ModuloDestino = "Cuentas por Cobrar",
                ControladorDestino = "CuentasPorCobrar",
                AccionDestino = "Index",
                ColorAcento = "secondary",
                TiempoEstimadoMinutos = 5,
                Nivel = "Intermedio",
                Etiquetas = new() { "crédito", "cobranza", "CxC", "pago" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ver facturas pendientes",
                            Descripcion = "Ir a Cuentas por Cobrar. Verás las facturas a crédito con saldo pendiente." },
                    new() { Numero = 2, Titulo = "Abrir el detalle",
                            Descripcion = "Clic en una factura para ver historial de pagos y saldo." },
                    new() { Numero = 3, Titulo = "Registrar pago",
                            Descripcion = "Clic en 'Registrar Pago'. Ingresa monto, fecha y forma de pago.",
                            Tip = "Puedes registrar pagos parciales. El saldo se actualiza automáticamente." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Cómo sé qué facturas están vencidas?",
                            Respuesta = "El listado marca en rojo las facturas con más días de los pactados en el plazo de crédito." }
                }
            },
            new()
            {
                Id = "cuentas-por-pagar",
                Titulo = "Cuentas por Pagar",
                DescripcionCorta = "Gestiona las deudas con proveedores y registra tus pagos.",
                Icono = "ri-money-dollar-circle-line",
                Categoria = "Cuentas",
                CategoriaSlug = "cuentas",
                ModuloDestino = "Cuentas por Pagar",
                ControladorDestino = "CuentasPorPagar",
                AccionDestino = "Index",
                ColorAcento = "secondary",
                TiempoEstimadoMinutos = 5,
                Nivel = "Intermedio",
                Etiquetas = new() { "proveedor", "CxP", "pago", "deuda" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ver deudas pendientes",
                            Descripcion = "Ir a Cuentas por Pagar. Aparecen las compras a crédito sin pagar." },
                    new() { Numero = 2, Titulo = "Registrar pago al proveedor",
                            Descripcion = "Clic en 'Registrar Pago'. Ingresa monto, fecha, referencia y forma de pago." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Se genera automáticamente?",
                            Respuesta = "Sí, al registrar una compra a crédito se crea la CxP con el plazo configurado." }
                }
            },

            // ============== REPORTES ==============
            new()
            {
                Id = "reporte-ventas",
                Titulo = "Reporte de Ventas",
                DescripcionCorta = "Analiza ventas por fecha, usuario, producto, método de pago.",
                Icono = "ri-bar-chart-2-line",
                Categoria = "Reportes",
                CategoriaSlug = "reportes",
                ModuloDestino = "Reportes",
                ControladorDestino = "Reportes",
                AccionDestino = "Ventas",
                ColorAcento = "dark",
                TiempoEstimadoMinutos = 4,
                Nivel = "Básico",
                Etiquetas = new() { "ventas", "reporte", "análisis", "KPI" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Reportes - Ventas",
                            Descripcion = "Desde el menú, accede a Reportes y luego a Ventas." },
                    new() { Numero = 2, Titulo = "Filtrar por fechas y criterios",
                            Descripcion = "Selecciona rango de fechas, usuario, cliente, método de pago." },
                    new() { Numero = 3, Titulo = "Visualizar KPIs y tabla",
                            Descripcion = "Verás totales, subtotales, ITBIS y detalle de cada factura." },
                    new() { Numero = 4, Titulo = "Descargar PDF",
                            Descripcion = "Clic en 'Descargar PDF' para guardar o imprimir el reporte." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo exportar a Excel?",
                            Respuesta = "Sí, además de PDF todos los reportes tienen opción de exportar a Excel/CSV." }
                }
            },
            new()
            {
                Id = "reporte-combinado",
                Titulo = "Reporte Combinado",
                DescripcionCorta = "Filtra por múltiples criterios a la vez (usuario + cliente + e-CF + estado).",
                Icono = "ri-filter-search-line",
                Categoria = "Reportes",
                CategoriaSlug = "reportes",
                ModuloDestino = "Reportes",
                ControladorDestino = "Reportes",
                AccionDestino = "ReporteCombinado",
                ColorAcento = "dark",
                TiempoEstimadoMinutos = 3,
                Nivel = "Intermedio",
                Etiquetas = new() { "reporte", "filtros", "combinado", "búsqueda" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Reportes - Combinado",
                            Descripcion = "Desde el menú Reportes, selecciona 'Combinado'." },
                    new() { Numero = 2, Titulo = "Aplicar filtros múltiples",
                            Descripcion = "Combina fechas, usuario, cliente, tipo de e-CF, estado DGII y método de pago." },
                    new() { Numero = 3, Titulo = "Generar reporte",
                            Descripcion = "Clic en 'Generar Reporte' para ver resultados y totales." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Para qué sirve?",
                            Respuesta = "Para auditorías y análisis específicos que requieren cruzar varios criterios." }
                }
            },

            // ============== DGII ==============
            new()
            {
                Id = "rangos-numeracion",
                Titulo = "Rangos de Numeración DGII",
                DescripcionCorta = "Configura los rangos de e-CF autorizados por DGII.",
                Icono = "ri-numbers-line",
                Categoria = "DGII",
                CategoriaSlug = "dgii",
                ModuloDestino = "Rangos DGII",
                ControladorDestino = "Rangos",
                AccionDestino = "Index",
                ColorAcento = "primary",
                TiempoEstimadoMinutos = 6,
                Nivel = "Avanzado",
                Etiquetas = new() { "DGII", "rango", "e-CF", "numeración" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Configuración - Rangos",
                            Descripcion = "Desde Configuración, accede a la sección Rangos DGII." },
                    new() { Numero = 2, Titulo = "Nuevo rango",
                            Descripcion = "Clic en 'Nuevo Rango'. Ingresa tipo (E31, E32...), desde, hasta, y fecha de vencimiento." },
                    new() { Numero = 3, Titulo = "Activar",
                            Descripcion = "Solo los rangos activos se usan al emitir facturas. Puedes tener varios simultáneos." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Qué pasa cuando un rango se agota?",
                            Respuesta = "El sistema salta automáticamente al siguiente rango activo del mismo tipo." }
                }
            },
            new()
            {
                Id = "formatos-fiscales",
                Titulo = "Formatos 606, 607 y 608",
                DescripcionCorta = "Genera los reportes fiscales para presentar a DGII.",
                Icono = "ri-file-chart-line",
                Categoria = "DGII",
                CategoriaSlug = "dgii",
                ModuloDestino = "Reportes Fiscales",
                ControladorDestino = "Fiscal",
                AccionDestino = "Index",
                ColorAcento = "primary",
                TiempoEstimadoMinutos = 8,
                Nivel = "Avanzado",
                Etiquetas = new() { "606", "607", "608", "DGII", "fiscal", "IT-1" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Fiscal",
                            Descripcion = "Desde el menú lateral, accede al módulo Fiscal." },
                    new() { Numero = 2, Titulo = "Seleccionar período",
                            Descripcion = "606 (compras), 607 (ventas) o 608 (anuladas). Ingresa el mes/año." },
                    new() { Numero = 3, Titulo = "Generar y descargar",
                            Descripcion = "Clic en 'Generar'. Descarga el TXT con el formato que DGII espera." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Cuándo se presenta cada uno?",
                            Respuesta = "606 y 607: mensualmente. 608: cuando hay anulaciones. Fecha límite: día 15 del mes siguiente." }
                }
            },

            // ============== VEHÍCULOS ==============
            new()
            {
                Id = "vehiculos-crud",
                Titulo = "Crear un Vehículo",
                DescripcionCorta = "Da de alta un vehículo en inventario: VIN, marca, modelo, año, color, precio.",
                Icono = "ri-car-line",
                Categoria = "Vehículos",
                CategoriaSlug = "vehiculos",
                ModuloDestino = "Vehículos",
                ControladorDestino = "Vehiculos",
                AccionDestino = "Create",
                ColorAcento = "purple",
                TiempoEstimadoMinutos = 6,
                Nivel = "Básico",
                Etiquetas = new() { "vehículo", "VIN", "inventario", "moto", "crear" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Vehículos - Nuevo Vehículo",
                            Descripcion = "Desde el menú lateral, accede a Vehículos → Inventario → Nuevo Vehículo." },
                    new() { Numero = 2, Titulo = "Capturar VIN y datos básicos",
                            Descripcion = "Ingresa el VIN (17 caracteres), marca, modelo, año, color, placa. El sistema valida el formato del VIN." },
                    new() { Numero = 3, Titulo = "Definir precio y costo",
                            Descripcion = "Captura el precio de venta al público y el costo de adquisición. Esto alimenta reportes y la sincronización con POS." },
                    new() { Numero = 4, Titulo = "Asignar a una sucursal/almacén",
                            Descripcion = "Selecciona la sucursal y el almacén donde se custodiará el vehículo.",
                            Tip = "El VIN debe ser único. Si ya existe, el sistema lo detecta." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo editar el VIN después de crear el vehículo?",
                            Respuesta = "Sí, pero solo desde el perfil Admin. El VIN es la llave primaria de negocio, no se recomienda cambiarlo." },
                    new() { Pregunta = "¿Qué pasa con la placa?",
                            Respuesta = "Es opcional al alta. Cuando el vehículo se matricula, puedes capturar la placa definitiva en la sección Comercialización." }
                }
            },
            new()
            {
                Id = "vehiculos-expediente",
                Titulo = "Generar un Acto de Venta (con KYC)",
                DescripcionCorta = "Genera un .docx legal para la venta. El sistema valida KYC antes de dejarte generar.",
                Icono = "ri-file-shield-2-line",
                Categoria = "Vehículos",
                CategoriaSlug = "vehiculos",
                ModuloDestino = "Expedientes",
                ControladorDestino = "VehiculosExpedienteActoVenta",
                AccionDestino = "Index",
                ColorAcento = "purple",
                TiempoEstimadoMinutos = 10,
                Nivel = "Intermedio",
                Etiquetas = new() { "acto de venta", "expediente", "KYC", "documento legal", "venta" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Completar el KYC del cliente ANTES",
                            Descripcion = "Antes de generar el acto, el cliente debe tener cédula (anverso+reverso) y licencia de conducir (anverso+reverso) subidos en su ficha, y la licencia vigente.",
                            Tip = "Si la licencia vence en menos de 30 días, el sistema te avisará con una advertencia." },
                    new() { Numero = 2, Titulo = "Ir a Expedientes → Acto de Venta",
                            Descripcion = "Desde el menú Expedientes, selecciona la tarjeta 'Acto de Venta'." },
                    new() { Numero = 3, Titulo = "Seleccionar vehículo y cliente",
                            Descripcion = "Elige el VIN y el cliente. El sistema muestra el checklist KYC: 'APROBADO', 'CON OBSERVACIONES' o 'BLOQUEANTE'." },
                    new() { Numero = 4, Titulo = "Completar el formulario",
                            Descripcion = "Captura el precio, la reserva/inicial, método de pago y fecha de entrega." },
                    new() { Numero = 5, Titulo = "Generar y descargar el .docx",
                            Descripcion = "Clic en 'Generar Acto'. El sistema crea el documento legal, lo guarda en el expediente y te lo descarga.",
                            Tip = "También puedes generar Contrato Compraventa, Carta de Ruta, Carta Compromiso o Acuerdo de Pago desde la misma pantalla." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Por qué el botón 'Generar' está deshabilitado?",
                            Respuesta = "Porque el checklist KYC está BLOQUEANTE. Ve a la ficha del cliente, sube los documentos que faltan y vuelve." },
                    new() { Pregunta = "¿Puedo saltarme el KYC si es un cliente de confianza?",
                            Respuesta = "No por la UI. Solo un Admin puede forzar la generación, y queda registrado en la auditoría con justificación obligatoria." },
                    new() { Pregunta = "¿Qué pasa si soy persona jurídica?",
                            Respuesta = "El sistema te pedirá también RNC de la empresa, Registro Mercantil y datos del representante legal." }
                }
            },
            new()
            {
                Id = "vehiculos-pasara-pos",
                Titulo = "Pasar un Vehículo al POS",
                DescripcionCorta = "Duplica el vehículo como Producto para venderlo por caja rápida.",
                Icono = "ri-store-2-line",
                Categoria = "Vehículos",
                CategoriaSlug = "vehiculos",
                ModuloDestino = "Comercialización",
                ControladorDestino = "VehiculosComercializacion",
                AccionDestino = "Index",
                ColorAcento = "purple",
                TiempoEstimadoMinutos = 3,
                Nivel = "Intermedio",
                Etiquetas = new() { "POS", "producto", "comercialización", "vender" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Comercialización del vehículo",
                            Descripcion = "Abre el detalle del vehículo y accede a la pestaña 'Comercialización'." },
                    new() { Numero = 2, Titulo = "Clic en 'Pasar al POS'",
                            Descripcion = "El sistema crea un Producto espejo con SKU 'VEH-{id}' y precio igual al de venta del vehículo." },
                    new() { Numero = 3, Titulo = "Vender en POS normalmente",
                            Descripcion = "El vehículo ahora aparece como producto en el POS. Al cobrarlo, se genera una factura que referencia al Producto.",
                            Tip = "El vehículo conserva su identidad en el módulo Vehículos, y el Producto es solo un espejo para el POS." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Qué pasa si ya existe un Producto para este vehículo?",
                            Respuesta = "El sistema lo actualiza con los precios más recientes en lugar de crear duplicados." },
                    new() { Pregunta = "¿Puedo revertir el paso al POS?",
                            Respuesta = "Sí, desactiva el Producto desde el módulo Productos. El vehículo sigue intacto en su módulo." }
                }
            },
            new()
            {
                Id = "vehiculos-comisiones",
                Titulo = "Comisiones por Vendedor",
                DescripcionCorta = "Configura el % por vendedor, ve comisiones pendientes y paga en lote.",
                Icono = "ri-coins-line",
                Categoria = "Vehículos",
                CategoriaSlug = "vehiculos",
                ModuloDestino = "Comisiones",
                ControladorDestino = "Comisiones",
                AccionDestino = "Index",
                ColorAcento = "purple",
                TiempoEstimadoMinutos = 7,
                Nivel = "Intermedio",
                Etiquetas = new() { "comisión", "vendedor", "%", "pago en lote", "factura" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Configurar el % por vendedor (Admin)",
                            Descripcion = "Ve a Comisiones > Reglas > Nueva Regla. Selecciona el vendedor, define el porcentaje (por defecto 3%) y la fecha de vigencia. Clic en Guardar.",
                            Tip = "Si quieres un % distinto por vehículo, captura el campo PorcentajeComisionVendedor en Comercialización del vehículo." },
                    new() { Numero = 2, Titulo = "Vender un vehículo desde el POS",
                            Descripcion = "Al facturar un vehículo (SKU VEH-XXX) desde el POS, el sistema calcula la comisión del vendedor que abrió la caja y la deja en estado Pendiente." },
                    new() { Numero = 3, Titulo = "Revisar comisiones acumuladas",
                            Descripcion = "Ve a Comisiones > Cálculos. Verás el listado de todas las comisiones filtrables por vendedor, estado y período. Las Pendientes son pagables." },
                    new() { Numero = 4, Titulo = "Pagar lote de comisiones",
                            Descripcion = "Selecciona varias comisiones Pendientes de un mismo vendedor, clic en 'Pagar selección'. Captura método, referencia y notas. El sistema crea un ComisionPago y marca las comisiones como Pagadas.",
                            Tip = "Si creas una Nota de Crédito (E34) sobre una venta de vehículo, las comisiones Pendientes se cancelan automáticamente." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Qué % se usa, el del vendedor o el del vehículo?",
                            Respuesta = "El del vendedor (regla vigente). Si el vehículo tiene PorcentajeComisionVendedor configurado y la opción global 'AplicarPorcentajeVehiculo' está activa, se usa el del vehículo." },
                    new() { Pregunta = "¿Qué pasa si ya pagué y luego llega una NC?",
                            Respuesta = "Las comisiones Pagadas NO se descuentan automáticamente. El Admin debe hacer un ajuste manual si quiere revertir el pago." },
                    new() { Pregunta = "¿Un Vendedor puede ver sus propias comisiones?",
                            Respuesta = "Sí. En Comisiones > Cálculos, el Vendedor ve SOLO las suyas, filtradas por su UsuarioId. No puede cambiar reglas ni pagar." }
                }
            },

            // ============== FINANCIAMIENTO ==============
            new()
            {
                Id = "financieras-crud",
                Titulo = "Registrar una Financiera",
                DescripcionCorta = "Da de alta bancos y financieras con los que trabajas para financiar vehículos.",
                Icono = "ri-bank-line",
                Categoria = "Financiamiento",
                CategoriaSlug = "financiamiento",
                ModuloDestino = "Financieras",
                ControladorDestino = "Financieras",
                AccionDestino = "Index",
                ColorAcento = "teal",
                TiempoEstimadoMinutos = 4,
                Nivel = "Básico",
                Etiquetas = new() { "financiera", "banco", "crédito vehicular", "financiamiento" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Financieras",
                            Descripcion = "Desde el menú lateral, accede a Financieras." },
                    new() { Numero = 2, Titulo = "Nueva financiera",
                            Descripcion = "Clic en 'Nueva Financiera'. Captura nombre comercial, RNC, contacto y tasa preferencial." },
                    new() { Numero = 3, Titulo = "Definir condiciones por defecto",
                            Descripcion = "Plazo máximo (meses), porcentaje de inicial mínima y si la financiera requiere aval. Estos valores se usarán como predeterminados al crear solicitudes." },
                    new() { Numero = 4, Titulo = "Activar y guardar",
                            Descripcion = "Solo las financieras activas aparecen en los formularios de solicitud. Puedes desactivarlas sin eliminarlas." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo tener varias financieras con la misma tasa?",
                            Respuesta = "Sí, cada financiera es independiente. El sistema no consolida tasas entre financieras para no perder precisión por cliente." },
                    new() { Pregunta = "¿Una financiera inactiva bloquea solicitudes existentes?",
                            Respuesta = "No. Las solicitudes ya enviadas siguen su flujo normal; solo no podrás crear solicitudes NUEVAS con una financiera inactiva." }
                }
            },
            new()
            {
                Id = "solicitudes-crear",
                Titulo = "Crear una Solicitud de Financiamiento",
                DescripcionCorta = "Inicia el trámite con una financiera para un cliente, vehículo y monto determinados.",
                Icono = "ri-file-list-3-line",
                Categoria = "Financiamiento",
                CategoriaSlug = "financiamiento",
                ModuloDestino = "Solicitudes de Financiamiento",
                ControladorDestino = "SolicitudesFinanciamiento",
                AccionDestino = "Create",
                ColorAcento = "teal",
                TiempoEstimadoMinutos = 8,
                Nivel = "Intermedio",
                Etiquetas = new() { "solicitud", "financiera", "crédito", "vehículo", "cliente" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Solicitudes → Nueva",
                            Descripcion = "Desde el menú Financiamiento, accede a Solicitudes y clic en 'Nueva Solicitud'. También se crea automáticamente desde una factura a crédito (TipoPago=2)." },
                    new() { Numero = 2, Titulo = "Seleccionar cliente y vehículo",
                            Descripcion = "Elige el cliente (debe tener KYC completo) y el VIN a financiar. El sistema valida que el cliente esté activo." },
                    new() { Numero = 3, Titulo = "Elegir financiera",
                            Descripcion = "Selecciona la financiera. El sistema muestra sus condiciones por defecto (plazo máximo, inicial mínima)." },
                    new() { Numero = 4, Titulo = "Capturar condiciones solicitadas",
                            Descripcion = "Monto solicitado, inicial, plazo en meses y observaciones. Estos son los términos que pedirás a la financiera." },
                    new() { Numero = 5, Titulo = "Adjuntar documentos KYC del cliente",
                            Descripcion = "Cédula, licencia, comprobante de ingresos y referencias. El sistema arma el paquete PDF que enviarás a la financiera.",
                            Tip = "Si la factura ya existía, los documentos del cliente se sugieren automáticamente." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo crear una solicitud sin factura asociada?",
                            Respuesta = "Sí. La factura es opcional (caso pre-aprobación). Si la agregas después, la solicitud hereda su TipoPago." },
                    new() { Pregunta = "¿Qué pasa con el vehículo mientras la solicitud está pendiente?",
                            Respuesta = "Queda en estado 'Reservado' (no se puede vender a otro cliente). Se libera automáticamente al rechazar o desistir." }
                }
            },
            new()
            {
                Id = "solicitudes-gestionar",
                Titulo = "Aprobar o Rechazar una Solicitud",
                DescripcionCorta = "Recibe la respuesta de la financiera, registra condiciones aprobadas y emite documentos.",
                Icono = "ri-checkbox-circle-line",
                Categoria = "Financiamiento",
                CategoriaSlug = "financiamiento",
                ModuloDestino = "Solicitudes de Financiamiento",
                ControladorDestino = "SolicitudesFinanciamiento",
                AccionDestino = "Index",
                ColorAcento = "teal",
                TiempoEstimadoMinutos = 10,
                Nivel = "Intermedio",
                Etiquetas = new() { "aprobación", "rechazo", "respuesta financiera", "CxC", "expediente" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Solicitudes → Detalle",
                            Descripcion = "Abre la solicitud en estado 'Enviada' que recibió respuesta de la financiera." },
                    new() { Numero = 2, Titulo = "Clic en 'Registrar Respuesta'",
                            Descripcion = "Captura la fecha de respuesta, monto aprobado, plazo final, tasa, inicial y observaciones de la financiera." },
                    new() { Numero = 3, Titulo = "Aprobar o rechazar",
                            Descripcion = "Elige 'Aprobar' (genera CuentaPorCobrar con las condiciones finales) o 'Rechazar' (libera el vehículo)." },
                    new() { Numero = 4, Titulo = "Generar documentos del expediente",
                            Descripcion = "Tras aprobar, el sistema ofrece generar automáticamente la Carta Compromiso y el Acuerdo de Pago en el expediente del vehículo.",
                            Tip = "Los documentos quedan registrados en el expediente digital y son descargables en .docx." },
                    new() { Numero = 5, Titulo = "Descargar paquete para la financiera",
                            Descripcion = "Usa 'Descargar Paquete' para obtener el PDF con todos los documentos del cliente y del vehículo, listo para enviar." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo cambiar las condiciones después de aprobada?",
                            Respuesta = "No desde la UI. Si la financiera renegoció, registra una nueva solicitud vinculada a la original con las nuevas condiciones." },
                    new() { Pregunta = "¿Qué pasa si la financiera rechaza?",
                            Respuesta = "El vehículo pasa a 'Disponible' automáticamente y la solicitud queda en estado 'Rechazada' con el motivo. Puedes intentar con otra financiera." },
                    new() { Pregunta = "¿La solicitud genera comisión al vendedor?",
                            Respuesta = "No. La comisión se genera al FACTURAR el vehículo, independientemente de si fue financiado. La aprobación de la solicitud solo origina la CuentaPorCobrar." }
                }
            },
            new()
            {
                Id = "tipos-ecf",
                Titulo = "Tipos de comprobante e-CF: cuándo usar cada uno",
                DescripcionCorta = "E31 (Crédito Fiscal), E32 (Consumo), E43 (Gastos Menores), E45 (Gubernamental), E46 (Exportaciones), E47 (Pagos al Exterior).",
                Icono = "ri-government-line",
                Categoria = "DGII",
                CategoriaSlug = "dgii",
                ModuloDestino = "DGII",
                ControladorDestino = "Facturas",
                AccionDestino = "Create",
                ColorAcento = "primary",
                TiempoEstimadoMinutos = 4,
                Nivel = "Intermedio",
                Etiquetas = new() { "e-CF", "E31", "E32", "E43", "E45", "E46", "E47" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Crédito Fiscal (E31)",
                            Descripcion = "Para empresas con RNC. Crédito fiscal para el comprador.",
                            Tip = "Requiere cliente con RNC válido (9 u 11 dígitos)." },
                    new() { Numero = 2, Titulo = "Consumo (E32)",
                            Descripcion = "Para consumidores finales sin RNC. No genera crédito fiscal." },
                    new() { Numero = 3, Titulo = "Gastos Menores (E43)",
                            Descripcion = "Proveedor sin RNC (ej.: pago a independiente). Lleva el nombre del proveedor.",
                            Tip = "La DGII exige nombre y documento (cédula) del proveedor del gasto." },
                    new() { Numero = 4, Titulo = "Gubernamental (E45)",
                            Descripcion = "Ventas a instituciones del Estado dominicano. Requiere número de orden de compra.",
                            Tip = "También requiere el RNC de la institución y código de proveedor del Estado si aplica." },
                    new() { Numero = 5, Titulo = "Exportaciones (E46)",
                            Descripcion = "Ventas fuera del país. Requiere INCOTERM (EXW/FOB/CIF) y código de país destino.",
                            Tip = "Opcionalmente número de despacho DUA y puertos de embarque/destino." },
                    new() { Numero = 6, Titulo = "Pagos al Exterior (E47)",
                            Descripcion = "Servicios o bienes adquiridos a proveedores extranjeros. Aplica retención ISR 27%.",
                            Tip = "Requiere nombre, Tax ID y país del proveedor, además del concepto del pago." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Qué pasa si emito E31 a un consumidor final sin RNC?",
                            Respuesta = "La DGII rechazará el comprobante. Use E32 (Consumo) si el comprador no tiene RNC." },
                    new() { Pregunta = "¿La retención ISR de E47 es automática?",
                            Respuesta = "Sí, el sistema calcula el 27% sobre el subtotal gravado. Puede ajustar el % desde la configuración contable si la DGII lo actualiza." }
                }
            },

            // ============== CONTABILIDAD ==============
            new()
            {
                Id = "cierre-periodo",
                Titulo = "Cierre de Período Contable",
                DescripcionCorta = "Cierra un mes contable para evitar modificaciones retroactivas.",
                Icono = "ri-lock-line",
                ColorAcento = "info",
                CategoriaSlug = "contabilidad",
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Períodos Contables",
                            Descripcion = "Acceda desde el menú Contabilidad → Períodos Contables. Verá todos los meses con su estado (Abierto / Cerrado / Reabierto)." },
                    new() { Numero = 2, Titulo = "Revisar el checklist automático",
                            Descripcion = "Antes de cerrar, el sistema valida 5 condiciones: balanza cuadra, e-CF aprobados, CxC/CxP generadas y depreciación registrada." },
                    new() { Numero = 3, Titulo = "Click 'Cerrar'",
                            Descripcion = "Solo se permite si todos los checks pasan. Si falta algo, el botón está deshabilitado y se indica qué resolver." },
                    new() { Numero = 4, Titulo = "Reabrir (solo Admin)",
                            Descripcion = "Un período cerrado puede reabrirse con justificación obligatoria. La reapertura queda en auditoría." },
                    new() { Numero = 5, Titulo = "Verificar reportes",
                            Descripcion = "Tras el cierre, la Balanza del mes debe cuadrar (Débitos = Créditos). Si descuadra, revise asientos manuales." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo seguir facturando en un mes cerrado?",
                            Respuesta = "Sí, facturar es independiente del cierre contable. Solo se rechazan asientos contables retroactivos al mes cerrado." },
                    new() { Pregunta = "¿Qué pasa con un asiento generado automáticamente después del cierre?",
                            Respuesta = "Si el sistema genera un NC sobre una factura del mes cerrado, intenta registrar el asiento; si el período está cerrado, lo registra al día siguiente con observación." }
                }
            },
            new()
            {
                Id = "balanza-comprobacion",
                Titulo = "Balanza de Comprobación",
                DescripcionCorta = "Reporte que lista débitos, créditos y saldos por cuenta del período.",
                Icono = "ri-scales-2-line",
                ColorAcento = "primary",
                CategoriaSlug = "contabilidad",
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Contabilidad → Reportes",
                            Descripcion = "Encontrará las 3 tarjetas: Balanza, Balance General y Flujo de Efectivo." },
                    new() { Numero = 2, Titulo = "Balanza de Comprobación",
                            Descripcion = "Muestra todas las cuentas con movimiento en el mes seleccionado, ordenado por código DGII." },
                    new() { Numero = 3, Titulo = "Verificar cuadre",
                            Descripcion = "El badge superior indica 'Cuadra' (verde) si Débitos = Créditos, o la diferencia exacta (rojo) si descuadra." },
                    new() { Numero = 4, Titulo = "Investigar descuadres",
                            Descripcion = "Si descuadra, revise asientos manuales y NC. Las NC y Comisiones generan asientos automáticos en Facturación → Detalle." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Por qué mi balanza no cuadra?",
                            Respuesta = "Las causas típicas son: asiento manual sin línea balanceada, NC sin reverso, o comisión pagada sin asiento. Revise la lista de asientos del mes." },
                    new() { Pregunta = "¿La balanza muestra cuentas sin movimiento?",
                            Respuesta = "No. Solo aparecen cuentas con débitos o créditos en el período seleccionado." }
                }
            },
            new()
            {
                Id = "depreciacion-activos",
                Titulo = "Depreciación de Activos",
                DescripcionCorta = "Cómo registrar activos fijos y su depreciación mensual automática.",
                Icono = "ri-tools-line",
                ColorAcento = "warning",
                CategoriaSlug = "contabilidad",
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Crear un activo fijo",
                            Descripcion = "Vaya a Activos Fijos → Nuevo activo. Complete nombre, costo, valor residual, vida útil (años) y método (línea recta o suma dígitos)." },
                    new() { Numero = 2, Titulo = "Asignar cuentas contables",
                            Descripcion = "Opcionalmente vincule el activo a las cuentas específicas del Activo, Depreciación Acumulada y Gasto de Depreciación. Si las deja vacías, usa defaults DGII." },
                    new() { Numero = 3, Titulo = "Esperar la depreciación automática",
                            Descripcion = "Un job en background corre el día 1 de cada mes a las 02:00 AM y genera las depreciaciones del mes anterior, con su asiento contable." },
                    new() { Numero = 4, Titulo = "Ver histórico",
                            Descripcion = "En el detalle del activo ve todas las depreciaciones mensuales con su valor en libros actualizado." },
                    new() { Numero = 5, Titulo = "Generar manualmente",
                            Descripcion = "Si necesita forzar una depreciación (pruebas, correcciones), use el botón 'Generar depreciación' en el detalle del activo." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Qué pasa si el período del mes está cerrado?",
                            Respuesta = "El job omite ese mes. Debe reabrir el período o esperar al siguiente mes para que se registre." },
                    new() { Pregunta = "¿Puedo depreciar un vehículo vendido?",
                            Respuesta = "Sí, si lo dio de alta como activo del dealer. Si fue vendido a un cliente, el activo es del cliente y el dealer no debe depreciarlo." }
                }
            },
            new()
            {
                Id = "configuracion-contable",
                Titulo = "Configuración Contable",
                DescripcionCorta = "Mapea cada evento del sistema a la cuenta del Plan DGII correspondiente.",
                Icono = "ri-bank-card-2-line",
                ColorAcento = "info",
                CategoriaSlug = "contabilidad",
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Configuración → Contable",
                            Descripcion = "Verá una tabla con los 15 eventos contables del sistema (Ventas, CxC, CxP, NC, Comisiones, etc.)." },
                    new() { Numero = 2, Titulo = "Cada evento tiene su cuenta asignada",
                            Descripcion = "Por defecto, el sistema usa el catálogo DGII (Caja 1101.01, CxC 1102.01, etc.). Si necesita ajustar, cambie la cuenta en el dropdown." },
                    new() { Numero = 3, Titulo = "Los cambios aplican a asientos NUEVOS",
                            Descripcion = "Los asientos ya generados mantienen la cuenta original. Solo los nuevos eventos usarán el mapeo actualizado." },
                    new() { Numero = 4, Titulo = "Plantilla de cuentas",
                            Descripcion = "El sistema incluye 80+ cuentas madre DGII con sus subcuentas, sembradas automáticamente al primer arranque." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo agregar un evento nuevo?",
                            Respuesta = "Por ahora los eventos están hardcoded. Para añadir uno nuevo se requiere cambio de código (futuro: editor visual)." },
                    new() { Pregunta = "¿Las subcuentas se crean automáticamente?",
                            Respuesta = "Sí, al primer arranque el sistema crea las 98 subcuentas estándar (1101.01 Caja General, 1102.01 CxC Clientes, etc.). Puede crear más desde Contabilidad → Plan de Cuentas." }
                }
            },

            // ============== EXPEDIENTES ==============
            new()
            {
                Id = "expediente-que-es",
                Titulo = "Qué es el Expediente de un Vehículo",
                DescripcionCorta = "Centro documental: actos de venta, contratos, cartas, fotos, timeline del vehículo.",
                Icono = "ri-folder-shield-2-line",
                Categoria = "Expedientes",
                CategoriaSlug = "expedientes",
                ModuloDestino = "Expedientes",
                ControladorDestino = "VehiculosExpediente",
                AccionDestino = "Index",
                ColorAcento = "purple",
                TiempoEstimadoMinutos = 4,
                Nivel = "Básico",
                Etiquetas = new() { "expediente", "documento", "vehículo", "legal" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Expedientes desde el menú lateral",
                            Descripcion = "Verá un Bento Grid con 5 categorías de documentos y los vehículos recientemente actualizados." },
                    new() { Numero = 2, Titulo = "Abrir el expediente de un vehículo",
                            Descripcion = "Clic en cualquier tarjeta (Acto de Venta, Contrato, etc.) o desde el inventario del vehículo clic en 'Expediente'." },
                    new() { Numero = 3, Titulo = "Cinco pestañas",
                            Descripcion = "Resumen, Fotos, Documentos, Timeline (eventos), Datos del vehículo. Todo persistido en la tabla VehiculoDocumento." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Todos los documentos se guardan?",
                            Respuesta = "Sí, sean generados desde el sistema (Acto de Venta) o subidos manualmente (PDF de un proveedor). Ambos quedan en el expediente." }
                }
            },
            new()
            {
                Id = "expediente-generar-acto-venta",
                Titulo = "Generar un Acto de Venta",
                DescripcionCorta = "Crea el documento legal de venta con los datos del vehículo y el cliente en formato .docx.",
                Icono = "ri-file-shield-2-line",
                Categoria = "Expedientes",
                CategoriaSlug = "expedientes",
                ModuloDestino = "Actos de Venta",
                ControladorDestino = "VehiculosExpedienteActoVenta",
                AccionDestino = "Generar",
                ColorAcento = "success",
                TiempoEstimadoMinutos = 5,
                Nivel = "Básico",
                Etiquetas = new() { "acto", "venta", "legal", "docx", "RD$" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Vehículos → Comercialización → Expediente",
                            Descripcion = "Desde la ficha del vehículo, clic en 'Expediente' y luego en la pestaña 'Documentos'." },
                    new() { Numero = 2, Titulo = "Elegir categoría 'Acto de Venta'",
                            Descripcion = "Clic en 'Nuevo Acto de Venta'. Complete los datos del cliente (cédula/RNC, nombre, dirección) y del vehículo." },
                    new() { Numero = 3, Titulo = "Generar .docx",
                            Descripcion = "El sistema reemplaza los tokens {{Nombre}}, {{VIN}}, {{Precio}}, etc. y descarga un archivo Word con el formato legal dominicano." },
                    new() { Numero = 4, Titulo = "Imprimir y firmar",
                            Descripcion = "Abra el .docx, imprima dos copias (una para cada parte), recoja las firmas y actualice el estado del documento en el expediente.",
                            Tip = "El archivo se guarda en wwwroot/uploads/vehiculos/expediente/{VIN}/ con un nombre único." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo modificar la plantilla legal?",
                            Respuesta = "Sí, edite wwwroot/plantillas/vehiculos/acto_venta_contenido.txt (texto con tokens {{TOKEN}}). El próximo .docx usará la versión nueva." }
                }
            },
            new()
            {
                Id = "expediente-pasar-pos",
                Titulo = "Pasar un Vehículo al POS",
                DescripcionCorta = "Crea un Producto espejo del vehículo para venderlo en el Punto de Venta.",
                Icono = "ri-exchange-line",
                Categoria = "Expedientes",
                CategoriaSlug = "expedientes",
                ModuloDestino = "Pasar al POS",
                ControladorDestino = "VehiculosComercializacion",
                AccionDestino = "PasarAlPos",
                ColorAcento = "info",
                TiempoEstimadoMinutos = 3,
                Nivel = "Intermedio",
                Etiquetas = new() { "POS", "producto", "duplicar", "vender" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Vehículos → Comercialización → Pasar al POS",
                            Descripcion = "En la ficha de comercialización del vehículo, clic en 'Pasar al POS'." },
                    new() { Numero = 2, Titulo = "El sistema duplica el vehículo como Producto",
                            Descripcion = "Crea un Producto con SKU 'VEH-{id}', nombre 'Marca Modelo Año (VIN)', precio de venta y costo del vehículo." },
                    new() { Numero = 3, Titulo = "Sincroniza con StocksAlmacen",
                            Descripcion = "Automáticamente crea el registro en StocksAlmacen del almacén principal, para que aparezca en /POS con stock 1." },
                    new() { Numero = 4, Titulo = "Vender en POS",
                            Descripcion = "En el Punto de Venta, escanee el SKU 'VEH-{id}' o búsquelo. La factura queda enlazada al vehículo vía línea de venta." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo borrarlo del POS después?",
                            Respuesta = "Sí, elimine el Producto desde Productos → Inventario. El vehículo conserva su identidad en el módulo Vehículos." },
                    new() { Pregunta = "¿Qué pasa si actualizo el precio del vehículo?",
                            Respuesta = "El Producto espejo mantiene su precio hasta que el operador lo actualice manualmente en Productos → Editar." }
                }
            },

            // ============== EXPEDIENTES: Gestión de Plantillas ==============
            new()
            {
                Id = "expediente-gestionar-plantillas",
                Titulo = "Gestionar plantillas de documentos",
                DescripcionCorta = "Suba sus propios archivos .docx con formato legal para Acto de Venta, Contrato, Cartas y Acuerdos. El sistema detecta los tokens {{Token}} automáticamente.",
                Icono = "ri-file-word-2-line",
                Categoria = "Expedientes",
                CategoriaSlug = "expedientes",
                ModuloDestino = "Sistema → Plantillas Expedientes",
                TiempoEstimadoMinutos = 5,
                Nivel = "Avanzado",
                Etiquetas = new() { "plantillas", "docx", "tokens", "expediente", "formato legal" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Sistema → Plantillas Expedientes",
                            Descripcion = "En el sidebar, abra Sistema → Plantillas Expedientes. Verá las 5 categorías con su estado (fallback .txt o plantilla .docx activa)." },
                    new() { Numero = 2, Titulo = "Suba su archivo .docx",
                            Descripcion = "Clic en 'Subir' sobre la categoría (ej. ActoVenta). Arrastre o seleccione su archivo Word con formato legal (tablas, secciones numeradas, imágenes). Use tokens {{NombreToken}} donde quiera insertar datos." },
                    new() { Numero = 3, Titulo = "Revisar tokens detectados",
                            Descripcion = "El sistema escanea el documento y muestra todos los {{Token}} encontrados. Edite la descripción de cada uno y marque como 'descartado' los que quiera preservar literalmente (ej. {{NOTA_LEGAL:texto sugerido}})." },
                    new() { Numero = 4, Titulo = "Activar la plantilla",
                            Descripcion = "Clic en 'Guardar y activar'. A partir de ese momento, todos los documentos nuevos de esa categoría usarán su .docx preservando el formato y reemplazando los tokens por datos reales." },
                    new() { Numero = 5, Titulo = "Generar un documento de prueba",
                            Descripcion = "Vaya al expediente de cualquier vehículo, abra la categoría (ej. Acto de Venta), genere un nuevo documento y descárguelo. Verifique que el formato se preservó y los tokens fueron reemplazados." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Qué pasa si desactivo o elimino la plantilla?",
                            Respuesta = "Los documentos vuelven a generarse con el archivo .txt por defecto (formato plano). Use esto como red de seguridad." },
                    new() { Pregunta = "¿Qué pasa con un token que no está en el diccionario?",
                            Respuesta = "Se reemplaza por texto vacío. El Admin lo ve en la lista de tokens detectados y puede decidir descartarlo o renombrarlo." },
                    new() { Pregunta = "¿Puedo tener varias plantillas para la misma categoría?",
                            Respuesta = "Sí, pero solo una puede estar activa a la vez. Al activar otra, la anterior pasa a inactiva. Las inactivas se conservan como histórico." },
                    new() { Pregunta = "¿Cómo preservo una nota legal que escribí en Word?",
                            Respuesta = "Use la sintaxis {{NOTA_LEGAL:su texto sugerido}}. El sistema captura NOTA_LEGAL como token y guarda su texto como descripción. Marque el token como 'descartado' para que se mantenga literal en el documento generado." }
                }
            },

            // ============== VEHÍCULOS: Smoke Test E2E (P0#3) ==============
            new()
            {
                Id = "vehiculo-smoke-flujo-completo",
                Titulo = "Smoke Test E2E del flujo vehicular",
                DescripcionCorta = "Valida el flujo completo de un vehículo: Recepción → Custodia → Comercialización → Pasar al POS → Expediente → POS → Facturación → Cobro. Runbook manual guiado con aserciones SQL.",
                Icono = "ri-route-line",
                Categoria = "Vehículos",
                CategoriaSlug = "vehiculos",
                ModuloDestino = "Docs/SMOKE-FLUCTO-VEHICULAR.md",
                TiempoEstimadoMinutos = 30,
                Nivel = "Avanzado",
                Etiquetas = new() { "smoke test", "E2E", "vehículo", "recepción", "custodia", "expediente", "POS", "factura", "CxC", "runbook" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Validar precondiciones (Setup)",
                            Descripcion = "Verificar ambiente DGII en Test, catálogos seed cargados (Marcas/Modelos/Colores), Sucursal y Almacén principal existentes, sesión de caja abierta, cliente de prueba con KYC completo (Cédula + Licencia o RNC empresa)." },
                    new() { Numero = 2, Titulo = "Etapa A — Recepción del vehículo",
                            Descripcion = "POST /Vehiculos/Recibir con VIN único de 17 chars. El sistema crea el vehículo en estado 'Recibido' y automáticamente crea el producto espejo 'VEH-{VIN}' (no 'VEH-{id}') con Stock=1." },
                    new() { Numero = 3, Titulo = "Etapa B — Custodia (cambiar estado)",
                            Descripcion = "POST /VehiculosCustodia/CambiarEstado/{id} con nuevoEstado='EnCustodia'. Verificar que el producto espejo se desactiva (Activo=0) — el vehículo desaparece del POS mientras esté en custodia." },
                    new() { Numero = 4, Titulo = "Etapa C — Comercialización (asignar precio)",
                            Descripcion = "POST /VehiculosComercializacion/Precios/{id} con tipoPrecio='VentaPublico' y un monto. Esto crea una entrada en VehiculoPrecios y popula Vehiculo.PrecioVentaPublico." },
                    new() { Numero = 5, Titulo = "Etapa D — Pasar al POS",
                            Descripcion = "POST /Vehiculos/SincronizarProductoEspejo/{id} + POST .../CambiarEstado/{id} con nuevoEstado='ListoParaVenta' o 'Disponible'. Producto espejo Activo=true, Stock=1. (Gap conocido: el botón visual 'Pasar al POS' no está implementado en Comercialización; ejecutar el endpoint manualmente.)" },
                    new() { Numero = 6, Titulo = "Etapa E — Expediente (Acto de Venta)",
                            Descripcion = "GET /VehiculosExpedienteActoVenta/Generar?vehiculoId={id}&clienteId={id} → POST con precio y métodoPago. Genera el .docx, persiste en VehiculoDocumentos con TipoDocumento='ActoVenta' y registra evento DocumentoGenerado en el timeline." },
                    new() { Numero = 7, Titulo = "Etapa F — Venta en POS",
                            Descripcion = "GET /POS → buscar 'VEH-{VIN}' → Agregar al carrito → POST /POS/ProcesarPago con CondicionPago (Contado/Crédito) y TipoNcf (01=E31, 02=E32). Tras la venta: Vehiculo.Estado='Vendido', producto espejo desactivado, FacturaLinea.VehiculoId poblado, UnidadMedida='43' (DGII: Vehículo)." },
                    new() { Numero = 8, Titulo = "Etapa G — Cobro / Cuentas por Cobrar",
                            Descripcion = "Si la venta fue a crédito (TipoPago=2): CxC creada automáticamente con SaldoPendiente = factura.Total y FechaVencimiento = FechaEmision + ConfiguracionEmpresa.DiasPlazoCredito. Verificar en GET /CuentasPorCobrar filtrando por estado='Pendiente'." },
                    new() { Numero = 9, Titulo = "Verificación SQL final",
                            Descripcion = "Ejecutar las 5 queries SQL consolidadas en la sección 5 del runbook. Todas deben coincidir con el resultado esperado: Vehiculo.Estado='Vendido', Producto.Codigo='VEH-{VIN}' con Activo=false, CuentasPorCobrar.Estado='Pendiente' (si fue crédito)." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Cuánto tiempo toma el flujo completo?",
                            Respuesta = "≤ 30 minutos para las 7 etapas con un operador entrenado. Cada paso individual ≤ 2 minutos en condiciones normales." },
                    new() { Pregunta = "¿Puedo automatizarlo con xUnit o Moq?",
                            Respuesta = "Hoy no. El proyecto no tiene proyecto de tests automatizados para el flujo vehicular. El runbook es 100% manual y está pensado para validar side-effects complejos (sync producto espejo, desactivación al vender, generación de CxC) que requieren verificación humana." },
                    new() { Pregunta = "¿Y los stubs de Expedientes (CartaRuta/CartaCompromiso/AcuerdoPago)?",
                            Respuesta = "No están cubiertos por este runbook. Cada uno tendría su propio flujo con KYC distinto (CartaRuta: Cédula+Licencia; CartaCompromiso: solo Cédula; AcuerdoPago: Cédula+CédulaRef+Licencia+CartaSaldoFinanciera). El runbook base cubre ActoVenta + variante a ContratoCompraventa." },
                    new() { Pregunta = "¿Cómo rollbackeo después del smoke test?",
                            Respuesta = "Hay 3 opciones documentadas en la sección 6 del runbook: (a) Devolución rápida con POST /POS/ProcesarDevolucion?tipoDevolucionFiscal=stock, (b) Reversión con NC E34 vía Facturas/Firmar, o (c) Borrado total por SQL en cascada (orden importa: CxC → Factura → Producto espejo → Vehículo)." },
                    new() { Pregunta = "¿El runbook cubre DGII real?",
                            Respuesta = "No. Asume ambiente TesteCF y verifica que el eNCF se consumió del rango activo, pero NO valida la respuesta de la API DGII. Para eso existe el smoke test de DGII en /DGIIValidacion/SmokeTest (P0#2-C)." }
                }
            },

            // ============== DMS FLAGSHIP: PRE-EVALUACIÓN DE CRÉDITO ==============
            new()
            {
                Id = "solicitudes-preevaluacion",
                Titulo = "Simulador y Pre-Evaluación de Financiamiento",
                DescripcionCorta = "Calcula la cuota mensual para el cliente según el costo del vehículo, tasa de la financiera y el inicial aportado.",
                Icono = "ri-calculator-line",
                Categoria = "Financiamiento",
                CategoriaSlug = "financiamiento",
                ModuloDestino = "Pre-Evaluación",
                ControladorDestino = "SolicitudesFinanciamiento",
                AccionDestino = "PreEvaluacion",
                ColorAcento = "purple",
                TiempoEstimadoMinutos = 4,
                Nivel = "Básico",
                Etiquetas = new() { "pre-evaluación", "financiamiento", "simulador", "cuota", "inicial", "banco", "tasa" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Pre-Evaluación desde el menú DMS",
                            Descripcion = "Haz clic en 'Pre-Evaluación' en la barra lateral fija del DMS o accede a /SolicitudesFinanciamiento/PreEvaluacion." },
                    new() { Numero = 2, Titulo = "Seleccionar Cliente y Vehículo",
                            Descripcion = "Elige el cliente y el vehículo en inventario. El precio de venta al público se cargará automáticamente en el campo de costo." },
                    new() { Numero = 3, Titulo = "Seleccionar la Financiera Aliada",
                            Descripcion = "Elige una entidad (Banco Popular, BHD, Banreservas, Scotiabank, CreceAuto, etc.). El sistema auto-completará su tasa mensual (ej. 1.30%) y plazo máximo." },
                    new() { Numero = 4, Titulo = "Ingresar el Inicial aportado",
                            Descripcion = "Ingresa el monto que el cliente dará como inicial (ej. RD$ 150,000 de RD$ 900,000). El simulador calculará el % cubierto y el monto neto a financiar (RD$ 750,000)." },
                    new() { Numero = 5, Titulo = "Simular y ver desglose en vivo",
                            Descripcion = "El sistema calcula al instante la cuota mensual fija (sistema francés), desglose de interés mensual, costo total y tabla de amortización." },
                    new() { Numero = 6, Titulo = "Radicar Solicitud Formal",
                            Descripcion = "Con un solo clic puedes convertir la pre-evaluación en una Solicitud de Financiamiento formal con el expediente KYC del cliente adjunto." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Cómo se calculan las tasas mensuales y anuales?",
                            Respuesta = "Si la financiera maneja una tasa mensual (ej. 1.30% mensual), el sistema calcula la cuota fija mensual amortizada. También puedes ingresar la tasa anual equivalente." },
                    new() { Pregunta = "¿Qué pasa si el inicial es menor al mínimo exigido por el banco?",
                            Respuesta = "El sistema mostrará una advertencia amarilla indicando que el inicial está por debajo del % mínimo requerido por esa financiera." }
                }
            },

            // ============== DMS FLAGSHIP: GESTORÍA DGII Y TRASPASOS (2%) ==============
            new()
            {
                Id = "vehiculos-gestoria-dgii",
                Titulo = "Gestoría DGII y Traspaso de Matrícula (2%)",
                DescripcionCorta = "Control de trámites de transferencia vehicular ante la DGII, cálculo del 2% y checklist de matrícula.",
                Icono = "ri-government-line",
                Categoria = "Vehículos",
                CategoriaSlug = "vehiculos",
                ModuloDestino = "Gestoría DGII",
                ControladorDestino = "VehiculosGestoria",
                AccionDestino = "Index",
                ColorAcento = "info",
                TiempoEstimadoMinutos = 6,
                Nivel = "Intermedio",
                Etiquetas = new() { "DGII", "traspaso", "matrícula", "2%", "impuesto transferencia", "gestoría" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Gestoría DGII (2%)",
                            Descripcion = "Accede a /VehiculosGestoria desde el menú lateral para ver el tablero de trámites de traspaso en curso." },
                    new() { Numero = 2, Titulo = "Iniciar Nuevo Trámite de Traspaso",
                            Descripcion = "Haz clic en 'Nuevo Trámite' y selecciona el vehículo vendido y el nuevo propietario (comprador)." },
                    new() { Numero = 3, Titulo = "Cálculo del 2% de Transferencia",
                            Descripcion = "El sistema calcula automáticamente el impuesto del 2% sobre el valor del vehículo o el avalúo de la tabla oficial de la DGII." },
                    new() { Numero = 4, Titulo = "Cargar Checklist de Documentos Legales",
                            Descripcion = "Verifica y adjunta: Matrícula original, Acto de Venta legalizado y sellado por Notario, Cédulas/RNC de vendedor y comprador, y Marbete al día." },
                    new() { Numero = 5, Titulo = "Actualizar Estatus del Trámite",
                            Descripcion = "Controla el flujo de avance: En Preparación → Radicado en DGII → En Revisión → Matrícula Nueva Emitida → Entregado al Cliente.",
                            Tip = "El sistema registra el número de recibo de la DGII y la fecha estimada de entrega." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Quién paga el 2% de transferencia?",
                            Respuesta = "Generalmente el comprador, pero puede registrarse como costo de gestoría asumido por el dealer si así se negoció en el contrato." },
                    new() { Pregunta = "¿Qué pasa si la DGII observa o rechaza el expediente?",
                            Respuesta = "Puedes marcar el trámite como 'Observado' y registrar el motivo (ej. falta de firma de cónyuge o sello notarial) para corregirlo rápidamente." }
                }
            },

            // ============== DMS FLAGSHIP: ASOCIACIÓN CLIENTE-VEHÍCULO EN EXPEDIENTES ==============
            new()
            {
                Id = "expediente-carga-cliente",
                Titulo = "Carga Inteligente de Vehículos por Cliente en Expedientes",
                DescripcionCorta = "Filtro automático de vehículos comprados por el cliente al redactar Actos de Venta, Contratos y Cartas.",
                Icono = "ri-archive-stack-line",
                Categoria = "Expedientes",
                CategoriaSlug = "expedientes",
                ModuloDestino = "Expedientes",
                ControladorDestino = "VehiculosExpedienteActoVenta",
                AccionDestino = "Generar",
                ColorAcento = "purple",
                TiempoEstimadoMinutos = 4,
                Nivel = "Básico",
                Etiquetas = new() { "expediente", "cliente", "vehículo comprado", "acto de venta", "contrato", "parqueo" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Abrir cualquier generador legal de Expedientes",
                            Descripcion = "Ve a Acto de Venta, Contrato Compra-Venta, Carta de Ruta, Carta Compromiso o Acuerdo de Pago." },
                    new() { Numero = 2, Titulo = "Seleccionar un Cliente en el selector",
                            Descripcion = "Elige el cliente. El sistema hace una consulta asíncrona inteligente para detectar sus compras previas." },
                    new() { Numero = 3, Titulo = "Si el cliente TIENE compras registradas",
                            Descripcion = "Se listan automáticamente sus vehículos comprados con el tag 🚘 [Comprado], se auto-selecciona el vehículo y se carga su precio de venta, chasis, placa y ubicación en patio." },
                    new() { Numero = 4, Titulo = "Si el cliente NO tiene compras en el sistema",
                            Descripcion = "Se muestra el aviso: '⚠️ Aviso: El cliente [Nombre] no tiene compras de vehículos registradas en el sistema. Puedes seleccionar un vehículo disponible en inventario.' y se cargan los vehículos disponibles con 🚗 [Inventario]." },
                    new() { Numero = 5, Titulo = "Ficha de Ubicación en Patio",
                            Descripcion = "Verifica la ficha en vivo que muestra el Almacén, Fila y Posición en el parqueo donde se encuentra el vehículo físicamente." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo generar un contrato a un cliente antes de facturarle?",
                            Respuesta = "Sí. El sistema te permite elegir cualquier vehículo disponible en stock de inventario si el cliente aún no tiene la factura emitida." },
                    new() { Pregunta = "¿En qué formatos se generan los documentos?",
                            Respuesta = "En Word (.docx) 100% editable con formato legal dominicano y tablas formateadas, listo para imprimir y firmar." }
                }
            },

            // ============== DMS FLAGSHIP: INSPECCIÓN PATIO Y SVG ==============
            new()
            {
                Id = "vehiculos-inspeccion-svg",
                Titulo = "Inspección Móvil de Patio y Diagrama 360° SVG",
                DescripcionCorta = "Checklist táctil de 25+ puntos y marcado visual de abolladuras y rayones sobre el diagrama del vehículo.",
                Icono = "ri-survey-line",
                Categoria = "Vehículos",
                CategoriaSlug = "vehiculos",
                ModuloDestino = "Inspección Patio",
                ControladorDestino = "VehiculosInspeccion",
                AccionDestino = "Index",
                ColorAcento = "warning",
                TiempoEstimadoMinutos = 5,
                Nivel = "Intermedio",
                Etiquetas = new() { "inspección", "patio", "SVG", "daños", "rayones", "checklist", "móvil" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Abrir Inspección desde un móvil o tablet",
                            Descripcion = "Ve a Operaciones & Catálogos → Inspección Patio & SVG (/VehiculosInspeccion)." },
                    new() { Numero = 2, Titulo = "Seleccionar Vehículo y Tipo de Inspección",
                            Descripcion = "Elige si es una Inspección de Recepción (ingreso al patio), de Entrega a Cliente o de Rutina." },
                    new() { Numero = 3, Titulo = "Marcar Checklist de 25+ Puntos",
                            Descripcion = "Revisa fluidos, luces, marbete, kilometraje, llanta de repuesto, gato, llave de ruedas, aire acondicionado y condición de neumáticos." },
                    new() { Numero = 4, Titulo = "Tocar en el Diagrama SVG para marcar daños",
                            Descripcion = "Toca cualquier parte del diagrama interactivo del vehículo (puertas, bumper, capó, techo, baúl) para registrar rayones o golpes con su grado de severidad." },
                    new() { Numero = 5, Titulo = "Adjuntar Fotos y Firmar",
                            Descripcion = "Toma fotos de los detalles con la cámara del dispositivo y guarda la inspección firmada digitalmente en el expediente." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿La inspección queda guardada en el expediente?",
                            Respuesta = "Sí, se guarda en VehiculoInspecciones y aparece en la pestaña de Expediente del vehículo como constancia histórica." }
                }
            },

            // ============== DMS FLAGSHIP: SINDICACIÓN WEB Y WHATSAPP ==============
            new()
            {
                Id = "vehiculos-sindicacion-web",
                Titulo = "Sindicación a Portales y Catálogo WhatsApp",
                DescripcionCorta = "Publica vehículos en SuperCarros, Corotos, Facebook y comparte fichas por WhatsApp con un solo clic.",
                Icono = "ri-share-forward-box-line",
                Categoria = "Vehículos",
                CategoriaSlug = "vehiculos",
                ModuloDestino = "Sindicación Web",
                ControladorDestino = "VehiculosSindicacion",
                AccionDestino = "Index",
                ColorAcento = "success",
                TiempoEstimadoMinutos = 3,
                Nivel = "Básico",
                Etiquetas = new() { "sindicación", "WhatsApp", "SuperCarros", "Corotos", "Facebook", "publicación", "redes" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a Sindicación Web",
                            Descripcion = "Accede a /VehiculosSindicacion desde el menú superior del DMS." },
                    new() { Numero = 2, Titulo = "Explorar catálogo de vehículos disponibles",
                            Descripcion = "Visualiza las fichas con fotos, precios de oferta, kilometraje y especificaciones." },
                    new() { Numero = 3, Titulo = "Generar Ficha Comercial de WhatsApp",
                            Descripcion = "Haz clic en el botón verde 'WhatsApp'. El sistema arma un mensaje listo con emojis, precio, inicial estimado, cuota mensual y enlace web." },
                    new() { Numero = 4, Titulo = "Enviar al Cliente con 1 Clic",
                            Descripcion = "Haz clic en 'Abrir WhatsApp' para iniciar la conversación en WhatsApp Web o en tu celular de forma inmediata.",
                            Tip = "También puedes sincronizar con el feed XML para alimentar SuperCarros y portales de clasificados automáticamente." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿El mensaje de WhatsApp incluye los datos de financiamiento?",
                            Respuesta = "Sí, incluye el precio total, el inicial sugerido y la cuota estimada calculada con las financieras aliadas." }
                }
            },

            // ============== DMS FLAGSHIP: CRM Y TEST DRIVE ==============
            new()
            {
                Id = "vehiculos-crm-pipeline",
                Titulo = "CRM Vehicular y Pruebas de Manejo (Test Drive)",
                DescripcionCorta = "Embudo comercial de prospectos, agendamiento de pruebas de manejo y cartas de responsabilidad.",
                Icono = "ri-user-star-line",
                Categoria = "Vehículos",
                CategoriaSlug = "vehiculos",
                ModuloDestino = "CRM & Test Drive",
                ControladorDestino = "VehiculosCrm",
                AccionDestino = "Index",
                ColorAcento = "warning",
                TiempoEstimadoMinutos = 5,
                Nivel = "Intermedio",
                Etiquetas = new() { "CRM", "prospectos", "leads", "test drive", "prueba de manejo", "embudo", "pipeline" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Ir a CRM & Test Drive",
                            Descripcion = "Abre /VehiculosCrm para ver el tablero Kanban con las etapas de ventas de prospectos." },
                    new() { Numero = 2, Titulo = "Registrar un Nuevo Lead / Prospecto",
                            Descripcion = "Captura nombre, teléfono, vehículo de interés, presupuesto y canal de contacto (WhatsApp, Web, Salón de Ventas)." },
                    new() { Numero = 3, Titulo = "Agendar Test Drive",
                            Descripcion = "Selecciona el vehículo, registra la fecha/hora, adjunta foto de la licencia de conducir del cliente y captura el kilometraje y combustible inicial." },
                    new() { Numero = 4, Titulo = "Firmar Carta de Responsabilidad",
                            Descripcion = "El cliente firma la carta de descargo para la prueba de manejo." },
                    new() { Numero = 5, Titulo = "Cierre del Test Drive y Calificación",
                            Descripcion = "Al retornar el vehículo, registra el kilometraje final y califica el interés del cliente (Alta, Media, Baja) para avanzar a Pre-Evaluación o Cierre." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Qué pasa si la licencia del cliente está vencida?",
                            Respuesta = "El sistema emite una alerta roja y no permite registrar el Test Drive por motivos de seguridad y cobertura de póliza de seguro." }
                }
            },

            // ============== FACTURACIÓN: FISCAL VS RECIBO INTERNO ==============
            new()
            {
                Id = "facturacion-rnc-fiscal",
                Titulo = "Facturación con RNC / Fiscal vs Recibo sin Comprobante",
                DescripcionCorta = "Cuándo emitir facturas con e-CF (E31/E32) y cuándo utilizar recibos comerciales sin valor fiscal en República Dominicana.",
                Icono = "ri-file-list-3-line",
                Categoria = "Facturación",
                CategoriaSlug = "facturacion",
                ModuloDestino = "Facturación",
                ControladorDestino = "Facturas",
                AccionDestino = "Create",
                ColorAcento = "success",
                TiempoEstimadoMinutos = 4,
                Nivel = "Básico",
                Etiquetas = new() { "RNC", "e-CF", "factura fiscal", "recibo interno", "DGII", "consumidor final", "E31", "E32" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Determinar el tipo de cliente",
                            Descripcion = "Si el cliente es una empresa o persona física con RNC que necesita deducir ITBIS/gastos, o si es un comprador sin RNC." },
                    new() { Numero = 2, Titulo = "Cliente con RNC (Crédito Fiscal - E31)",
                            Descripcion = "Selecciona 'Crédito Fiscal (E31)'. El sistema valida el RNC ante el padrón oficial de la DGII y emite el comprobante electrónico fiscal con e-NCF." },
                    new() { Numero = 3, Titulo = "Consumidor Final (Consumo - E32)",
                            Descripcion = "Para personas físicas que compran para uso personal sin RNC tributario. Emite el e-NCF de consumo (E32)." },
                    new() { Numero = 4, Titulo = "Sin Factura Fiscal (Recibo Interno)",
                            Descripcion = "Si el cliente no tiene RNC o la transacción es interna/recibo de pago sin e-CF, selecciona 'Sin factura fiscal'. El sistema genera un recibo de cobro con numeración interna sin consumir rangos de la DGII." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Puedo cambiar el tipo de comprobante después de emitido?",
                            Respuesta = "No directamente. Si se emitió un comprobante fiscal con error, se debe emitir una Nota de Crédito (E34) para anularlo y emitir el correcto." },
                    new() { Pregunta = "¿Los recibos sin factura fiscal entran al 607?",
                            Respuesta = "Solo las transacciones con comprobantes fiscales (e-CF o NCF) se reportan a la DGII en los formatos 606 y 607." }
                }
            },

            // ============== VEHÍCULOS: CUSTODIA Y REPOSEÍDOS POR FINANCIERAS ==============
            new()
            {
                Id = "vehiculos-custodia-reposeidos",
                Titulo = "Custodia y Vehículos Reposeídos por Financieras",
                DescripcionCorta = "Recepción fotográfica pericial, diagnóstico de motor, control de plazos de gracia y pase automático a venta.",
                Icono = "ri-parking-box-fill",
                Categoria = "Vehículos",
                CategoriaSlug = "vehiculos",
                ModuloDestino = "Custodia & Financieras",
                ControladorDestino = "VehiculosCustodia",
                AccionDestino = "Index",
                ColorAcento = "purple",
                TiempoEstimadoMinutos = 5,
                Nivel = "Intermedio",
                Etiquetas = new() { "custodia", "financiera", "reposeído", "incautado", "deudor", "gracia", "parqueo", "motor prende", "fotos recepcion", "pase a venta" },
                Pasos = new()
                {
                    new() { Numero = 1, Titulo = "Registrar Nueva Recepción",
                            Descripcion = "Ingresa a /VehiculosCustodia y haz clic en '+ Nueva Recepción de Custodia'." },
                    new() { Numero = 2, Titulo = "Datos de la Financiera y Titular Anterior",
                            Descripcion = "Selecciona la entidad financiera propietaria de la garantía, ingresa el número de expediente legal y los datos del cliente deudor." },
                    new() { Numero = 3, Titulo = "Diagnóstico Mecánico y Fotos Periciales",
                            Descripcion = "Evalúa si el motor prende (Sí/No/Falla), nivel de combustible, kilometraje de entrada y sube las 8 fotos guiadas (Exterior 4 lados, Tablero, Asientos, Compartimiento Motor y Acta de Incautación)." },
                    new() { Numero = 4, Titulo = "Fijar Fecha Límite de Gracia y Ubicación",
                            Descripcion = "Ingresa la fecha pactada con la financiera para el pago del deudor y asigna el patio, fila y número de parqueo." },
                    new() { Numero = 5, Titulo = "Monitoreo con Semáforo y Pase a Venta",
                            Descripcion = "El tablero clasifica los vehículos en Vigentes (🟢), Por Vencer (🟡) y Vencidos (🔴). Si vence el plazo sin pago, haz clic en 'Poner a la Venta en el Dealer' para fijar el precio y habilitarlo en el POS e inventario." }
                },
                PreguntasFrecuentes = new()
                {
                    new() { Pregunta = "¿Qué ocurre si el cliente moroso paga a la financiera?",
                            Respuesta = "Se abre la ficha de custodia y se hace clic en 'Devolver a Propietario', registrando el número de Carta de Saldo emitida por el banco." },
                    new() { Pregunta = "¿Dónde consulto los días acumulados en patio para cobrar parqueo?",
                            Respuesta = "En el módulo 'Reporte de Custodia' (/VehiculosReportes/Custodia) puedes ver el total de días y liquidación de tarifa diaria por financiera." }
                }
            }
        };
    }
}

