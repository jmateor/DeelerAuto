/* ============================================================================
   AutoDealer Pro - Lógica general del módulo de vehículos
   ============================================================================ */

(function () {
    'use strict';

    window.VehiculosApp = {
        /**
         * Confirma una acción mostrando un mensaje antes de proceder.
         */
        confirmar: function (mensaje) {
            return window.confirm(mensaje || '¿Está seguro de realizar esta acción?');
        },

        /**
         * Muestra un toast de éxito o error.
         */
        toast: function (mensaje, tipo) {
            tipo = tipo || 'success';
            const iconos = {
                success: 'ri-checkbox-circle-line',
                error: 'ri-error-warning-line',
                warning: 'ri-alert-line',
                info: 'ri-information-line'
            };
            const colores = {
                success: 'bg-success',
                error: 'bg-danger',
                warning: 'bg-warning',
                info: 'bg-info'
            };
            const toast = document.createElement('div');
            toast.className = 'toast align-items-center text-white ' + (colores[tipo] || colores.success) + ' border-0 show';
            toast.setAttribute('role', 'alert');
            toast.innerHTML =
                '<div class="d-flex">' +
                '  <div class="toast-body"><i class="' + (iconos[tipo] || iconos.success) + ' me-2"></i>' + mensaje + '</div>' +
                '  <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>' +
                '</div>';
            toast.style.position = 'fixed';
            toast.style.top = '1rem';
            toast.style.right = '1rem';
            toast.style.zIndex = '9999';
            document.body.appendChild(toast);
            setTimeout(function () {
                toast.classList.remove('show');
                setTimeout(function () { toast.remove(); }, 300);
            }, 3500);
        },

        /**
         * Formatea un número como moneda DOP.
         */
        formatoMoneda: function (valor) {
            return new Intl.NumberFormat('es-DO', { style: 'currency', currency: 'DOP' }).format(valor);
        },

        /**
         * Formatea una fecha a dd/MM/yyyy.
         */
        formatoFecha: function (fecha) {
            if (!fecha) return '';
            const d = new Date(fecha);
            const dd = String(d.getDate()).padStart(2, '0');
            const mm = String(d.getMonth() + 1).padStart(2, '0');
            const yyyy = d.getFullYear();
            return dd + '/' + mm + '/' + yyyy;
        },

        /**
         * Calcula los días entre hoy y una fecha.
         */
        diasEntre: function (fechaInicio) {
            const inicio = new Date(fechaInicio);
            const hoy = new Date();
            const ms = hoy - inicio;
            return Math.floor(ms / (1000 * 60 * 60 * 24));
        },

        /**
         * Aplica filtros al query string y recarga la página.
         */
        aplicarFiltro: function (nombre, valor) {
            const url = new URL(window.location.href);
            if (valor === '' || valor == null) {
                url.searchParams.delete(nombre);
            } else {
                url.searchParams.set(nombre, valor);
            }
            window.location.href = url.toString();
        }
    };

    /**
     * Auto-inicialización: en cada cambio de un filtro <select data-filtro-auto>
     * se aplica automáticamente.
     */
    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('select[data-filtro-auto], input[data-filtro-auto]').forEach(function (el) {
            el.addEventListener('change', function () {
                VehiculosApp.aplicarFiltro(el.dataset.filtro, el.value);
            });
        });
    });
})();
