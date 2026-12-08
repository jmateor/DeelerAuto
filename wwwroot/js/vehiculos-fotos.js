/* ============================================================================
   AutoDealer Pro - Manejo de fotos (drag & drop, lightbox, subida)
   ============================================================================ */

(function () {
    'use strict';

    const MAX_BYTES = 5 * 1024 * 1024;   // 5 MB
    const EXT_VALIDAS = ['.jpg', '.jpeg', '.png', '.webp'];
    const TIPOS_VALIDOS = ['image/jpeg', 'image/png', 'image/webp'];

    /**
     * Valida un archivo antes de subirlo.
     */
    function validarArchivo(file) {
        if (file.size > MAX_BYTES) {
            return 'El archivo "' + file.name + '" excede 5 MB.';
        }
        const ext = file.name.substring(file.name.lastIndexOf('.')).toLowerCase();
        if (EXT_VALIDAS.indexOf(ext) === -1) {
            return 'Extensión "' + ext + '" no permitida. Use jpg, jpeg, png o webp.';
        }
        if (TIPOS_VALIDOS.indexOf(file.type) === -1) {
            return 'Tipo MIME "' + file.type + '" no permitido.';
        }
        return null;
    }

    /**
     * Inicializa una zona de dropzone.
     */
    function initDropzone(zone, input) {
        if (!zone || !input) return;

        zone.addEventListener('click', function () { input.click(); });

        ['dragenter', 'dragover'].forEach(function (ev) {
            zone.addEventListener(ev, function (e) {
                e.preventDefault();
                e.stopPropagation();
                zone.classList.add('dragover');
            });
        });

        ['dragleave', 'drop'].forEach(function (ev) {
            zone.addEventListener(ev, function (e) {
                e.preventDefault();
                e.stopPropagation();
                zone.classList.remove('dragover');
            });
        });

        zone.addEventListener('drop', function (e) {
            const files = e.dataTransfer.files;
            if (files && files.length > 0) {
                input.files = files;
                input.dispatchEvent(new Event('change', { bubbles: true }));
            }
        });
    }

    /**
     * Inicializa el preview de los archivos seleccionados.
     */
    function initPreview(input, preview) {
        if (!input || !preview) return;
        input.addEventListener('change', function () {
            preview.innerHTML = '';
            const files = Array.from(input.files || []);
            files.forEach(function (file) {
                const err = validarArchivo(file);
                const div = document.createElement('div');
                div.className = 'foto-item';
                if (err) {
                    div.innerHTML = '<div class="d-flex align-items-center justify-content-center h-100 text-danger small text-center p-2">' +
                        '<div><i class="ri-error-warning-line display-6"></i><br>' + err + '</div></div>';
                } else {
                    const reader = new FileReader();
                    reader.onload = function (e) {
                        div.innerHTML = '<img src="' + e.target.result + '" alt="" />' +
                            '<div class="foto-overlay"><span>' + file.name + '</span></div>';
                    };
                    reader.readAsDataURL(file);
                }
                preview.appendChild(div);
            });
        });
    }

    /**
     * Lightbox simple para galería.
     */
    window.VehiculosFoto = {
        lightbox: function (url, titulo) {
            const lb = document.createElement('div');
            lb.className = 'modal fade show';
            lb.style.display = 'block';
            lb.style.backgroundColor = 'rgba(0,0,0,0.85)';
            lb.innerHTML =
                '<div class="modal-dialog modal-lg modal-dialog-centered">' +
                '  <div class="modal-content bg-transparent border-0">' +
                '    <div class="modal-header border-0">' +
                '      <h5 class="modal-title text-white">' + (titulo || '') + '</h5>' +
                '      <button type="button" class="btn-close btn-close-white" onclick="this.closest(\'.modal\').remove()"></button>' +
                '    </div>' +
                '    <div class="modal-body p-0 text-center">' +
                '      <img src="' + url + '" class="img-fluid rounded" />' +
                '    </div>' +
                '  </div>' +
                '</div>';
            document.body.appendChild(lb);
            lb.addEventListener('click', function (e) {
                if (e.target === lb) lb.remove();
            });
        },

        init: function (selector) {
            selector = selector || '.foto-dropzone';
            document.querySelectorAll(selector).forEach(function (zone) {
                const input = zone.querySelector('input[type="file"]');
                const preview = zone.parentElement.querySelector('.foto-preview');
                initDropzone(zone, input);
                if (preview) initPreview(input, preview);
            });

            // Lightbox al hacer click en una foto
            document.querySelectorAll('.foto-item img').forEach(function (img) {
                img.addEventListener('click', function () {
                    window.VehiculosFoto.lightbox(img.src, img.alt);
                });
            });
        }
    };

    document.addEventListener('DOMContentLoaded', function () {
        window.VehiculosFoto.init();
    });
})();
