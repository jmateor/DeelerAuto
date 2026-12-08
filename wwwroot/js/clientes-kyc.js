/* ============================================================================
 * Módulo Clientes + KYC — JavaScript del lado del cliente
 * - OCR de licencia de conducir (Tesseract.js)
 * - Validaciones en vivo del KYC
 * - Cálculo de estado del KYC
 * ============================================================================ */

(function () {
    'use strict';

    // ============================================================================
    // OCR DE LICENCIA DE CONDUCIR (Tesseract.js)
    // ============================================================================
    const OcrLicencia = {
        worker: null,
        stream: null,

        async init() {
            if (!this.worker) {
                if (typeof Tesseract === 'undefined') {
                    console.warn('Tesseract.js no está cargado. Cargando dinámicamente...');
                    await this.cargarTesseract();
                }
                this.worker = await Tesseract.createWorker('spa', 1, {
                    logger: m => this.updateProgress(m)
                });
            }
            return this.worker;
        },

        cargarTesseract() {
            return new Promise((resolve, reject) => {
                const script = document.createElement('script');
                script.src = 'https://cdn.jsdelivr.net/npm/tesseract.js@5/dist/tesseract.min.js';
                script.onload = resolve;
                script.onerror = reject;
                document.head.appendChild(script);
            });
        },

        updateProgress(message) {
            const progressBar = document.getElementById('ocrProgressFill');
            if (progressBar && message.progress !== undefined) {
                progressBar.style.width = `${Math.round(message.progress * 100)}%`;
            }
            const statusEl = document.getElementById('ocrStatus');
            if (statusEl && message.status) {
                statusEl.textContent = this.traducirEstado(message.status);
            }
        },

        traducirEstado(status) {
            const mapa = {
                'loading tesseract core': 'Cargando motor OCR...',
                'initializing tesseract': 'Inicializando...',
                'loading language traineddata': 'Cargando idioma español...',
                'initializing api': 'Preparando API...',
                'recognizing text': 'Reconociendo texto...'
            };
            return mapa[status] || status;
        },

        async abrirCamara() {
            try {
                this.stream = await navigator.mediaDevices.getUserMedia({
                    video: { facingMode: 'environment', width: { ideal: 1920 }, height: { ideal: 1080 } },
                    audio: false
                });
                const video = document.getElementById('ocrCameraVideo');
                video.srcObject = this.stream;
                return true;
            } catch (err) {
                console.error('Error al acceder a la cámara:', err);
                this.mostrarError('No se pudo acceder a la cámara. Use el botón "Cargar archivo" en su lugar.');
                return false;
            }
        },

        cerrarCamara() {
            if (this.stream) {
                this.stream.getTracks().forEach(t => t.stop());
                this.stream = null;
            }
            const video = document.getElementById('ocrCameraVideo');
            if (video) video.srcObject = null;
        },

        capturarFoto() {
            const video = document.getElementById('ocrCameraVideo');
            const canvas = document.getElementById('ocrCameraCanvas');
            if (!video || !canvas) return null;
            canvas.width = video.videoWidth;
            canvas.height = video.videoHeight;
            const ctx = canvas.getContext('2d');
            ctx.drawImage(video, 0, 0);
            return canvas.toDataURL('image/png');
        },

        async procesarImagen(imagenSrc) {
            try {
                this.mostrarProgreso(true);
                const worker = await this.init();
                const { data } = await worker.recognize(imagenSrc);
                this.mostrarProgreso(false);
                return this.extraerDatosLicencia(data.text);
            } catch (err) {
                this.mostrarProgreso(false);
                console.error('Error OCR:', err);
                this.mostrarError('No se pudo procesar la imagen. Intente con otra foto más clara.');
                return null;
            }
        },

        extraerDatosLicencia(texto) {
            const resultado = {
                numero: null,
                categoria: null,
                fechaVencimiento: null,
                fechaEmision: null,
                nombre: null
            };
            const textoLimpio = texto.replace(/\s+/g, ' ').trim();

            const numMatch = textoLimpio.match(/(?:N[°ºO]?|NRO|NUMERO|NÚMERO|NO\.?)\s*[:.]?\s*(\d[\d\-\.]+\d)/i);
            if (numMatch) {
                resultado.numero = numMatch[1].replace(/[\-\.]/g, '');
            } else {
                const anyNumber = textoLimpio.match(/\b(\d{9,12})\b/);
                if (anyNumber) resultado.numero = anyNumber[1];
            }

            const catMatch = textoLimpio.match(/\b(?:CAT(?:EGORIA)?|CATEGOR[ÍI]A)\s*[:.]?\s*(00|01|02|03|04)\b/i);
            if (catMatch) {
                resultado.categoria = catMatch[1];
            } else {
                const catInline = textoLimpio.match(/\b(00|01|02|03|04)\b(?=\s|$)/);
                if (catInline) resultado.categoria = catInline[1];
            }

            const fechas = [];
            const fechaRegex = /\b(\d{1,2})[\/\-\.](\d{1,2})[\/\-\.](\d{2,4})\b/g;
            let m;
            while ((m = fechaRegex.exec(textoLimpio)) !== null) {
                const dia = parseInt(m[1], 10);
                const mes = parseInt(m[2], 10);
                let anio = parseInt(m[3], 10);
                if (anio < 100) anio += 2000;
                if (mes >= 1 && mes <= 12 && dia >= 1 && dia <= 31 && anio >= 1990 && anio <= 2050) {
                    fechas.push(new Date(anio, mes - 1, dia));
                }
            }
            if (fechas.length > 0) {
                fechas.sort((a, b) => a - b);
                resultado.fechaEmision = fechas[0];
                if (fechas.length > 1) resultado.fechaVencimiento = fechas[fechas.length - 1];
            }

            return resultado;
        },

        mostrarProgreso(visible) {
            const div = document.getElementById('ocrProgressContainer');
            if (div) div.style.display = visible ? 'block' : 'none';
            if (visible) {
                const fill = document.getElementById('ocrProgressFill');
                if (fill) fill.style.width = '0%';
                const status = document.getElementById('ocrStatus');
                if (status) status.textContent = 'Iniciando...';
            }
        },

        mostrarError(msg) {
            const errEl = document.getElementById('ocrError');
            if (errEl) {
                errEl.textContent = msg;
                errEl.style.display = 'block';
                setTimeout(() => errEl.style.display = 'none', 5000);
            } else {
                alert(msg);
            }
        },

        async poblarCampos(datos) {
            if (!datos) return;
            if (datos.numero) {
                const numField = document.querySelector('[name="NumeroLicencia"]');
                if (numField) numField.value = datos.numero;
            }
            if (datos.categoria) {
                const catField = document.querySelector('[name="CategoriaLicencia"]');
                if (catField) {
                    const catMap = { '00': '0', '01': '1', '02': '2', '03': '3', '04': '4' };
                    catField.value = catMap[datos.categoria] || '';
                }
            }
            if (datos.fechaVencimiento) {
                const vencField = document.querySelector('[name="FechaVencimientoLicencia"]');
                if (vencField) vencField.value = datos.fechaVencimiento.toISOString().split('T')[0];
            }
            if (datos.fechaEmision) {
                const emiField = document.querySelector('[name="FechaEmisionLicencia"]');
                if (emiField) emiField.value = datos.fechaEmision.toISOString().split('T')[0];
            }
        }
    };

    // ============================================================================
    // VALIDACIÓN KYC EN VIVO
    // ============================================================================
    const KycLiveValidator = {
        clienteId: null,
        vehiculoId: null,
        tipoDocumento: null,

        async validar(clienteId, vehiculoId, tipoDocumento) {
            this.clienteId = clienteId;
            this.vehiculoId = vehiculoId;
            this.tipoDocumento = tipoDocumento;
            try {
                const resp = await fetch(`/Clientes/ValidarKyc?clienteId=${clienteId}&vehiculoId=${vehiculoId}&tipoDocumento=${tipoDocumento}`);
                if (!resp.ok) throw new Error('Error al validar KYC');
                return await resp.json();
            } catch (err) {
                console.error('Error validación KYC:', err);
                return null;
            }
        }
    };

    // ============================================================================
    // BINDINGS DE UI
    // ============================================================================
    document.addEventListener('DOMContentLoaded', function () {
        // Toggle persona natural/jurídica
        const tipoSelect = document.getElementById('tipoPersonaSelect');
        if (tipoSelect) {
            tipoSelect.addEventListener('change', function () {
                const esJuridica = this.value === '2';
                const sec1 = document.getElementById('seccionPersonaNatural');
                const sec2 = document.getElementById('seccionPersonaJuridica');
                const sec3 = document.getElementById('seccionLicencia');
                if (sec1) sec1.style.display = esJuridica ? 'none' : '';
                if (sec2) sec2.style.display = esJuridica ? '' : 'none';
                if (sec3) sec3.style.display = esJuridica ? 'none' : '';
            });
        }

        // Botón OCR Licencia
        const btnOcr = document.getElementById('btnOcrLicencia');
        if (btnOcr) {
            btnOcr.addEventListener('click', () => abrirModalOcr());
        }

        // Modal de OCR
        const btnIniciarCamara = document.getElementById('btnIniciarCamara');
        if (btnIniciarCamara) {
            btnIniciarCamara.addEventListener('click', () => OcrLicencia.abrirCamara());
        }
        const btnCapturar = document.getElementById('btnCapturarFoto');
        if (btnCapturar) {
            btnCapturar.addEventListener('click', async () => {
                const img = OcrLicencia.capturarFoto();
                if (img) {
                    const datos = await OcrLicencia.procesarImagen(img);
                    OcrLicencia.cerrarCamara();
                    if (datos) {
                        await OcrLicencia.poblarCampos(datos);
                        cerrarModalOcr();
                    }
                }
            });
        }
        const fileInput = document.getElementById('ocrFileInput');
        if (fileInput) {
            fileInput.addEventListener('change', async function (e) {
                const file = e.target.files[0];
                if (!file) return;
                const reader = new FileReader();
                reader.onload = async function (ev) {
                    const datos = await OcrLicencia.procesarImagen(ev.target.result);
                    if (datos) {
                        await OcrLicencia.poblarCampos(datos);
                        cerrarModalOcr();
                    }
                };
                reader.readAsDataURL(file);
            });
        }
        const btnCerrarCamara = document.getElementById('btnCerrarCamara');
        if (btnCerrarCamara) {
            btnCerrarCamara.addEventListener('click', () => OcrLicencia.cerrarCamara());
        }
    });

    function abrirModalOcr() {
        const modal = document.getElementById('ocrModal');
        if (!modal) {
            crearModalOcr();
        }
        const m = document.getElementById('ocrModal');
        const bs = new bootstrap.Modal(m);
        bs.show();
        m.addEventListener('hidden.bs.modal', () => OcrLicencia.cerrarCamara(), { once: true });
    }

    function cerrarModalOcr() {
        const m = document.getElementById('ocrModal');
        if (m) {
            const bs = bootstrap.Modal.getInstance(m);
            if (bs) bs.hide();
        }
    }

    function crearModalOcr() {
        const html = `
<div class="modal fade" id="ocrModal" tabindex="-1">
    <div class="modal-dialog modal-lg">
        <div class="modal-content">
            <div class="modal-header">
                <h5 class="modal-title"><i class="ri-camera-line me-1"></i>Escanear Licencia de Conducir</h5>
                <button type="button" class="btn-close" data-bs-dismiss="modal" id="btnCerrarCamara"></button>
            </div>
            <div class="modal-body text-center">
                <p class="text-muted small">Tome una foto clara del frente de la licencia. Los datos se extraerán automáticamente.</p>
                <div class="mb-3">
                    <video id="ocrCameraVideo" autoplay playsinline></video>
                    <canvas id="ocrCameraCanvas"></canvas>
                </div>
                <div id="ocrProgressContainer" class="ocr-progress" style="display:none;">
                    <div class="ocr-progress-bar">
                        <div id="ocrProgressFill" class="ocr-progress-fill"></div>
                    </div>
                    <small class="text-muted mt-2 d-block"><i class="ri-loader-4-line"></i> <span id="ocrStatus">Iniciando...</span></small>
                </div>
                <div id="ocrError" class="alert alert-danger" style="display:none;"></div>
                <div class="d-flex gap-2 justify-content-center flex-wrap mt-3">
                    <button type="button" class="btn btn-primary" id="btnIniciarCamara">
                        <i class="ri-camera-line me-1"></i>Iniciar Cámara
                    </button>
                    <button type="button" class="btn btn-success" id="btnCapturarFoto">
                        <i class="ri-camera-fill me-1"></i>Capturar y Analizar
                    </button>
                    <label class="btn btn-soft-primary mb-0">
                        <i class="ri-upload-line me-1"></i>Cargar Archivo
                        <input type="file" id="ocrFileInput" accept="image/*" style="display:none;" />
                    </label>
                </div>
            </div>
        </div>
    </div>
</div>`;
        const div = document.createElement('div');
        div.innerHTML = html;
        document.body.appendChild(div.firstElementChild);

        document.getElementById('btnIniciarCamara').addEventListener('click', () => OcrLicencia.abrirCamara());
        document.getElementById('btnCapturarFoto').addEventListener('click', async () => {
            const img = OcrLicencia.capturarFoto();
            if (img) {
                const datos = await OcrLicencia.procesarImagen(img);
                OcrLicencia.cerrarCamara();
                if (datos) {
                    await OcrLicencia.poblarCampos(datos);
                    cerrarModalOcr();
                }
            }
        });
        document.getElementById('ocrFileInput').addEventListener('change', async function (e) {
            const file = e.target.files[0];
            if (!file) return;
            const reader = new FileReader();
            reader.onload = async function (ev) {
                const datos = await OcrLicencia.procesarImagen(ev.target.result);
                if (datos) {
                    await OcrLicencia.poblarCampos(datos);
                    cerrarModalOcr();
                }
            };
            reader.readAsDataURL(file);
        });
    }

    // Exponer al scope global para uso desde vistas
    window.OcrLicencia = OcrLicencia;
    window.KycLiveValidator = KycLiveValidator;
})();
