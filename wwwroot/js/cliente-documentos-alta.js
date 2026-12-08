(function () {
    'use strict';
    const form = document.getElementById('crearClienteForm');
    if (!form) return;
    const personType = document.getElementById('tipoPersonaSelect');
    const completeLater = document.getElementById('CompletarDocumentosDespues');
    const files = Array.from(form.querySelectorAll('.documento-alta'));
    const status = document.getElementById('documentosAltaEstado');
    const allowedExtensions = /\.(jpe?g|png|webp|pdf)$/i;

    function updateDocuments() {
        const naturalPerson = personType.value === '1';
        document.getElementById('seccionDocumentosAlta').hidden = !naturalPerson;
        document.getElementById('seccionDocumentosAlta').style.display = naturalPerson ? '' : 'none';
        document.getElementById('avisoDocumentosEmpresa').style.display = naturalPerson ? 'none' : '';
        completeLater.disabled = !naturalPerson;
        files.forEach(input => {
            input.disabled = !naturalPerson;
            input.required = naturalPerson && !completeLater.checked;
            input.setAttribute('aria-required', String(input.required));
            const file = input.files[0];
            let error = '';
            if (file && file.size === 0) error = 'Este archivo está vacío. Selecciona otra imagen o PDF.';
            else if (file && file.size > 3 * 1024 * 1024) error = 'El archivo supera los 3 MB. Selecciona uno más pequeño.';
            else if (file && !allowedExtensions.test(file.name)) error = 'Selecciona un archivo JPG, PNG, WEBP o PDF.';
            input.setCustomValidity(naturalPerson ? error : '');
        });
        form.querySelectorAll('.documento-obligatorio').forEach(marker => { marker.hidden = completeLater.checked; });
        const selected = files.filter(input => input.files.length > 0).length;
        status.textContent = selected + ' de 4 archivos seleccionados. Se guardarán al registrar el cliente.';
    }

    personType.addEventListener('change', updateDocuments);
    completeLater.addEventListener('change', updateDocuments);
    files.forEach(input => input.addEventListener('change', () => { updateDocuments(); input.reportValidity(); }));
    updateDocuments();
})();
