/* ============================================================================
   AutoDealer Pro - Timeline interactivo
   ============================================================================ */

(function () {
    'use strict';

    window.VehiculosTimeline = {
        /**
         * Carga eventos vía AJAX y los agrega al contenedor.
         */
        cargar: function (vehiculoId, contenedor) {
            contenedor = contenedor || document.getElementById('timeline-container');
            if (!contenedor) return;

            fetch('/VehiculosCustodia/TimelineDatos?id=' + vehiculoId)
                .then(function (r) { return r.json(); })
                .then(function (data) {
                    if (!data.success) return;
                    contenedor.innerHTML = data.html;
                })
                .catch(function (err) { console.error('Error cargando timeline:', err); });
        },

        /**
         * Filtra los eventos por tipo.
         */
        filtrar: function (tipo, contenedor) {
            const items = (contenedor || document).querySelectorAll('.timeline-item');
            items.forEach(function (item) {
                if (tipo === '' || item.dataset.tipo === tipo) {
                    item.style.display = '';
                } else {
                    item.style.display = 'none';
                }
            });
        }
    };

    document.addEventListener('DOMContentLoaded', function () {
        // Filtro de tipo de evento
        const filtro = document.getElementById('timeline-filter');
        if (filtro) {
            filtro.addEventListener('change', function () {
                window.VehiculosTimeline.filtrar(filtro.value);
            });
        }
    });
})();
