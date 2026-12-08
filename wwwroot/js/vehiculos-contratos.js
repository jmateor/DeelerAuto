/* ============================================================================
   AutoDealer Pro - Lógica de contratos (Acto de Venta, Compraventa)
   ============================================================================ */

(function () {
    'use strict';

    window.VehiculosContratos = {
        pasoActual: 1,

        irAPaso: function (n) {
            document.querySelectorAll('.form-step').forEach(function (s) { s.classList.remove('active'); });
            document.querySelectorAll('.form-step-indicator .step').forEach(function (s) { s.classList.remove('active'); });
            const paso = document.querySelector('.form-step[data-paso="' + n + '"]');
            const indicador = document.querySelector('.form-step-indicator .step[data-paso="' + n + '"]');
            if (paso) paso.classList.add('active');
            if (indicador) indicador.classList.add('active');
            this.pasoActual = n;
        },

        siguiente: function () {
            // Validar paso 1 antes de avanzar
            if (this.pasoActual === 1) {
                const form = document.querySelector('.form-step[data-paso="1"] form');
                if (form && !form.checkValidity()) {
                    form.reportValidity();
                    return;
                }
            }
            this.irAPaso(this.pasoActual + 1);
        },

        anterior: function () {
            this.irAPaso(this.pasoActual - 1);
        },

        /**
         * Genera un preview de los tokens sustituidos en el contrato.
         */
        previewTokens: function (data) {
            const preview = document.getElementById('contrato-preview');
            if (!preview) return;
            let html = '<div class="card"><div class="card-body">';
            html += '<h4 class="text-center">ACTO DE VENTA</h4>';
            html += '<p>En <strong>' + (data.Sucursal_Nombre || '___') + '</strong>, a los ' +
                new Date().toLocaleDateString('es-DO', { day: 'numeric', month: 'long', year: 'numeric' }) + ' días del mes de ___</p>';
            html += '<p>Yo, <strong>' + (data.Cliente_Nombre || '___') + '</strong>, cédula/RNC ' +
                (data.Cliente_RNC || '___') + ', con domicilio en ' + (data.Cliente_Direccion || '___') +
                ', teléfono ' + (data.Cliente_Telefono || '___') + ';</p>';
            html += '<p>He adquirido el siguiente vehículo a <strong>' + (data.Empresa_Nombre || '___') + '</strong>, RNC ' +
                (data.Empresa_RNC || '___') + ':</p>';
            html += '<ul>';
            html += '<li><strong>Marca/Modelo:</strong> ' + (data.Vehiculo_Marca || '___') + ' ' +
                (data.Vehiculo_Modelo || '___') + ' año ' + (data.Vehiculo_Anio || '___') + '</li>';
            html += '<li><strong>VIN:</strong> ' + (data.Vehiculo_VIN || '___') + '</li>';
            html += '<li><strong>Placa:</strong> ' + (data.Vehiculo_Placa || '___') + '</li>';
            html += '<li><strong>Color:</strong> ' + (data.Vehiculo_Color || '___') + '</li>';
            html += '<li><strong>Motor:</strong> ' + (data.Vehiculo_Motor || '___') + '</li>';
            html += '<li><strong>Chasis:</strong> ' + (data.Vehiculo_Chasis || '___') + '</li>';
            html += '</ul>';
            html += '<p>Por la cantidad de <strong>' + (data.Precio_EnLetras || '___') +
                '</strong> (<strong>' + (data.Precio_Numero || '___') + '</strong>).</p>';
            html += '<hr/>';
            html += '<div class="row mt-5"><div class="col-6 text-center">_______________________<br/>Vendedor</div>';
            html += '<div class="col-6 text-center">_______________________<br/>Comprador</div></div>';
            html += '</div></div>';
            preview.innerHTML = html;
        },

        init: function () {
            // Botones siguiente/anterior
            document.querySelectorAll('[data-accion="siguiente-paso"]').forEach(function (btn) {
                btn.addEventListener('click', function () { window.VehiculosContratos.siguiente(); });
            });
            document.querySelectorAll('[data-accion="anterior-paso"]').forEach(function (btn) {
                btn.addEventListener('click', function () { window.VehiculosContratos.anterior(); });
            });
        }
    };

    document.addEventListener('DOMContentLoaded', function () {
        window.VehiculosContratos.init();
    });
})();
