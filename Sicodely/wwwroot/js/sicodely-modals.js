// ==========================================
// SICODELY - MODALES PERSONALIZADOS GLOBALES
// ==========================================

(function () {
    // Crear el HTML del modal dinámicamente al cargar la página
    const modalHTML = `
        <div class="modal-overlay-sicodely" id="modalSicodely">
            <div class="modal-box-sicodely">
                <div class="modal-icon-sicodely" id="modalIcon"><i class="fas fa-question-circle"></i></div>
                <h3 class="modal-title-sicodely" id="modalTitle">¿Estás seguro?</h3>
                <p class="modal-message-sicodely" id="modalMessage">Esta acción no se puede deshacer.</p>
                <div class="modal-buttons-sicodely">
                    <button class="btn-modal-sicodely btn-modal-cancel-sicodely" id="btnModalCancel">Cancelar</button>
                    <button class="btn-modal-sicodely btn-modal-confirm-sicodely" id="btnModalConfirm">Aceptar</button>
                </div>
            </div>
        </div>
    `;

    // Crear el CSS del modal dinámicamente
    const modalCSS = `
        <style>
            .modal-overlay-sicodely {
                position: fixed; top: 0; left: 0; width: 100%; height: 100%;
                background: rgba(0, 0, 0, 0.75); backdrop-filter: blur(6px);
                display: none; align-items: center; justify-content: center; z-index: 99999;
                animation: fadeInModal 0.3s ease-out;
                font-family: 'Inter', sans-serif;
            }
            .modal-overlay-sicodely.active { display: flex; }
            
            @keyframes fadeInModal { from { opacity: 0; } to { opacity: 1; } }
            
            .modal-box-sicodely {
                background: rgba(35, 45, 46, 0.95); backdrop-filter: blur(25px);
                border: 1px solid rgba(232, 156, 154, 0.4); border-radius: 24px;
                padding: 2rem; max-width: 420px; width: 90%; text-align: center;
                box-shadow: 0 25px 50px rgba(0,0,0,0.6);
                animation: modalAppearSicodely 0.4s cubic-bezier(0.175, 0.885, 0.32, 1.275);
            }
            
            @keyframes modalAppearSicodely {
                from { opacity: 0; transform: scale(0.9) translateY(20px); }
                to { opacity: 1; transform: scale(1) translateY(0); }
            }
            
            .modal-icon-sicodely {
                font-size: 3rem; color: #E89C9A; margin-bottom: 1rem;
                animation: pulseIconSicodely 2s infinite;
            }
            
            @keyframes pulseIconSicodely {
                0%, 100% { transform: scale(1); }
                50% { transform: scale(1.1); }
            }
            
            .modal-title-sicodely {
                font-family: 'Playfair Display', serif; font-size: 1.5rem; color: #F5EFE6;
                margin-bottom: 0.5rem;
            }
            
            .modal-message-sicodely {
                color: #9EAAA9; font-size: 0.95rem; margin-bottom: 1.5rem; line-height: 1.5;
            }
            
            .modal-buttons-sicodely { display: flex; gap: 1rem; justify-content: center; }
            
            .btn-modal-sicodely {
                padding: 0.8rem 2rem; border-radius: 12px; font-weight: 700; font-size: 0.9rem;
                cursor: pointer; transition: 0.3s; border: none; flex: 1; max-width: 150px;
            }
            
            .btn-modal-confirm-sicodely {
                background: linear-gradient(135deg, #E89C9A, #8B5E3C);
                color: #fff; box-shadow: 0 4px 15px rgba(232,156,154,0.3);
            }
            .btn-modal-confirm-sicodely:hover { transform: translateY(-2px); box-shadow: 0 6px 20px rgba(232,156,154,0.5); }
            
            .btn-modal-cancel-sicodely {
                background: rgba(255,255,255,0.05); color: #9EAAA9;
                border: 1px solid rgba(255,255,255,0.1);
            }
            .btn-modal-cancel-sicodely:hover { background: rgba(255,255,255,0.1); color: #F5EFE6; }
        </style>
    `;

    // Insertar el CSS y el HTML en el documento
    document.head.insertAdjacentHTML('beforeend', modalCSS);
    document.body.insertAdjacentHTML('beforeend', modalHTML);

    const modal = document.getElementById('modalSicodely');
    const modalTitle = document.getElementById('modalTitle');
    const modalMessage = document.getElementById('modalMessage');
    const modalIcon = document.getElementById('modalIcon');
    const btnConfirm = document.getElementById('btnModalConfirm');
    const btnCancel = document.getElementById('btnModalCancel');

    let accionConfirmada = null;

    // Función para mostrar el modal
    window.mostrarModal = function (titulo, mensaje, tipo = 'confirm', accion = null, icono = null) {
        modalTitle.innerText = titulo;
        modalMessage.innerText = mensaje;

        if (icono) {
            modalIcon.innerHTML = `<i class="fas ${icono}"></i>`;
        } else {
            modalIcon.innerHTML = tipo === 'alert' ? '<i class="fas fa-info-circle"></i>' : '<i class="fas fa-question-circle"></i>';
        }

        // Mostrar u ocultar el botón de cancelar según el tipo
        if (tipo === 'alert') {
            btnCancel.style.display = 'none';
            btnConfirm.style.maxWidth = '100%';
        } else {
            btnCancel.style.display = 'block';
            btnConfirm.style.maxWidth = '150px';
        }

        modal.classList.add('active');
        accionConfirmada = accion;
    };

    // Función para cerrar el modal
    window.cerrarModal = function () {
        modal.classList.remove('active');
        accionConfirmada = null;
    };

    // Eventos de los botones
    btnConfirm.addEventListener('click', () => {
        if (accionConfirmada) accionConfirmada();
        cerrarModal();
    });

    btnCancel.addEventListener('click', () => {
        cerrarModal();
    });

    // Sobrescribir alert() nativo
    window.alert = function (mensaje) {
        mostrarModal('Aviso', mensaje, 'alert');
    };

    // Sobrescribir confirm() nativo
    window.confirm = function (mensaje) {
        return new Promise((resolve) => {
            mostrarModal('Confirmación', mensaje, 'confirm', () => resolve(true));
            // Si se cancela, el resolve no se llama, pero el modal se cierra
            btnCancel.addEventListener('click', () => resolve(false), { once: true });
        });
    };
})();