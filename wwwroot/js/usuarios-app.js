/**
 * Usuarios App - Facturapro
 * Gestión de usuarios y permisos
 */

function getCsrfToken() {
    return document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
}

function safeJsonParse(response) {
    return response.text().then(text => {
        try {
            return JSON.parse(text);
        } catch {
            return { success: false, message: 'Respuesta inválida del servidor' };
        }
    });
}

// Helper para abrir modales de Bootstrap de forma segura (evita backdrops acumulados)
function abrirModalSeguro(modalId) {
    console.log('[USUARIOS] abrirModalSeguro(' + modalId + ')');
    const modalEl = document.getElementById(modalId);
    if (!modalEl) {
        console.error('[USUARIOS] No se encontró modal #' + modalId);
        return;
    }

    // Forzar limpieza de backdrops y clases huérfanas
    document.querySelectorAll('.modal-backdrop').forEach(b => b.remove());
    document.body.classList.remove('modal-open');
    document.body.style.overflow = '';
    document.body.style.paddingRight = '';

    // NO hacer dispose+hide; usa getOrCreateInstance para evitar romper estado interno de Bootstrap
    const modal = bootstrap.Modal.getOrCreateInstance(modalEl, { backdrop: true, keyboard: true });
    modal.show();
    console.log('[USUARIOS] Modal #' + modalId + ' mostrado');
}

async function guardarUsuario() {
    const form = document.getElementById('formNuevoUsuario');
    const btn = document.querySelector('#NuevoUsuarioModal .btn-primary');
    const originalText = btn ? btn.innerHTML : 'Guardar';

    if (!form) {
        alert('Error: no se encontró el formulario');
        return;
    }

    const formData = new FormData(form);

    try {
        if (btn) {
            btn.disabled = true;
            btn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> Guardando...';
        }

        const controller = new AbortController();
        const timeoutId = setTimeout(() => controller.abort(), 15000);

        const response = await fetch('/Configuracion/GuardarUsuario', {
            method: 'POST',
            body: formData,
            signal: controller.signal
        });
        clearTimeout(timeoutId);

        const data = await safeJsonParse(response);

        if (response.ok && data.success) {
            window.location.reload();
        } else {
            alert('⚠️ Error:\n\n' + (data.message || 'Error desconocido del servidor'));
        }
    } catch (error) {
        if (error.name === 'AbortError') {
            alert('❌ La operación tardó demasiado. Verifique la conexión.');
        } else {
            console.error(error);
            alert('❌ Error de conexión. Verifique su internet.');
        }
    } finally {
        if (btn) {
            btn.disabled = false;
            btn.innerHTML = originalText;
        }
    }
}

function cargarAlmacenesNuevo() {
    const sucursalId = document.getElementById('nuevaSucursalId').value;
    const almacenSelect = document.getElementById('nuevaAlmacenId');
    if (!almacenSelect) return;
    const options = almacenSelect.querySelectorAll('option');
    options.forEach(opt => {
        if (!opt.value) { opt.style.display = ''; return; }
        opt.style.display = (!sucursalId || opt.dataset.sucursal === sucursalId) ? '' : 'none';
    });
    if (sucursalId) {
        const visible = Array.from(options).filter(o => o.style.display !== 'none' && o.value);
        if (visible.length > 0) almacenSelect.value = visible[0].value;
    } else {
        almacenSelect.value = '';
    }
}

function cargarAlmacenesEdit() {
    const sucursalId = document.getElementById('editSucursalId').value;
    const almacenSelect = document.getElementById('editAlmacenId');
    if (!almacenSelect) return;
    const options = almacenSelect.querySelectorAll('option');
    options.forEach(opt => {
        if (!opt.value) { opt.style.display = ''; return; }
        opt.style.display = (!sucursalId || opt.dataset.sucursal === sucursalId) ? '' : 'none';
    });
    if (sucursalId) {
        const visible = Array.from(options).filter(o => o.style.display !== 'none' && o.value);
        if (visible.length > 0 && !almacenSelect.value) almacenSelect.value = visible[0].value;
    }
}

async function editarUsuario(id) {
    if (!id) return;
    try {
        const controller = new AbortController();
        const timeoutId = setTimeout(() => controller.abort(), 10000);
        const response = await fetch(`/Configuracion/ObtenerUsuario/${id}`, { signal: controller.signal });
        clearTimeout(timeoutId);

        if (!response.ok) {
            alert('No se pudo cargar el usuario (error ' + response.status + ')');
            return;
        }
        const data = await safeJsonParse(response);
        if (!data || !data.id) {
            alert('Datos de usuario incompletos');
            return;
        }

        const setVal = (id, val) => {
            const el = document.getElementById(id);
            if (el) el.value = val ?? '';
        };
        const setChecked = (id, val) => {
            const el = document.getElementById(id);
            if (el) el.checked = !!val;
        };

        setVal('editUsuarioId', data.id);
        setVal('editNombre', data.nombre);
        setVal('editApellido', data.apellido);
        setVal('editRol', data.rol);
        setChecked('editActivo', data.activo);
        setVal('editSucursalId', data.sucursalId ?? '');
        cargarAlmacenesEdit();
        setVal('editAlmacenId', data.almacenId ?? '');

        setChecked('pFacturar', data.puedeFacturar);
        setChecked('pReportes', data.puedeVerReportes);
        setChecked('pInventario', data.puedeGestionarInventario);
        setChecked('pConfig', data.puedeConfigurarSistema);
        setChecked('pAnular', data.puedeAnularFacturas);
        setChecked('pCostos', data.puedeVerCostos);
        setChecked('pClientes', data.puedeGestionarClientes);
        setChecked('pUsuarios', data.puedeGestionarUsuarios);

        abrirModalSeguro('EditarUsuarioModal');
    } catch (error) {
        if (error.name === 'AbortError') {
            alert('La carga tardó demasiado. Intente de nuevo.');
        } else {
            console.error(error);
            alert('No se pudo cargar el usuario');
        }
    }
}

async function guardarEdicion() {
    const form = document.getElementById('formEditarUsuario');
    if (!form) return;

    const formData = new FormData(form);

    // Asegurar que los checkbox envíen false si no están marcados
    const checkboxes = form.querySelectorAll('input[type="checkbox"]');
    checkboxes.forEach(cb => {
        if (!cb.checked) {
            formData.append(cb.name, 'false');
        }
    });

    const btn = document.querySelector('#EditarUsuarioModal .btn-dark');
    const originalText = btn ? btn.innerHTML : 'Guardar';

    try {
        if (btn) {
            btn.disabled = true;
            btn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> Guardando...';
        }

        const controller = new AbortController();
        const timeoutId = setTimeout(() => controller.abort(), 15000);
        const response = await fetch('/Configuracion/EditarUsuario', {
            method: 'POST',
            body: formData,
            signal: controller.signal
        });
        clearTimeout(timeoutId);

        const data = await safeJsonParse(response);

        if (response.ok && data.success) {
            window.location.reload();
        } else {
            alert('⚠️ Error:\n\n' + (data.message || 'Error al actualizar'));
        }
    } catch (error) {
        if (error.name === 'AbortError') {
            alert('❌ La operación tardó demasiado.');
        } else {
            console.error(error);
            alert('❌ Error de conexión');
        }
    } finally {
        if (btn) {
            btn.disabled = false;
            btn.innerHTML = originalText;
        }
    }
}

function cambiarContrasena(id, email) {
    document.getElementById('contrasenaUsuarioId').value = id;
    document.getElementById('nuevaContrasena').value = '';
    document.getElementById('confirmarContrasena').value = '';
    abrirModalSeguro('CambiarContrasenaModal');
}

async function guardarContrasena() {
    const id = document.getElementById('contrasenaUsuarioId').value;
    const pass = document.getElementById('nuevaContrasena').value;
    const confirm = document.getElementById('confirmarContrasena').value;

    if (pass !== confirm) { alert('Contraseñas no coinciden'); return; }
    if (!pass || pass.length < 6) { alert('La contraseña debe tener al menos 6 caracteres'); return; }

    const formData = new FormData();
    formData.append('id', id);
    formData.append('nuevaContrasena', pass);
    formData.append('__RequestVerificationToken', getCsrfToken());

    const btn = document.querySelector('#CambiarContrasenaModal .btn-warning');
    const originalText = btn ? btn.innerHTML : 'Cambiar Contraseña';

    try {
        if (btn) {
            btn.disabled = true;
            btn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> Cambiando...';
        }

        const controller = new AbortController();
        const timeoutId = setTimeout(() => controller.abort(), 15000);
        const response = await fetch('/Configuracion/CambiarContrasena', {
            method: 'POST',
            body: formData,
            signal: controller.signal
        });
        clearTimeout(timeoutId);

        const data = await safeJsonParse(response);

        if (response.ok && data.success) {
            alert('Contraseña actualizada');
            const modalEl = document.getElementById('CambiarContrasenaModal');
            if (modalEl) {
                const inst = bootstrap.Modal.getInstance(modalEl);
                if (inst) inst.hide();
            }
            location.reload();
        } else {
            alert('⚠️ Error:\n\n' + (data.message || 'Error al cambiar contraseña'));
        }
    } catch (error) {
        if (error.name === 'AbortError') {
            alert('❌ La operación tardó demasiado.');
        } else {
            alert('❌ Error de conexión');
        }
    } finally {
        if (btn) {
            btn.disabled = false;
            btn.innerHTML = originalText;
        }
    }
}

async function eliminarUsuario(id) {
    if (!confirm('¿Seguro que desea eliminar este usuario?')) return;

    const formData = new FormData();
    formData.append('id', id);
    formData.append('__RequestVerificationToken', getCsrfToken());

    try {
        const controller = new AbortController();
        const timeoutId = setTimeout(() => controller.abort(), 15000);
        const response = await fetch('/Configuracion/EliminarUsuario', {
            method: 'POST',
            body: formData,
            signal: controller.signal
        });
        clearTimeout(timeoutId);

        const data = await safeJsonParse(response);

        if (response.ok && data.success) {
            location.reload();
        } else {
            alert('⚠️ Error:\n\n' + (data.message || 'Error al eliminar'));
        }
    } catch (error) {
        if (error.name === 'AbortError') {
            alert('❌ La operación tardó demasiado.');
        } else {
            alert('❌ Error de conexión');
        }
    }
}

function toggleAllPermissions(isAdmin) {
    const checkboxes = document.querySelectorAll('#formEditarUsuario input[type="checkbox"]');
    checkboxes.forEach(cb => {
        cb.checked = isAdmin;
    });
}

document.addEventListener('DOMContentLoaded', function() {
    const editRol = document.getElementById('editRol');
    if (editRol) {
        editRol.addEventListener('change', function(e) {
            if (e.target.value === 'Admin') {
                toggleAllPermissions(true);
            }
        });
    }
});
