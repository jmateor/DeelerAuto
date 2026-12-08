/**
 * POS App - Facturapro
 * Módulo de Punto de Venta
 */

// Datos inyectados desde la vista via window.posData
const posData = window.posData || {};

// ========================================
// VARIABLES GLOBALES
// ========================================
let carritoActual = posData.carrito || [];
let totalActual = posData.total || 0;
let descuentoGlobalActual = posData.descuento || 0;
let carritoCount = posData.count || 0;
let categoriaActual = 0;
let terminoBusqueda = '';
let filtroStockAlto = false;
const tasaUSDGlobal = posData.tasaUSD || 58.50;
let monedaSeleccionada = 'DOP';
let pasoActual = 1;
let sesionCierreId = null;

function getToken() {
    const input = document.querySelector('input[name="__RequestVerificationToken"]');
    return input ? input.value : '';
}

// ========================================
// FUNCIONES DEL CARRITO
// ========================================
function agregarAlCarrito(productoId) {
    fetch('/POS/AgregarAlCarrito', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getToken()
        },
        body: `productoId=${productoId}&cantidad=1`
    })
    .then(response => response.json())
    .then(data => {
        if (data.success) {
            location.reload();
        } else {
            mostrarNotificacion(data.message, 'danger');
        }
    })
    .catch(error => {
        console.error('Error:', error);
        mostrarNotificacion('Error al agregar producto', 'danger');
    });
}

function actualizarCantidad(productoId, cambio) {
    const item = carritoActual.find(i => (i.productoId || i.ProductoId) === productoId);
    if (!item) return;

    const nuevaCantidad = (item.cantidad || item.Cantidad) + cambio;

    if (nuevaCantidad < 1) {
        eliminarDelCarrito(productoId);
        return;
    }

    fetch(`/POS/ActualizarCantidad?productoId=${productoId}&cantidad=${nuevaCantidad}`, {
        method: 'POST',
        headers: {
            'RequestVerificationToken': getToken()
        }
    })
    .then(response => response.json())
    .then(data => {
        if (data.success) {
            location.reload();
        } else {
            mostrarNotificacion(data.message, 'danger');
        }
    })
    .catch(error => {
        console.error('Error:', error);
        mostrarNotificacion('Error al actualizar cantidad', 'danger');
    });
}

function aplicarDescuentoGlobal(monto) {
    if (monto < 0) {
        mostrarNotificacion('El descuento no puede ser negativo', 'warning');
        return;
    }

    fetch(`/POS/AplicarDescuentoGlobal?monto=${monto}`, {
        method: 'POST',
        headers: {
            'RequestVerificationToken': getToken()
        }
    })
    .then(response => response.json())
    .then(data => {
        if (data.success) {
            location.reload();
        } else {
            mostrarNotificacion(data.message, 'danger');
        }
    })
    .catch(error => {
        console.error('Error:', error);
        mostrarNotificacion('Error al aplicar descuento', 'danger');
    });
}

function eliminarDelCarrito(productoId) {
    fetch('/POS/EliminarDelCarrito', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getToken()
        },
        body: `productoId=${productoId}`
    })
    .then(response => response.json())
    .then(data => {
        if (data.success) {
            location.reload();
        }
    })
    .catch(error => {
        console.error('Error:', error);
        mostrarNotificacion('Error al eliminar del carrito', 'danger');
    });
}

function limpiarCarrito() {
    Confirm.show({
        title: '¿Limpiar el carrito?',
        message: 'Se eliminarán todos los productos agregados. Esta acción no se puede deshacer.',
        type: 'warning',
        confirmText: 'Sí, limpiar',
        confirmClass: 'btn-warning'
    }).then(ok => {
        if (!ok) return;
        fetch('/POS/LimpiarCarrito', {
            method: 'POST',
            headers: {
                'RequestVerificationToken': getToken()
            }
        })
        .then(() => {
            location.reload();
        })
        .catch(error => {
            console.error('Error:', error);
            mostrarNotificacion('Error al limpiar carrito', 'danger');
        });
    });
}

// ========================================
// BÚSQUEDA Y FILTRADO
// ========================================
let busquedaTimeout;
function initBusqueda() {
    const buscarInput = document.getElementById('buscarProducto');
    if (buscarInput) {
        buscarInput.addEventListener('input', function(e) {
            clearTimeout(busquedaTimeout);
            terminoBusqueda = e.target.value.toLowerCase();
            busquedaTimeout = setTimeout(() => filtrarProductos(), 300);
        });
    }
}

function filtrarProductos() {
    const grid = document.getElementById('productosGrid');
    const noResults = document.getElementById('noResults');

    if (!grid || !noResults) return;

    if (window.Skeleton && window.Skeleton.show) {
        window.Skeleton.show('#productosGrid', 'product', 8);
    }
    noResults.style.display = 'none';
    grid.style.display = 'grid';

    fetch('/POS/FiltrarProductos', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getToken()
        },
        body: `categoriaId=${categoriaActual}&termino=${encodeURIComponent(terminoBusqueda)}&soloStock=${filtroStockAlto}`
    })
    .then(response => response.json())
    .then(productos => {
        if (!Array.isArray(productos) || productos.length === 0) {
            grid.style.display = 'none';
            noResults.style.display = 'flex';
            if (window.Skeleton && window.Skeleton.hide) {
                window.Skeleton.hide('#productosGrid', '');
            }
            return;
        }

        grid.style.display = 'grid';
        noResults.style.display = 'none';

        const html = productos.map(p => {
            const id = p.id || p.Id;
            const nombre = p.nombre || p.Nombre;
            const precio = p.precio || p.Precio;
            const stock = p.stock || p.Stock;
            const sinStock = p.sinStock || p.SinStock || stock <= 0;
            const stockBajo = !sinStock && (p.stockBajo || p.StockBajo || stock <= 5);
            const icono = p.icono || p.Icono || 'ri-box-3-line';
            const inCart = carritoActual.some(c => (c.productoId || c.ProductoId) === id);

            return `
                <div class="pos-product-card ${inCart ? 'in-cart' : ''} ${sinStock ? 'sin-stock' : ''}"
                     data-producto-id="${id}">
                    <div class="pos-product-image"><i class="${icono}"></i></div>
                    <div class="pos-product-info">
                        <h6 class="pos-product-name" title="${nombre}">${nombre}</h6>
                        <span class="pos-product-price">${new Intl.NumberFormat('es-DO', { style: 'currency', currency: 'DOP' }).format(precio)}</span>
                        <span class="pos-product-stock ${sinStock ? 'sin-stock' : stockBajo ? 'low' : ''}">
                            <i class="${sinStock ? 'ri-close-circle-line' : stockBajo ? 'ri-alert-line' : 'ri-check-line'}"></i>
                            ${sinStock ? 'Sin stock' : stock}
                        </span>
                    </div>
                </div>`;
        }).join('');

        if (window.Skeleton && window.Skeleton.hide) {
            window.Skeleton.hide('#productosGrid', html);
        } else {
            grid.innerHTML = html;
        }
    })
    .catch(error => {
        console.error('Error:', error);
        if (window.Skeleton && window.Skeleton.hide) {
            window.Skeleton.hide('#productosGrid', '');
        }
        if (grid) grid.style.display = 'none';
        if (noResults) {
            noResults.style.display = 'flex';
            noResults.innerHTML = `
                <i class="ri-wifi-off-line" style="font-size:3rem;opacity:.4"></i>
                <h5>Error de conexión</h5>
                <p>No se pudieron cargar los productos</p>`;
        }
    });
}

// ========================================
// CATEGORÍAS
// ========================================
function cargarCategorias() {
    const container = document.getElementById('categoriasList');
    if (!container) return;

    if (window.Skeleton && window.Skeleton.show) {
        window.Skeleton.show('#categoriasList', 'category', 5);
    }

    fetch('/POS/GetCategorias')
        .then(r => {
            if (!r.ok) throw new Error('Error al cargar categorías');
            return r.json();
        })
        .then(categorias => {
            let html = '';

            html += `<div class="pos-categoria-chip active" data-categoria="0" onclick="seleccionarCategoria(0, this)">
                        <i class="ri-apps-line me-1"></i>Todos
                     </div>`;

            if (Array.isArray(categorias)) {
                categorias.forEach(cat => {
                    html += `<div class="pos-categoria-chip" data-categoria="${cat.id}" onclick="seleccionarCategoria(${cat.id}, this)">
                                ${cat.nombre}
                             </div>`;
                });
            }

            if (window.Skeleton && window.Skeleton.hide) {
                window.Skeleton.hide('#categoriasList', html);
            } else {
                container.innerHTML = html;
            }
        })
        .catch(error => {
            console.error('Error:', error);
            if (window.Skeleton && window.Skeleton.hide) {
                window.Skeleton.hide('#categoriasList', '');
            }
            if (container) {
                container.innerHTML = `<div class="pos-categoria-chip active" data-categoria="0" onclick="seleccionarCategoria(0, this)">
                    <i class="ri-apps-line me-1"></i>Todos
                </div>`;
            }
        });
}

function seleccionarCategoria(id, btn) {
    categoriaActual = id;
    document.querySelectorAll('.pos-categoria-chip').forEach(b => b.classList.remove('active'));
    btn.classList.add('active');
    filtrarProductos();
}

// ========================================
// CÓDIGO DE BARRAS
// ========================================
let barcodeTimeout;
function initBarcode() {
    const scanInput = document.getElementById('scanBarcode');
    if (!scanInput) return;

    scanInput.addEventListener('input', function(e) {
        clearTimeout(barcodeTimeout);
        barcodeTimeout = setTimeout(() => {
            const codigo = e.target.value.trim();
            if (codigo.length >= 3) {
                procesarCodigoBarras(codigo);
            }
        }, 150);
    });

    scanInput.addEventListener('keypress', function(e) {
        if (e.key === 'Enter') {
            e.preventDefault();
            clearTimeout(barcodeTimeout);
            const codigo = e.target.value.trim();
            if (codigo.length >= 3) {
                procesarCodigoBarras(codigo);
            }
        }
    });
}

function procesarCodigoBarras(codigo) {
    fetch('/POS/AgregarPorCodigoBarras', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getToken()
        },
        body: `codigoBarras=${encodeURIComponent(codigo)}`
    })
    .then(response => response.json())
    .then(data => {
        const scanInput = document.getElementById('scanBarcode');
        if (data.success) {
            if (scanInput) scanInput.value = '';
            location.reload();
        } else {
            mostrarNotificacion(data.message, 'danger');
            if (scanInput) scanInput.value = '';
        }
    })
    .catch(error => {
        console.error('Error:', error);
        mostrarNotificacion('Error al procesar código de barras', 'danger');
        const scanInput = document.getElementById('scanBarcode');
        if (scanInput) scanInput.value = '';
    });
}

// ========================================
// WIZARD DEL MODAL DE PAGO (3 PASOS)
// ========================================
function limpiarFeedbackWizardPaso1() {
    const sel = document.getElementById('clienteSelectPaso1');
    if (sel) sel.classList.remove('is-invalid');

    const ayuda = document.getElementById('clienteAyudaPaso1');
    if (ayuda) ayuda.classList.add('d-none');

    const banner = document.getElementById('bannerValidacionPaso1');
    if (banner) banner.classList.add('d-none');
}

function mostrarRequerirClientePaso1() {
    const msg = 'Debe seleccionar un cliente (o crear uno rápido con +) antes de continuar.';
    mostrarNotificacion('Seleccione un cliente', 'warning');

    const sel = document.getElementById('clienteSelectPaso1');
    if (sel) {
        sel.classList.add('is-invalid');
        try { sel.focus(); } catch { /* modo lectura etc. */ }
    }

    const ayuda = document.getElementById('clienteAyudaPaso1');
    if (ayuda) ayuda.classList.remove('d-none');

    const banner = document.getElementById('bannerValidacionPaso1');
    const txt = document.getElementById('bannerValidacionPaso1Text');
    if (banner && txt) {
        txt.textContent = msg;
        banner.classList.remove('d-none');
    }
}

function cambiarPaso(direccion) {
    if (direccion === 1 && !validarPasoActual(pasoActual)) {
        return;
    }

    if (pasoActual === 1 && direccion === 1) {
        limpiarFeedbackWizardPaso1();
    }

    const pasoSiguiente = pasoActual + direccion;

    const pasoActualEl = document.getElementById(`paso${pasoActual}`);
    if (pasoActualEl) pasoActualEl.style.display = 'none';

    const circleActual = document.querySelector(`.step-item[data-step="${pasoActual}"] .step-circle`);
    if (circleActual) circleActual.classList.replace('bg-primary', 'bg-success');

    if (pasoSiguiente <= 3) {
        const pasoSiguienteEl = document.getElementById(`paso${pasoSiguiente}`);
        if (pasoSiguienteEl) pasoSiguienteEl.style.display = 'block';
        pasoActual = pasoSiguiente;

        document.querySelectorAll('.step-item').forEach((item, idx) => {
            const stepNum = idx + 1;
            const circle = item.querySelector('.step-circle');
            if (!circle) return;
            if (stepNum === pasoActual) {
                circle.classList.remove('bg-secondary', 'bg-success');
                circle.classList.add('bg-primary');
            } else if (stepNum < pasoActual) {
                circle.classList.remove('bg-secondary', 'bg-primary');
                circle.classList.add('bg-success');
            } else {
                circle.classList.remove('bg-primary', 'bg-success');
                circle.classList.add('bg-secondary');
            }
        });

        actualizarBotonesWizard();

        if (pasoActual === 3) {
            actualizarResumenPaso3();
        }
    }
}

function validarPasoActual(paso) {
    if (paso === 1) {
        const clienteSelect = document.getElementById('clienteSelectPaso1');
        if (!clienteSelect || !clienteSelect.value) {
            mostrarRequerirClientePaso1();
            return false;
        }
    } else if (paso === 2) {
        const condicion = document.querySelector('input[name="CondicionPago"]:checked');
        const metodo = document.querySelector('input[name="MetodoPago"]:checked');

        if (!condicion) {
            mostrarNotificacion('Seleccione condición de pago', 'warning');
            return false;
        }

        if (condicion.value !== 'Crédito' && !metodo) {
            mostrarNotificacion('Seleccione método de pago', 'warning');
            return false;
        }

        if (metodo && metodo.value === 'Efectivo' && condicion.value !== 'Crédito') {
            const montoRecibido = parseFloat(document.getElementById('montoRecibido')?.value) || 0;
            const currentTasa = parseFloat(document.getElementById('inputTasaCambio')?.value) || tasaUSDGlobal;
            const totalEnMoneda = monedaSeleccionada === 'USD' ?
                Math.round(totalActual / currentTasa * 100) / 100 : totalActual;

            if (montoRecibido < totalEnMoneda - 0.01) {
                mostrarNotificacion('El monto recibido es insuficiente', 'danger');
                const montoInput = document.getElementById('montoRecibido');
                if (montoInput) montoInput.focus();
                return false;
            }
        }

        if (metodo && metodo.value === 'Mixto' && condicion.value !== 'Crédito') {
            const efectivo = parseFloat(document.getElementById('montoEfectivoMixto')?.value) || 0;
            const tarjeta = parseFloat(document.getElementById('montoTarjetaMixto')?.value) || 0;
            const totalPagado = efectivo + tarjeta;
            const currentTasa = parseFloat(document.getElementById('inputTasaCambio')?.value) || tasaUSDGlobal;
            const totalEnMoneda = monedaSeleccionada === 'USD' ?
                Math.round(totalActual / currentTasa * 100) / 100 : totalActual;

            if (totalPagado < totalEnMoneda - 0.01) {
                mostrarNotificacion('El monto total es insuficiente', 'danger');
                return false;
            }
        }
    }
    return true;
}

function actualizarBotonesWizard() {
    const btnAnterior = document.getElementById('btnPasoAnterior');
    const btnSiguiente = document.getElementById('btnPasoSiguiente');
    const btnConfirmar = document.getElementById('btnConfirmarPago');

    if (btnAnterior) btnAnterior.disabled = pasoActual === 1;

    if (pasoActual === 3) {
        if (btnSiguiente) btnSiguiente.classList.add('d-none');
        if (btnConfirmar) btnConfirmar.classList.remove('d-none');
    } else {
        if (btnSiguiente) btnSiguiente.classList.remove('d-none');
        if (btnConfirmar) btnConfirmar.classList.add('d-none');
    }
}

function actualizarResumenPaso3() {
    const clienteSelect = document.getElementById('clienteSelectPaso1');
    const clienteNombre = clienteSelect && clienteSelect.selectedIndex >= 0 ? clienteSelect.options[clienteSelect.selectedIndex]?.text || '-' : '-';
    const moneda = document.querySelector('input[name="Moneda"]:checked')?.value || 'DOP';
    const condicion = document.querySelector('input[name="CondicionPago"]:checked')?.value || 'Contado';
    const metodo = document.querySelector('input[name="MetodoPago"]:checked')?.value || 'Efectivo';

    const elResumenCliente = document.getElementById('resumenCliente');
    if (elResumenCliente) elResumenCliente.textContent = clienteNombre;
    const elResumenMoneda = document.getElementById('resumenMoneda');
    if (elResumenMoneda) elResumenMoneda.textContent = moneda;
    const elResumenCondicion = document.getElementById('resumenCondicion');
    if (elResumenCondicion) elResumenCondicion.textContent = condicion;
    const elResumenMetodo = document.getElementById('resumenMetodo');
    if (elResumenMetodo) elResumenMetodo.textContent = metodo;

    const symbol = moneda === 'USD' ? 'US$' : 'RD$';
    const factor = moneda === 'USD' ? (1 / tasaUSDGlobal) : 1;
    const totalConvertido = Math.round(totalActual * factor * 100) / 100;

    const elResumenTotal = document.getElementById('resumenTotal');
    if (elResumenTotal) {
        elResumenTotal.textContent = symbol + ' ' + totalConvertido.toLocaleString('en-US', { minimumFractionDigits: 2 });
    }
}

// ========================================
// FUNCIÓN PRINCIPAL DEL MODAL DE PAGO
// ========================================
// ========================================
// FUNCIÓN PRINCIPAL DEL MODAL DE PAGO
// ========================================
function limpiarModalesBloqueados() {
    // Properly clean up backdrops without corrupting Bootstrap's internal modal state
    document.querySelectorAll('.modal-backdrop').forEach(b => b.remove());
    document.body.classList.remove('modal-open');
    document.body.style.overflow = '';
    document.body.style.paddingRight = '';
}

function abrirModalPago() {
    console.log('[POS] abrirModalPago() iniciado');
    if (!carritoActual || carritoActual.length === 0) {
        mostrarNotificacion('El carrito está vacío', 'danger');
        return;
    }

    const btnPagar = document.getElementById('btnPagar');
    if (!btnPagar) { console.error('[POS] btnPagar no encontrado'); return; }
    if (btnPagar.disabled) { console.log('[POS] btnPagar está deshabilitado'); return; }

    const originalHtml = btnPagar.innerHTML;
    btnPagar.disabled = true;
    btnPagar.innerHTML = '<i class="ri-loader-4-line ri-spin me-2"></i>Cargando...';

    fetch('/POS/ObtenerResumenCaja')
        .then(async r => {
            const text = await r.text();
            try { return JSON.parse(text); }
            catch { throw new Error('Respuesta no válida del servidor: ' + text.substring(0, 100)); }
        })
        .then(data => {
            btnPagar.disabled = false;
            btnPagar.innerHTML = originalHtml;

            if (!data.success) {
                mostrarNotificacion(data.message || 'Debe abrir una caja primero', 'warning');
                const modalCajaEl = document.getElementById('modalAbrirCaja');
                if (modalCajaEl) {
                    const inst = bootstrap.Modal.getInstance(modalCajaEl);
                    if (inst) inst.hide();
                    setTimeout(() => {
                        const m = bootstrap.Modal.getOrCreateInstance(modalCajaEl);
                        m.show();
                    }, 100);
                }
                return;
            }

            abrirModalPagoInterno();
        })
        .catch(error => {
            btnPagar.disabled = false;
            btnPagar.innerHTML = originalHtml;
            console.error('[POS] Error verificando caja:', error);
            mostrarNotificacion('Error de conexión al verificar la caja', 'danger');
        });
}

function abrirModalPagoInterno() {
    console.log('[POS] abrirModalPagoInterno() iniciado');
    try {
        const modalEl = document.getElementById('modalPago');
        if (!modalEl) {
            console.error('[POS] modalPago no encontrado en DOM');
            mostrarNotificacion('Error interno: modal no encontrado', 'danger');
            return;
        }

        // Paso 1: Destruir la instancia previa para evitar corrupción de estado (race condition)
        let oldInstance = bootstrap.Modal.getInstance(modalEl);
        if (oldInstance) {
            oldInstance.dispose();
        }

        // Paso 2: Limpiar DOM de backdrops huérfanos
        limpiarModalesBloqueados();

        // Paso 3: resetear UI del wizard
        const itemsValidos = (carritoActual || []).filter(i => i);
        totalActual = Math.round(itemsValidos.reduce((sum, i) => sum + (i.total || i.Total || 0), 0) * 100) / 100;
        pasoActual = 1;
        monedaSeleccionada = 'DOP';

        const radioDOP = document.getElementById('monedaDOP');
        const radioUSD = document.getElementById('monedaUSD');
        if (radioDOP) radioDOP.checked = true;
        if (radioUSD) radioUSD.checked = false;

        const formPago = document.getElementById('formPago');
        if (formPago) {
            formPago.reset();
            if (radioDOP) radioDOP.checked = true;
        }

        const montoRecibido = document.getElementById('montoRecibido');
        if (montoRecibido) {
            montoRecibido.value = totalActual > 0 ? totalActual.toFixed(2) : '';
            montoRecibido.placeholder = '0.00';
            const vueltoAlert = document.getElementById('vueltoAlert');
            if (vueltoAlert) vueltoAlert.style.display = 'none';
        }
        const mixtoAlert = document.getElementById('mixtoAlert');
        if (mixtoAlert) mixtoAlert.style.display = 'none';

        document.querySelectorAll('.step-item').forEach((item, idx) => {
            const circle = item.querySelector('.step-circle');
            if (circle) {
                if (idx === 0) {
                    circle.classList.remove('bg-secondary', 'bg-success');
                    circle.classList.add('bg-primary');
                } else {
                    circle.classList.remove('bg-primary', 'bg-success');
                    circle.classList.add('bg-secondary');
                }
            }
        });

        const paso1 = document.getElementById('paso1');
        const paso2 = document.getElementById('paso2');
        const paso3 = document.getElementById('paso3');
        if (paso1) paso1.style.display = 'block';
        if (paso2) paso2.style.display = 'none';
        if (paso3) paso3.style.display = 'none';

        limpiarFeedbackWizardPaso1();

        actualizarBotonesWizard();
        actualizarTotalesModal();

        // Paso 4: crear nueva instancia limpia y mostrar
        console.log('[POS] Mostrando modalPago...');
        const modal = new bootstrap.Modal(modalEl);
        modal.show();
        actualizarCamposPago();
        console.log('[POS] ModalPago mostrado correctamente');

    } catch (err) {
        console.error('[POS] Error CRÍTICO en abrirModalPagoInterno:', err);
        mostrarNotificacion('Error al abrir modal de pago: ' + (err.message || ''), 'danger');
        limpiarModalesBloqueados();
        const btnPagar = document.getElementById('btnPagar');
        if (btnPagar) btnPagar.disabled = false;
    }
}

function cambiarMoneda(moneda) {
    monedaSeleccionada = moneda;

    if (moneda === 'USD') {
        fetch('/POS/GetTasaUSD')
            .then(r => r.json())
            .then(data => {
                const tasa = data.rate || tasaUSDGlobal;
                const inputTasa = document.getElementById('inputTasaCambio');
                if (inputTasa) inputTasa.value = tasa.toFixed(2);
                actualizarTotalesModal();
            })
            .catch(() => {
                actualizarTotalesModal();
            });
    } else {
        actualizarTotalesModal();
    }

    const montoRecInput = document.getElementById('montoRecibido');
    if (montoRecInput) {
        montoRecInput.dispatchEvent(new Event('input'));
    }
}

function actualizarTotalesModal() {
    try {
        const inputTasa = document.getElementById('inputTasaCambio');
        const currentTasa = inputTasa ? (parseFloat(inputTasa.value) || tasaUSDGlobal) : tasaUSDGlobal;
        const factor = monedaSeleccionada === 'USD' ? (1 / currentTasa) : 1;

        const subtotal = Math.round(carritoActual.reduce((sum, i) => sum + (i.subTotal || i.SubTotal || 0), 0) * 100) / 100;
        const itbis = Math.round(carritoActual.reduce((sum, i) => sum + (i.itbis || i.ITBIS || 0), 0) * 100) / 100;
        const bruto = subtotal + itbis;
        const total = Math.max(0, bruto - descuentoGlobalActual);

        const subtotalConvertido = subtotal * factor;
        const descuentoConvertido = descuentoGlobalActual * factor;
        const itbisConvertido = itbis * factor;
        const totalConvertido = total * factor;
        const symbol = monedaSeleccionada === 'USD' ? 'US$' : 'RD$';

        const safeSetText = (id, text) => {
            const el = document.getElementById(id);
            if (el) el.textContent = text;
        };

        safeSetText('modalSubTotal', symbol + ' ' + subtotalConvertido.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));
        safeSetText('modalDescuento', symbol + ' ' + descuentoConvertido.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));
        safeSetText('modalItbis', symbol + ' ' + itbisConvertido.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));
        safeSetText('modalTotal', symbol + ' ' + totalConvertido.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));
        safeSetText('resumenTotal', symbol + ' ' + totalConvertido.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));

        const select = document.getElementById('clienteSelectPaso1');
        if (select && select.selectedIndex >= 0) {
            const option = select.options[select.selectedIndex];
            const esAgente = option?.dataset?.esAgente === 'true';
            const retAlert = document.getElementById('retencionAlertPOS');

            if (retAlert) {
                if (esAgente) {
                    const itbisRet = itbisConvertido;
                    const isrRet = Math.round(subtotalConvertido * 0.02 * 100) / 100;
                    const neto = Math.round((totalConvertido - itbisRet - isrRet) * 100) / 100;

                    safeSetText('modalITBISRetenido', symbol + ' ' + itbisRet.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));
                    safeSetText('modalISRRetenido', symbol + ' ' + isrRet.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));
                    safeSetText('modalTotalNeto', symbol + ' ' + neto.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));
                    retAlert.classList.remove('d-none');
                } else {
                    retAlert.classList.add('d-none');
                }
            }
        }

        const montoRecInput = document.getElementById('montoRecibido');
        if (montoRecInput) {
            montoRecInput.placeholder = isFinite(totalConvertido) ? totalConvertido.toFixed(2) : "0.00";
        }

        document.querySelectorAll('#modalPago .input-group-text').forEach(el => {
            const text = el.textContent;
            if (text.includes('RD$') || text.includes('US$')) {
                if (text !== symbol) el.textContent = symbol;
            }
        });
    } catch (err) {
        console.error('Error en actualizarTotalesModal:', err);
    }
}

function onClientePosChange() {
    limpiarFeedbackWizardPaso1();
    actualizarTotalesModal();
}

function actualizarCamposPago() {
    const condicion = document.querySelector('input[name="CondicionPago"]:checked')?.value;
    const metodo = document.querySelector('input[name="MetodoPago"]:checked')?.value;
    const camposEfectivo = document.getElementById('camposEfectivo');
    const camposTarjeta = document.getElementById('camposTarjeta');
    const camposMixto = document.getElementById('camposMixto');
    const seccionMetodoPago = document.getElementById('seccionMetodoPago');
    const montoRecibido = document.getElementById('montoRecibido');
    const mixtoAlert = document.getElementById('mixtoAlert');

    if (seccionMetodoPago) seccionMetodoPago.style.display = condicion === 'Crédito' ? 'none' : 'block';

    if (camposEfectivo) camposEfectivo.style.display = 'none';
    if (camposTarjeta) camposTarjeta.style.display = 'none';
    if (camposMixto) camposMixto.style.display = 'none';
    if (montoRecibido) montoRecibido.required = false;
    if (mixtoAlert) mixtoAlert.style.display = 'none';

    if (condicion === 'Crédito') {
        if (camposEfectivo) camposEfectivo.style.display = 'block';
        if (montoRecibido) montoRecibido.placeholder = 'Abono inicial (opcional)';
    } else {
        if (montoRecibido) montoRecibido.placeholder = totalActual > 0 ? totalActual.toFixed(2) : '0.00';
        if (metodo === 'Efectivo') {
            if (camposEfectivo) camposEfectivo.style.display = 'block';
            if (montoRecibido) montoRecibido.required = true;
            actualizarTotalesModal();
        } else if (metodo === 'Tarjeta') {
            if (camposTarjeta) camposTarjeta.style.display = 'block';
        } else if (metodo === 'Mixto') {
            if (camposMixto) camposMixto.style.display = 'block';
        }
    }
}

function initMetodoPagoListeners() {
    document.querySelectorAll('input[name="MetodoPago"]').forEach(radio => {
        radio.addEventListener('change', actualizarCamposPago);
    });

    const montoRecibido = document.getElementById('montoRecibido');
    if (montoRecibido) {
        montoRecibido.addEventListener('input', function(e) {
            const val = e.target.value.replace(',', '.');
            const recibido = parseFloat(val) || 0;
            const factor = monedaSeleccionada === 'USD' ? (1 / tasaUSDGlobal) : 1;
            const totalEnMoneda = Math.round(totalActual * factor * 100) / 100;

            const recibidoRedondeado = Math.round(recibido * 100) / 100;
            const vuelto = Math.round((recibidoRedondeado - totalEnMoneda) * 100) / 100;
            const vueltoAlert = document.getElementById('vueltoAlert');
            const btnConfirmar = document.getElementById('btnConfirmarPago');
            const symbol = monedaSeleccionada === 'USD' ? 'US$' : 'RD$';

            if (recibidoRedondeado >= totalEnMoneda && recibidoRedondeado > 0) {
                if (vueltoAlert) {
                    vueltoAlert.style.display = 'block';
                    vueltoAlert.className = 'alert alert-success mt-2';
                    vueltoAlert.innerHTML = '<strong>Vuelto:</strong> <span class="fs-5">' + symbol + ' ' + vuelto.toLocaleString('en-US', { minimumFractionDigits: 2 }) + '</span>';
                }
                if (btnConfirmar) btnConfirmar.disabled = false;
            } else if (recibidoRedondeado > 0 && recibidoRedondeado < totalEnMoneda) {
                const faltante = Math.round((totalEnMoneda - recibidoRedondeado) * 100) / 100;
                if (vueltoAlert) {
                    vueltoAlert.style.display = 'block';
                    vueltoAlert.className = 'alert alert-danger mt-2';
                    vueltoAlert.innerHTML = `<strong>Insuficiente:</strong> Faltan ${symbol} ${faltante.toLocaleString('en-US', { minimumFractionDigits: 2 })}`;
                }
                if (btnConfirmar) btnConfirmar.disabled = true;
            } else {
                if (vueltoAlert) vueltoAlert.style.display = 'none';
                if (btnConfirmar) btnConfirmar.disabled = false;
            }
        });
    }

    ['montoEfectivoMixto', 'montoTarjetaMixto'].forEach(id => {
        const el = document.getElementById(id);
        if (el) {
            el.addEventListener('input', function() {
                const efectivo = parseFloat(document.getElementById('montoEfectivoMixto')?.value) || 0;
                const tarjeta = parseFloat(document.getElementById('montoTarjetaMixto')?.value) || 0;
                const totalPagado = efectivo + tarjeta;
                const mixtoAlert = document.getElementById('mixtoAlert');
                const btnConfirmar = document.getElementById('btnConfirmarPago');

                if (totalPagado >= totalActual && totalPagado > 0) {
                    if (mixtoAlert) mixtoAlert.style.display = 'none';
                    if (btnConfirmar) btnConfirmar.disabled = false;
                } else if (totalPagado > 0 && totalPagado < totalActual) {
                    const faltante = totalActual - totalPagado;
                    if (mixtoAlert) {
                        mixtoAlert.style.display = 'block';
                        mixtoAlert.className = 'alert alert-danger mt-2';
                        mixtoAlert.innerHTML = `<strong>Insuficiente:</strong> Faltan ${new Intl.NumberFormat('es-DO', { style: 'currency', currency: 'DOP' }).format(faltante)}`;
                    }
                    if (btnConfirmar) btnConfirmar.disabled = true;
                } else {
                    if (mixtoAlert) mixtoAlert.style.display = 'none';
                    if (btnConfirmar) btnConfirmar.disabled = false;
                }
            });
        }
    });
}

async function procesarPago() {
    const form = document.getElementById('formPago');
    if (!form) return;
    if (!form.checkValidity()) {
        form.reportValidity();
        return;
    }

    const condicionPago = document.querySelector('input[name="CondicionPago"]:checked')?.value || 'Contado';
    const metodoPago = condicionPago === 'Crédito' ? 'Efectivo' : document.querySelector('input[name="MetodoPago"]:checked')?.value;
    const montoRecibidoInput = document.getElementById('montoRecibido');
    const recibido = montoRecibidoInput ? parseFloat(montoRecibidoInput.value) || 0 : 0;
    const factor = monedaSeleccionada === 'USD' ? (1 / tasaUSDGlobal) : 1;
    const totalEnMoneda = totalActual * factor;

    if (condicionPago !== 'Crédito' && metodoPago === 'Efectivo' && recibido < totalEnMoneda - 0.01) {
        mostrarNotificacion('El monto recibido es insuficiente', 'danger');
        return;
    }

    const symbol = monedaSeleccionada === 'USD' ? 'US$' : 'RD$';
    const confirmTitle = condicionPago === 'Crédito'
        ? '¿Registrar venta a crédito?'
        : '¿Procesar esta venta?';
    const confirmBody = condicionPago === 'Crédito'
        ? `<div class="mb-2"><strong>Total:</strong> <span class="text-success fs-5">${symbol} ${totalEnMoneda.toLocaleString('en-US', { minimumFractionDigits: 2 })}</span></div>
           <div class="mb-2"><strong>Abono inicial:</strong> ${symbol} ${recibido.toLocaleString('en-US', { minimumFractionDigits: 2 })}</div>
           <div class="text-muted small"><i class="ri-information-line me-1"></i>El saldo pendiente se registrará como Cuenta por Cobrar.</div>`
        : `<div class="mb-2"><strong>Total:</strong> <span class="text-success fs-5">${symbol} ${(recibido > 0 ? recibido : totalEnMoneda).toLocaleString('en-US', { minimumFractionDigits: 2 })}</span></div>
           <div class="mb-2"><strong>Método de pago:</strong> ${metodoPago}</div>
           <div class="text-muted small"><i class="ri-information-line me-1"></i>Esta acción no se puede deshacer.</div>`;

    const ok = await Confirm.show({
        title: confirmTitle,
        message: confirmBody,
        type: condicionPago === 'Crédito' ? 'warning' : 'question',
        confirmText: condicionPago === 'Crédito' ? 'Sí, registrar a crédito' : 'Sí, procesar venta',
        cancelText: 'Cancelar',
        confirmClass: 'btn-success'
    });
    if (!ok) {
        return;
    }

    const btnConfirmar = document.querySelector('#modalPago .btn-success') || document.getElementById('btnConfirmarPago');
    if (!btnConfirmar) return;
    const textoOriginal = btnConfirmar.innerHTML;
    btnConfirmar.disabled = true;
    btnConfirmar.innerHTML = '<i class="ri-loader-4-line ri-spin me-2"></i>Procesando...';

    const formData = new FormData(form);

    if (condicionPago === 'Crédito') {
        formData.set('MontoEfectivo', recibido > 0 ? recibido.toFixed(2) : '0');
        formData.set('MontoTarjeta', '0');
        formData.set('MontoTransferencia', '0');
    } else if (metodoPago === 'Efectivo') {
        const montoEfectivo = recibido > 0 ? recibido : totalEnMoneda;
        formData.set('MontoEfectivo', montoEfectivo.toFixed(2));
        formData.set('MontoTarjeta', '0');
        formData.set('MontoTransferencia', '0');
    } else if (metodoPago === 'Tarjeta') {
        formData.set('MontoEfectivo', '0');
        formData.set('MontoTarjeta', totalEnMoneda.toFixed(2));
        formData.set('MontoTransferencia', '0');
    } else if (metodoPago === 'Transferencia') {
        formData.set('MontoEfectivo', '0');
        formData.set('MontoTarjeta', '0');
        formData.set('MontoTransferencia', totalEnMoneda.toFixed(2));
    } else if (metodoPago === 'Mixto') {
        const efectivoMixto = parseFloat(document.getElementById('montoEfectivoMixto')?.value) || 0;
        const tarjetaMixto = parseFloat(document.getElementById('montoTarjetaMixto')?.value) || 0;

        if (efectivoMixto + tarjetaMixto < totalEnMoneda - 0.01) {
            mostrarNotificacion('La suma de los montos es menor que el total', 'danger');
            btnConfirmar.disabled = false;
            btnConfirmar.innerHTML = textoOriginal;
            return;
        }

        formData.set('MontoEfectivo', efectivoMixto.toFixed(2));
        formData.set('MontoTarjeta', tarjetaMixto.toFixed(2));
        formData.set('MontoTransferencia', '0');
    }

    formData.set('Moneda', monedaSeleccionada);
    formData.set('TasaCambio', tasaUSDGlobal.toString());

    const params = new URLSearchParams();
    for (let [key, value] of formData.entries()) {
        params.append(key, value);
    }

    fetch('/POS/ProcesarPago', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getToken()
        },
        body: params.toString()
    })
    .then(response => response.json())
    .then(data => {
        btnConfirmar.disabled = false;
        btnConfirmar.innerHTML = textoOriginal;

        if (data.success) {
            const modalPago = bootstrap.Modal.getInstance(document.getElementById('modalPago'));
            if (modalPago) modalPago.hide();

            const exitoNumero = document.getElementById('exitoNumeroFactura');
            if (exitoNumero) exitoNumero.textContent = data.numeroFactura || data.NumeroFactura;
            const exitoTotal = document.getElementById('exitoTotal');
            if (exitoTotal) exitoTotal.textContent = data.total || data.Total;
            const fId = data.facturaId || data.FacturaId;
            const btnImprimir = document.getElementById('btnImprimir');
            if (btnImprimir && fId) btnImprimir.href = `/Facturas/DescargarPDF/${fId}`;

            const modalExitoEl = document.getElementById('modalExito');
            if (modalExitoEl) {
                const oldInst = bootstrap.Modal.getInstance(modalExitoEl);
                if (oldInst) oldInst.dispose();
                const modal = new bootstrap.Modal(modalExitoEl);
                modal.show();
            }

            carritoActual = [];
        } else {
            mostrarNotificacion(data.message, 'danger');
        }
    })
    .catch(error => {
        console.error('Error:', error);
        btnConfirmar.disabled = false;
        btnConfirmar.innerHTML = textoOriginal;
        mostrarNotificacion('Error de conexión al procesar la venta', 'danger');
    });
}

function nuevaVenta() {
    const modalExito = document.getElementById('modalExito');
    if (modalExito) {
        const inst = bootstrap.Modal.getInstance(modalExito);
        if (inst) inst.hide();
    }
    location.reload();
}

// ========================================
// ATAJOS DE TECLADO
// ========================================
function initKeyboardShortcuts() {
    document.addEventListener('keydown', function(e) {
        if (e.key === 'F2') {
            e.preventDefault();
            if (carritoActual.length > 0) {
                const modalPago = document.getElementById('modalPago');
                if (!modalPago || !modalPago.classList.contains('show')) {
                    abrirModalPago();
                }
            } else {
                mostrarNotificacion('El carrito está vacío', 'danger');
            }
            return;
        }

        if (['INPUT', 'TEXTAREA', 'SELECT'].includes(document.activeElement.tagName)) {
            return;
        }

        switch(e.key) {
            case 'F1':
                e.preventDefault();
                mostrarAyuda();
                break;
            case 'F3':
                e.preventDefault();
                document.getElementById('buscarProducto')?.focus();
                break;
            case 'F4':
                e.preventDefault();
                if (carritoActual.length > 0) limpiarCarrito();
                break;
            case 'Escape':
                e.preventDefault();
                document.querySelectorAll('.modal').forEach(modal => {
                    const instance = bootstrap.Modal.getInstance(modal);
                    if (instance) instance.hide();
                });
                break;
        }
    });
}

// ========================================
// UTILIDADES
// ========================================
let __posEstadoBtnRetry = null;

function actualizarEstadoBotonPagar() {
    fetch('/POS/ObtenerResumenCaja')
        .then(r => {
            if (!r.ok) throw new Error('Error');
            return r.json();
        })
        .then(data => {
            const btnPagar = document.getElementById('btnPagar');
            if (!btnPagar) return;

            if (!data.success) {
                btnPagar.disabled = true;
                btnPagar.innerHTML = '<i class="ri-lock-2-line"></i><span>Caja Cerrada</span>';
                btnPagar.classList.add('btn-secondary');
                btnPagar.classList.remove('btn-primary');
                btnPagar.title = data.message || 'Debes abrir una nueva caja para continuar vendiendo';
            } else {
                btnPagar.disabled = false;
                btnPagar.innerHTML = '<i class="ri-bank-card-line"></i><span>Pagar</span><span class="pos-checkout-shortcut">F2</span>';
                btnPagar.classList.remove('btn-secondary');
                btnPagar.classList.add('btn-primary');
                btnPagar.title = 'Procesar pago (F2)';
            }

            // Limpiar reintento previo si hubo éxito
            if (__posEstadoBtnRetry) {
                clearInterval(__posEstadoBtnRetry);
                __posEstadoBtnRetry = null;
            }
        })
        .catch(() => {
            const btnPagar = document.getElementById('btnPagar');
            if (btnPagar) {
                btnPagar.disabled = true;
                btnPagar.innerHTML = '<i class="ri-error-warning-line"></i><span>Error Conexión</span>';
            }
            // Reintentar cada 10s hasta que funcione
            if (!__posEstadoBtnRetry) {
                __posEstadoBtnRetry = setInterval(() => {
                    actualizarEstadoBotonPagar();
                }, 10000);
            }
        });
}

function mostrarNotificacion(mensaje, tipo) {
    const map = {
        'success': 'success',
        'danger': 'error',
        'warning': 'warning',
        'info': 'info'
    };
    const toastType = map[tipo] || 'info';
    const title = tipo === 'success' ? '¡Éxito!' : tipo === 'danger' ? 'Error' : 'Aviso';

    if (window.Toast && typeof window.Toast[toastType] === 'function') {
        window.Toast[toastType](title, mensaje);
    } else {
        alert(`${title}: ${mensaje}`);
    }
}

function mostrarAyuda() {
    const modalEl = document.getElementById('modalAyuda');
    if (modalEl) {
        const oldInst = bootstrap.Modal.getInstance(modalEl);
        if (oldInst) oldInst.dispose();
        const modal = new bootstrap.Modal(modalEl);
        modal.show();
    }
}

// ========================================
// CLIENTE RÁPIDO DESDE POS
// ========================================
function abrirModalClienteRapido() {
    try {
        const form = document.getElementById('formClienteRapido');
        if (form) form.reset();

        const fields = ['clienteNombre', 'clienteNIF', 'clienteEmail', 'clienteTelefono', 'clienteDireccion', 'clienteCiudad'];
        fields.forEach(id => {
            const el = document.getElementById(id);
            if (el) el.value = '';
        });

        const modalEl = document.getElementById('modalClienteRapido');
        if (modalEl) {
            const oldInst = bootstrap.Modal.getInstance(modalEl);
            if (oldInst) oldInst.dispose();
            const modal = new bootstrap.Modal(modalEl);
            modal.show();
        }
    } catch (err) {
        console.error('Error al abrir modal de cliente:', err);
        mostrarNotificacion('Error al abrir el formulario de cliente', 'danger');
    }
}

function guardarClienteRapido() {
    const nombre = document.getElementById('clienteNombre')?.value.trim();
    const nif = document.getElementById('clienteNIF')?.value.trim();
    const email = document.getElementById('clienteEmail')?.value.trim();
    const telefono = document.getElementById('clienteTelefono')?.value.trim();
    const direccion = document.getElementById('clienteDireccion')?.value.trim();
    const ciudad = document.getElementById('clienteCiudad')?.value.trim();

    if (!nombre) {
        mostrarNotificacion('El nombre es obligatorio', 'danger');
        return;
    }

    const formData = new URLSearchParams();
    formData.append('__RequestVerificationToken', getToken());
    formData.append('Nombre', nombre);
    formData.append('NIF', nif || '');
    formData.append('Email', email || '');
    formData.append('Telefono', telefono || '');
    formData.append('Direccion', direccion || '');
    formData.append('Ciudad', ciudad || '');

    fetch('/Clientes/CrearRapido', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getToken()
        },
        body: formData.toString()
    })
    .then(async response => {
        if (!response.ok) {
            const errorData = await response.json().catch(() => ({ message: 'Error del servidor al crear cliente' }));
            throw new Error(errorData.message || `Error ${response.status}`);
        }
        return response.json();
    })
    .then(data => {
        if (data.success) {
            const modalEl = document.getElementById('modalClienteRapido');
            if (modalEl) {
                const inst = bootstrap.Modal.getInstance(modalEl);
                if (inst) inst.hide();
            }

            const clienteSelectPaso1 = document.getElementById('clienteSelectPaso1');
            if (clienteSelectPaso1) {
                const option = document.createElement('option');
                option.value = data.cliente.id;
                option.textContent = data.cliente.nombre;
                option.selected = true;
                option.dataset.esAgente = (data.cliente.esAgenteRetencion || data.cliente.EsAgenteRetencion) ? 'true' : 'false';
                clienteSelectPaso1.appendChild(option);
            }

            // Añadir hidden select al DOM para compatibilidad con el form
            const formPago = document.getElementById('formPago');
            if (formPago) {
                let hiddenSelect = document.getElementById('clienteSelect');
                if (!hiddenSelect) {
                    hiddenSelect = document.createElement('select');
                    hiddenSelect.id = 'clienteSelect';
                    hiddenSelect.name = 'ClienteId';
                    hiddenSelect.style.display = 'none';
                    formPago.appendChild(hiddenSelect);
                }
                const cloned = clienteSelectPaso1?.lastElementChild?.cloneNode(true);
                if (cloned) {
                    hiddenSelect.innerHTML = '';
                    hiddenSelect.appendChild(cloned);
                }
            }

            onClientePosChange();
            mostrarNotificacion('Cliente creado correctamente', 'success');
        } else {
            mostrarNotificacion(data.message || 'Error al crear cliente', 'danger');
        }
    })
    .catch(error => {
        console.error('Error:', error);
        mostrarNotificacion('Error de conexión al crear cliente', 'danger');
    });
}

async function validarRncPos() {
    const rncInput = document.getElementById('clienteNIF');
    if (!rncInput) return;
    const rnc = rncInput.value.trim();

    if (rnc.length !== 9 && rnc.length !== 11) {
        mostrarNotificacion('El RNC debe tener 9 u 11 dígitos', 'warning');
        return;
    }

    const btn = document.getElementById('btnValidarRncPos');
    const spinner = document.getElementById('spinnerRncPos');
    const icon = document.getElementById('iconRncPos');
    const feedback = document.getElementById('rncFeedbackPos');
    const nombreInput = document.getElementById('clienteNombre');

    if (btn) btn.disabled = true;
    if (spinner) spinner.classList.remove('d-none');
    if (icon) icon.classList.add('d-none');
    if (feedback) {
        feedback.classList.remove('d-none');
        feedback.className = 'small mt-1 text-muted';
        feedback.innerHTML = '<i class="ri-loader-4-line ri-spin me-1"></i> Consultando DGII...';
    }

    try {
        const response = await fetch(`/api/Validation/rnc/${rnc}`);
        if (!response.ok) throw new Error('Error en respuesta');
        const data = await response.json();

        const esValido = data.esValido || data.EsValido;
        const nombre = data.nombre || data.Nombre;
        const mensaje = data.mensaje || data.Mensaje;

        if (esValido) {
            if (feedback) {
                feedback.className = 'small mt-1 text-success fw-semibold';
                feedback.innerHTML = `<i class="ri-checkbox-circle-line me-1"></i> ${mensaje}`;
            }
            mostrarNotificacion('¡Documento Válido!', 'success');
            rncInput.classList.add('border-success');

            if (nombre && nombreInput) {
                nombreInput.value = nombre;
                nombreInput.classList.add('is-valid');
                nombreInput.style.backgroundColor = '#e8f5e9';
                setTimeout(() => nombreInput.style.backgroundColor = '', 1000);
            }
        } else {
            if (feedback) {
                feedback.className = 'small mt-1 text-danger';
                feedback.innerHTML = `<i class="ri-error-warning-line me-1"></i> ${data.mensaje || 'Documento no válido'}`;
            }
        }
    } catch (error) {
        console.error('Error:', error);
        if (feedback) {
            feedback.className = 'small mt-1 text-warning';
            feedback.innerHTML = '<i class="ri-alert-line me-1"></i> Error al consultar.';
        }
    } finally {
        if (btn) btn.disabled = false;
        if (spinner) spinner.classList.add('d-none');
        if (icon) icon.classList.remove('d-none');
    }
}

// ========================================
// CUADRE DE CAJA
// ========================================
function abrirModalAperturaCaja() {
    const modalEl = document.getElementById('modalAbrirCaja');
    if (modalEl) {
        const oldInst = bootstrap.Modal.getInstance(modalEl);
        if (oldInst) oldInst.dispose();
        const modal = new bootstrap.Modal(modalEl, { backdrop: 'static', keyboard: false });
        // Mostrar notificación sobre sistema multiusuario antes de abrir
        if (window.Toast && typeof window.Toast.info === 'function') {
            window.Toast.info('Sistema Multiusario', 'Máximo 4 cajeros simultáneos. Cada cajero debe abrir su propia caja.');
        }
        modal.show();
    }
}

function abrirCajaSubmit() {
    const montoInput = document.getElementById('montoInicial');
    const monto = montoInput ? montoInput.value : '';
    if (!monto) return;

    fetch('/POS/AbrirCaja', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getToken()
        },
        body: `montoInicial=${monto}`
    })
    .then(res => {
        if (!res.ok) throw new Error('Error al abrir caja');
        return res.json();
    })
    .then(data => {
        if (data.success) {
            location.reload();
        } else {
            mostrarNotificacion(data.message, 'danger');
        }
    })
    .catch(error => {
        console.error('Error:', error);
        mostrarNotificacion('Error de conexión al abrir caja', 'danger');
    });
}

function consultarSesiones() {
    fetch('/POS/ConsultarSesiones')
        .then(r => {
            if (!r.ok) throw new Error('Error al consultar sesiones');
            return r.json();
        })
        .then(data => {
            if (data.success) {
                if (data.sesiones.length === 0) {
                    mostrarNotificacion('No hay sesiones de caja abiertas', 'info');
                    return;
                }

                let mensaje = `<strong>Sesiones Abiertas (${data.sesiones.length}):</strong><br><br>`;
                data.sesiones.forEach(s => {
                    mensaje += `ID: ${s.id} | Usuario: ${s.usuarioNombre} ${s.usuarioApellido}<br>`;
                    mensaje += `Inicio: ${s.fechaApertura} | Monto: ${new Intl.NumberFormat('es-DO', { style: 'currency', currency: 'DOP' }).format(s.montoInicial)}<br><br>`;
                });

                if (data.esAdmin) {
                    mensaje += `<br><small class="text-muted"><i class="ri-info-line"></i> Admin: Puedes cerrar todas las cajas desde el menú.</small>`;
                }

                mostrarModalSesiones(mensaje);
            } else {
                mostrarNotificacion(data.message, 'danger');
            }
        })
        .catch(error => {
            console.error('Error:', error);
            mostrarNotificacion('Error de conexión al consultar sesiones', 'danger');
        });
}

function mostrarModalSesiones(mensaje) {
    const modalId = 'modalSesiones';
    let modalEl = document.getElementById(modalId);

    if (!modalEl) {
        modalEl = document.createElement('div');
        modalEl.id = modalId;
        modalEl.className = 'modal fade';
        modalEl.setAttribute('tabindex', '-1');
        modalEl.setAttribute('aria-hidden', 'true');
        modalEl.innerHTML = `
            <div class="modal-dialog modal-dialog-centered">
                <div class="modal-content">
                    <div class="modal-header bg-warning text-dark">
                        <h5 class="modal-title"><i class="ri-function-line me-2"></i>Sesiones de Caja</h5>
                        <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="alert alert-warning">
                            ${mensaje}
                        </div>
                    </div>
                    <div class="modal-footer">
                        <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cerrar</button>
                    </div>
                </div>
            </div>
        `;
        document.body.appendChild(modalEl);
    } else {
        const body = modalEl.querySelector('.modal-body .alert');
        if (body) body.innerHTML = mensaje;
    }

    const modal = new bootstrap.Modal(modalEl);
    modal.show();
}

function abrirModalCerrarCaja() {
    const modalEl = document.getElementById('modalCerrarCaja');
    if (modalEl) {
        const oldInst = bootstrap.Modal.getInstance(modalEl);
        if (oldInst) oldInst.dispose();
        const modal = new bootstrap.Modal(modalEl);
        modal.show();
    }

    fetch('/POS/ObtenerResumenCaja')
        .then(r => {
            if (!r.ok) throw new Error('Error');
            return r.json();
        })
        .then(data => {
            const container = document.getElementById('resumenCierrePrevio');
            if (data.success) {
                const fmt = v => new Intl.NumberFormat('es-DO', { style: 'currency', currency: 'DOP' }).format(v);
                const elVentas = document.getElementById('resumenVentas');
                if (elVentas) elVentas.textContent = fmt(data.totalVentas);
                const elFacturas = document.getElementById('resumenFacturas');
                if (elFacturas) elFacturas.textContent = data.cantidadFacturas;
                const elEfectivo = document.getElementById('resumenEfectivo');
                if (elEfectivo) elEfectivo.textContent = fmt(data.totalEfectivo);
                const elTarjeta = document.getElementById('resumenTarjeta');
                if (elTarjeta) elTarjeta.textContent = fmt(data.totalTarjeta);
                const elTransferencia = document.getElementById('resumenTransferencia');
                if (elTransferencia) elTransferencia.textContent = fmt(data.totalTransferencia);
                const elRecibos = document.getElementById('resumenRecibos');
                if (elRecibos) elRecibos.textContent = data.cantidadRecibos;
                const elEsperado = document.getElementById('resumenEsperado');
                if (elEsperado) elEsperado.textContent = fmt(data.efectivoEsperado);
                if (container) container.style.display = 'block';
            } else {
                if (container) container.style.display = 'none';
            }
        })
        .catch(() => {
            const container = document.getElementById('resumenCierrePrevio');
            if (container) container.style.display = 'none';
        });
}

function cerrarCajaSubmit(event) {
    const monto = document.getElementById('montoDeclarado')?.value;
    const notas = document.getElementById('notasCierre')?.value;
    if (!monto) return;

    const btnCerrar = event ? event.currentTarget : document.querySelector('#modalCerrarCaja .btn-danger');
    if (!btnCerrar) return;
    const textoOriginal = btnCerrar.innerHTML;
    btnCerrar.disabled = true;
    btnCerrar.innerHTML = '<i class="ri-loader-4-line ri-spin me-2"></i>Procesando...';

    fetch('/POS/CerrarCaja', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getToken()
        },
        body: `montoDeclarado=${monto}&notas=${encodeURIComponent(notas || '')}`
    })
    .then(res => {
        if (!res.ok) throw new Error('Error al cerrar caja');
        return res.json();
    })
    .then(data => {
        if (data.success) {
            sesionCierreId = data.sesionId;

            document.querySelectorAll('.modal').forEach(modalEl => {
                const modalInstance = bootstrap.Modal.getInstance(modalEl);
                if (modalInstance) modalInstance.hide();
            });

            const icon = document.getElementById('cierreIcon');
            const alert = document.getElementById('cierreDiferenciaAlert');

            if (data.diferencia === 0) {
                if (icon) icon.innerHTML = '<i class="ri-checkbox-circle-fill text-success"></i>';
                if (alert) {
                    alert.className = 'alert alert-success';
                    alert.innerHTML = '¡Cuadre perfecto! Sin diferencias.';
                }
            } else if (data.diferencia > 0) {
                if (icon) icon.innerHTML = '<i class="ri-arrow-up-circle-fill text-info"></i>';
                if (alert) {
                    alert.className = 'alert alert-info';
                    alert.innerHTML = `Sobrante de RD$ ${data.diferencia.toFixed(2)}`;
                }
            } else {
                if (icon) icon.innerHTML = '<i class="ri-arrow-down-circle-fill text-danger"></i>';
                if (alert) {
                    alert.className = 'alert alert-danger';
                    alert.innerHTML = `Faltante de RD$ ${Math.abs(data.diferencia).toFixed(2)}`;
                }
            }

            const modalResEl = document.getElementById('modalResultadoCierre');
            if (modalResEl) {
                const oldInst = bootstrap.Modal.getInstance(modalResEl);
                if (oldInst) oldInst.dispose();
                const modalRes = new bootstrap.Modal(modalResEl);
                modalRes.show();
            }

            const btnPagar = document.getElementById('btnPagar');
            if (btnPagar) {
                btnPagar.disabled = true;
                btnPagar.innerHTML = '<i class="ri-lock-2-line"></i><span>Caja Cerrada</span>';
                btnPagar.title = 'Debes abrir una nueva caja para continuar vendiendo';
            }

            btnCerrar.disabled = false;
            btnCerrar.innerHTML = textoOriginal;
        } else {
            mostrarNotificacion(data.message, 'danger');
            btnCerrar.disabled = false;
            btnCerrar.innerHTML = textoOriginal;
        }
    })
    .catch(error => {
        console.error('Error:', error);
        mostrarNotificacion('Error al cerrar la caja', 'danger');
        btnCerrar.disabled = false;
        btnCerrar.innerHTML = textoOriginal;
    });
}

function imprimirCuadre() {
    if (!sesionCierreId) return;
    window.open(`/POS/ImprimirCuadreCaja?sesionId=${sesionCierreId}`, '_blank');
}

function enviarCuadreWhatsApp() {
    if (!sesionCierreId) return;
    fetch('/POS/EnviarCuadreWhatsApp', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': getToken()
        },
        body: `sesionId=${sesionCierreId}`
    })
    .then(r => r.json())
    .then(data => {
        if (data.success) {
            mostrarNotificacion(data.message, 'success');
            if (data.link) {
                window.open(data.link, '_blank');
            }
        } else {
            mostrarNotificacion(data.message, 'danger');
        }
    })
    .catch(() => mostrarNotificacion('Error al enviar WhatsApp', 'danger'));
}

// ========================================
// INICIALIZACIÓN
// ========================================
function initPOS() {
    cargarCategorias();
    initBusqueda();
    initBarcode();
    initMetodoPagoListeners();
    initKeyboardShortcuts();
    initModalPagoWizard();
    initFocusTrap();

    // Event delegation para clicks en tarjetas de producto
    const productosGrid = document.getElementById('productosGrid');
    if (productosGrid) {
        productosGrid.addEventListener('click', function(e) {
            const card = e.target.closest('.pos-product-card:not(.sin-stock)');
            if (!card) return;
            const productoId = card.dataset.productoId;
            if (productoId) {
                agregarAlCarrito(parseInt(productoId));
            }
        });
    }

    const scanBarcode = document.getElementById('scanBarcode');
    if (scanBarcode) scanBarcode.focus();

    carritoActual.forEach(item => {
        if (!item) return;
        const card = document.querySelector(`.pos-product-card[data-producto-id="${item.productoId || item.ProductoId}"]`);
        if (card) card.classList.add('in-cart');
    });

    actualizarEstadoBotonPagar();

    document.addEventListener('visibilitychange', function() {
        if (!document.hidden) {
            actualizarEstadoBotonPagar();
        }
    });
}

function initModalPagoWizard() {
    const modalEl = document.getElementById('modalPago');
    if (!modalEl) return;

    modalEl.addEventListener('click', function (e) {
        const siguiente = e.target.closest('#btnPasoSiguiente');
        if (siguiente) {
            cambiarPaso(1);
            return;
        }
        const anterior = e.target.closest('#btnPasoAnterior');
        if (anterior) {
            if (anterior.disabled) return;
            cambiarPaso(-1);
            return;
        }
        const confirmar = e.target.closest('#btnConfirmarPago');
        if (confirmar && !confirmar.classList.contains('d-none')) {
            procesarPago();
        }
    });
}

// Focus trap para modal de pago (accesibilidad)
function initFocusTrap() {
    const modal = document.getElementById('modalPago');
    if (!modal) return;

    modal.addEventListener('shown.bs.modal', function() {
        const firstFocusable = modal.querySelector('button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])');
        if (firstFocusable) firstFocusable.focus();
    });

    modal.addEventListener('keydown', function(e) {
        if (e.key !== 'Tab') return;
        const focusables = Array.from(modal.querySelectorAll('button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])'));
        if (focusables.length === 0) return;
        const first = focusables[0];
        const last = focusables[focusables.length - 1];

        if (e.shiftKey) {
            if (document.activeElement === first) {
                last.focus();
                e.preventDefault();
            }
        } else {
            if (document.activeElement === last) {
                first.focus();
                e.preventDefault();
            }
        }
    });
}

// ========================================
// NOTIFICACIÓN - SISTEMA MULTIUSUARIO
// ========================================
document.addEventListener('DOMContentLoaded', function() {
    // Mostrar notificación solo la primera vez que se carga la página
    const notificacionVista = localStorage.getItem('notificacionCajerosVista');
    if (!notificacionVista) {
        setTimeout(() => {
            const mensaje = `
                <div style="text-align: center;">
                    <div style="font-size: 4rem; margin-bottom: 10px;"><i class="ri-group-line"></i></div>
                    <h4 style="margin: 0;">Sistema Multiusario</h4>
                    <p style="margin: 10px 0 0 0; color: #666;">
                    <strong>Máximo 4 cajeros simultáneos</strong><br>
                    Cada cajero debe tener su propia caja abierta.
                    </p>
                </div>
            `;
            // Mostrar usando el sistema de Toast
            if (window.Toast && window.Toast.info) {
                window.Toast.info('Sistema Multiusario', 'Máximo 4 cajeros simultáneos - Cada cajero debe tener su propia caja');
            }
        }, 1000);
        localStorage.setItem('notificacionCajerosVista', 'true');
    }
});

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initPOS);
} else {
    initPOS();
}
