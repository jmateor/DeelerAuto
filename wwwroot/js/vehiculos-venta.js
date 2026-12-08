/* ============================================================================
   AutoDealer Pro - Lógica de venta (reservar, liberar, promociones)
   ============================================================================ */

(function () {
    'use strict';

    window.VehiculosVenta = {
        /**
         * Abre el modal de promoción con el vehículo pre-seleccionado.
         */
        abrirPromocion: function (vehiculoId, precioActual) {
            const modal = document.getElementById('modalPromocion');
            if (!modal) return;
            document.getElementById('promocion-vehiculoId').value = vehiculoId;
            document.getElementById('promocion-precioActual').value = precioActual;
            const instancia = new bootstrap.Modal(modal);
            instancia.show();
        },

        /**
         * Confirma la reserva antes de enviar.
         */
        confirmarReserva: function () {
            return window.confirm('¿Confirmar la reserva de este vehículo? El estado cambiará a "Reservado".');
        },

        /**
         * Confirma la liberación de reserva.
         */
        confirmarLiberar: function () {
            return window.confirm('¿Liberar la reserva? El vehículo volverá a estado "Disponible".');
        },

        /**
         * Aplica una promoción vía AJAX.
         */
        aplicarPromocion: function (vehiculoId, precioPromocion, fechaFin) {
            const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
            const formData = new FormData();
            formData.append('vehiculoId', vehiculoId);
            formData.append('precioPromocion', precioPromocion);
            formData.append('fechaFin', fechaFin);
            formData.append('__RequestVerificationToken', token);

            fetch('/VehiculosComercializacion/AplicarPromocion', {
                method: 'POST',
                body: formData
            })
                .then(function (r) { return r.json(); })
                .then(function (data) {
                    if (data.success) {
                        window.VehiculosApp.toast('Promoción aplicada correctamente', 'success');
                        setTimeout(function () { location.reload(); }, 1200);
                    } else {
                        window.VehiculosApp.toast(data.message || 'Error al aplicar promoción', 'error');
                    }
                })
                .catch(function (err) {
                    window.VehiculosApp.toast('Error de red: ' + err.message, 'error');
                });
        }
    };

    document.addEventListener('DOMContentLoaded', function () {
        // Confirmaciones en formularios
        document.querySelectorAll('form[data-confirm]').forEach(function (form) {
            form.addEventListener('submit', function (e) {
                if (!window.confirm(form.dataset.confirm)) e.preventDefault();
            });
        });
    });
})();
