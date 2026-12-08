/**
 * Toast Notifications Manager - Facturapro
 */

const Toast = {
    containerId: 'toast-container',
    
    init() {
        if (!document.getElementById(this.containerId)) {
            const container = document.createElement('div');
            container.id = this.containerId;
            document.body.appendChild(container);
        }
    },

    show(title, message, type = 'success', duration = 5000) {
        this.init();
        const container = document.getElementById(this.containerId);
        
        const icons = {
            success: 'ri-checkbox-circle-line',
            error: 'ri-error-warning-line',
            info: 'ri-information-line',
            warning: 'ri-alert-line'
        };

        const toast = document.createElement('div');
        toast.className = `toast-item toast-${type}`;
        
        toast.innerHTML = `
            <div class="toast-icon">
                <i class="${icons[type]}"></i>
            </div>
            <div class="toast-content">
                <div class="toast-title">${title}</div>
                <div class="toast-message">${message}</div>
            </div>
            <div class="toast-close">
                <i class="ri-close-line"></i>
            </div>
            <div class="toast-progress">
                <div class="toast-progress-bar" style="animation: toast-progress ${duration}ms linear forwards;"></div>
            </div>
        `;

        container.appendChild(toast);

        // Forzar reflow para animación
        setTimeout(() => toast.classList.add('show'), 10);

        // Cerrar al click
        toast.querySelector('.toast-close').addEventListener('click', () => this.remove(toast));

        // Auto-eliminar
        if (duration > 0) {
            setTimeout(() => this.remove(toast), duration);
        }
    },

    remove(toast) {
        toast.classList.add('hide');
        toast.classList.remove('show');
        setTimeout(() => {
            if (toast.parentNode) {
                toast.parentNode.removeChild(toast);
            }
        }, 400);
    },

    success(title, message) { this.show(title, message, 'success'); },
    error(title, message) { this.show(title, message, 'error'); },
    info(title, message) { this.show(title, message, 'info'); },
    warning(title, message) { this.show(title, message, 'warning'); }
};

// Estilo para la barra de progreso
const style = document.createElement('style');
style.innerHTML = `
    @keyframes toast-progress {
        from { transform: scaleX(1); }
        to { transform: scaleX(0); }
    }
`;
document.head.appendChild(style);

// ============================================================
// MODALES DE CONFIRMACIÓN MODERNOS
// Reemplazan al confirm() nativo del navegador con un diseño
// consistente al sistema de Toasts (Bento / Material style).
// ============================================================

const Confirm = {
    /**
     * Muestra un diálogo de confirmación modal.
     * @param {Object} options
     * @param {string} options.title       Título principal (obligatorio)
     * @param {string} options.message     Mensaje/cuerpo (soporta HTML)
     * @param {string} options.type        success | danger | warning | info | question
     * @param {string} options.confirmText Texto del botón OK (default: "Confirmar")
     * @param {string} options.cancelText  Texto del botón Cancelar (default: "Cancelar")
     * @param {string} options.confirmClass Clase Bootstrap del botón OK
     * @returns {Promise<boolean>} true si confirma, false si cancela
     */
    show({
        title = '¿Está seguro?',
        message = '',
        type = 'question',
        confirmText = 'Confirmar',
        cancelText = 'Cancelar',
        confirmClass = 'btn-primary'
    } = {}) {
        return new Promise((resolve) => {
            // Eliminar modal previo si existe (evita stacking)
            const existing = document.getElementById('appConfirmModal');
            if (existing) existing.remove();

            const icons = {
                success:   { icon: 'ri-checkbox-circle-line',     color: '#10b981' },
                danger:    { icon: 'ri-error-warning-line',       color: '#ef4444' },
                warning:   { icon: 'ri-alert-line',               color: '#f59e0b' },
                info:      { icon: 'ri-information-line',         color: '#3b82f6' },
                question:  { icon: 'ri-question-line',            color: '#6658dd' }
            };
            const meta = icons[type] || icons.question;

            // Construir modal
            const modal = document.createElement('div');
            modal.id = 'appConfirmModal';
            modal.className = 'modal fade';
            modal.tabIndex = -1;
            modal.setAttribute('aria-hidden', 'true');
            modal.setAttribute('role', 'dialog');
            modal.innerHTML = `
                <div class="modal-dialog modal-dialog-centered">
                    <div class="modal-content border-0 shadow-lg" style="border-radius: 16px; overflow: hidden;">
                        <div class="modal-body p-4">
                            <div class="d-flex align-items-start mb-3">
                                <div class="confirm-icon-wrapper me-3 flex-shrink-0">
                                    <i class="${meta.icon}"></i>
                                </div>
                                <div class="flex-grow-1 pt-1">
                                    <h5 class="modal-title mb-2 fw-semibold">${title}</h5>
                                    <div class="text-muted">${message}</div>
                                </div>
                            </div>
                        </div>
                        <div class="modal-footer border-0 px-4 pb-4 pt-0 gap-2">
                            <button type="button" class="btn btn-light btn-cancel" data-result="false">${cancelText}</button>
                            <button type="button" class="btn ${confirmClass} btn-confirm" data-result="true">${confirmText}</button>
                        </div>
                    </div>
                </div>
            `;
            document.body.appendChild(modal);

            // Aplicar color dinámico al icono
            const iconWrapper = modal.querySelector('.confirm-icon-wrapper');
            iconWrapper.style.background = meta.color + '15';
            iconWrapper.style.color = meta.color;

            // Crear backdrop custom (más limpio que el default)
            const backdrop = document.createElement('div');
            backdrop.className = 'modal-backdrop fade show app-confirm-backdrop';
            document.body.appendChild(backdrop);
            document.body.classList.add('modal-open');

            // Inicializar Bootstrap modal
            const bsModal = new bootstrap.Modal(modal, {
                backdrop: 'static',
                keyboard: true,
                focus: true
            });

            const cleanup = (result) => {
                bsModal.hide();
                modal.addEventListener('hidden.bs.modal', () => {
                    modal.remove();
                    backdrop.remove();
                    if (!document.querySelector('.modal.show')) {
                        document.body.classList.remove('modal-open');
                    }
                }, { once: true });
                resolve(result);
            };

            // Listeners
            modal.querySelector('.btn-confirm').addEventListener('click', () => cleanup(true));
            modal.querySelector('.btn-cancel').addEventListener('click', () => cleanup(false));
            modal.addEventListener('keydown', (e) => {
                if (e.key === 'Escape') cleanup(false);
                if (e.key === 'Enter') cleanup(true);
            });

            bsModal.show();

            // Foco automático en el botón cancelar (seguro)
            setTimeout(() => modal.querySelector('.btn-cancel')?.focus(), 200);
        });
    }
};

// Estilos adicionales del modal
const confirmStyle = document.createElement('style');
confirmStyle.innerHTML = `
    #appConfirmModal .modal-content {
        animation: confirm-pop-in 0.25s cubic-bezier(0.34, 1.56, 0.64, 1);
    }
    #appConfirmModal .confirm-icon-wrapper {
        width: 48px;
        height: 48px;
        border-radius: 12px;
        display: flex;
        align-items: center;
        justify-content: center;
        font-size: 1.6rem;
        flex-shrink: 0;
    }
    #appConfirmModal .modal-footer .btn {
        min-width: 110px;
        font-weight: 500;
        border-radius: 8px;
        padding: 0.55rem 1.25rem;
    }
    #appConfirmModal .modal-footer .btn-light {
        background-color: #f3f4f6;
        border-color: #f3f4f6;
        color: #374151;
    }
    #appConfirmModal .modal-footer .btn-light:hover {
        background-color: #e5e7eb;
    }
    .app-confirm-backdrop {
        background-color: rgba(17, 24, 39, 0.55) !important;
        backdrop-filter: blur(2px);
    }
    @@keyframes confirm-pop-in {
        0%   { transform: scale(0.85); opacity: 0; }
        100% { transform: scale(1);    opacity: 1; }
    }
`;
document.head.appendChild(confirmStyle);

// Exportar globalmente
window.Toast = Toast;
window.Confirm = Confirm;
