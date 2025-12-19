// ?? MDCRM API - Swagger UI JavaScript Enhancements

(function() {
    'use strict';

    // Configuración global
    const MDCRM_CONFIG = {
        version: '1.0.0',
        environment: 'development',
        features: {
            persistAuth: true,
            autoExpand: false,
            darkMode: false
        }
    };

    console.log('%c?? MDCRM API Swagger UI', 'color: #2563eb; font-size: 16px; font-weight: bold;');
    console.log('Version:', MDCRM_CONFIG.version);

    // Esperar a que Swagger UI esté completamente cargado
    function waitForSwaggerUI(callback) {
        if (window.ui && window.ui.getStore) {
            callback();
        } else {
            setTimeout(() => waitForSwaggerUI(callback), 100);
        }
    }

    // Función para mejorar la experiencia del usuario
    function enhanceSwaggerUI() {
        // 1. Añadir información de bienvenida
        addWelcomeMessage();
        
        // 2. Mejorar el botón de autorización
        enhanceAuthButton();
        
        // 3. Añadir shortcuts de teclado
        addKeyboardShortcuts();
        
        // 4. Persistir autorización
        if (MDCRM_CONFIG.features.persistAuth) {
            persistAuth();
        }
        
        // 5. Añadir tooltips informativos
        addTooltips();
        
        // 6. Mejorar feedback visual
        enhanceVisualFeedback();

        // 7. Auto-scroll a secciones
        addSectionNavigation();
    }

    // 1. Mensaje de bienvenida
    function addWelcomeMessage() {
        const infoSection = document.querySelector('.swagger-ui .info');
        if (infoSection && !document.querySelector('.mdcrm-welcome')) {
            const welcomeDiv = document.createElement('div');
            welcomeDiv.className = 'mdcrm-welcome';
            welcomeDiv.innerHTML = `
                <div style="
                    background: linear-gradient(135deg, #f0f9ff 0%, #e0f2fe 100%);
                    border: 1px solid #0ea5e9;
                    border-radius: 12px;
                    padding: 20px;
                    margin: 20px 0;
                    position: relative;
                    overflow: hidden;
                ">
                    <div style="position: absolute; top: -20px; right: -20px; font-size: 60px; opacity: 0.1;">??</div>
                    <h3 style="margin: 0 0 15px 0; color: #0c4a6e; font-size: 20px;">
                        ?? ¡Bienvenido a MDCRM API!
                    </h3>
                    <p style="margin: 0 0 10px 0; color: #164e63; line-height: 1.6;">
                        <strong>?? Para empezar:</strong><br>
                        1. Haz clic en el botón <strong>"Authorize"</strong> ??<br>
                        2. Usa las credenciales: <code>admin@mdcrm.com</code> / <code>Admin123!</code><br>
                        3. ¡Explora todos los endpoints disponibles! 
                    </p>
                    <div style="display: flex; gap: 10px; margin-top: 15px; flex-wrap: wrap;">
                        <span style="
                            background: #10b981; 
                            color: white; 
                            padding: 4px 8px; 
                            border-radius: 6px; 
                            font-size: 12px;
                            font-weight: 600;
                        ">? JWT Auth</span>
                        <span style="
                            background: #3b82f6; 
                            color: white; 
                            padding: 4px 8px; 
                            border-radius: 6px; 
                            font-size: 12px;
                            font-weight: 600;
                        ">??? Security Logging</span>
                        <span style="
                            background: #f59e0b; 
                            color: white; 
                            padding: 4px 8px; 
                            border-radius: 6px; 
                            font-size: 12px;
                            font-weight: 600;
                        ">?? Role-based Auth</span>
                    </div>
                </div>
            `;
            infoSection.appendChild(welcomeDiv);
        }
    }

    // 2. Mejorar botón de autorización
    function enhanceAuthButton() {
        const authButton = document.querySelector('.swagger-ui .btn.authorize');
        if (authButton) {
            // Añadir icono y texto mejorado
            authButton.innerHTML = '?? Authorize / Login';
            
            // Añadir tooltip
            authButton.title = 'Haz clic para autenticarte con JWT. Credenciales de prueba: admin@mdcrm.com / Admin123!';
            
            // Mejorar eventos
            authButton.addEventListener('click', function() {
                console.log('?? Opening authentication dialog...');
                
                // Añadir instrucciones dinámicas después de un breve delay
                setTimeout(() => {
                    const authModal = document.querySelector('.swagger-ui .auth-container');
                    if (authModal && !authModal.querySelector('.mdcrm-auth-help')) {
                        const helpDiv = document.createElement('div');
                        helpDiv.className = 'mdcrm-auth-help';
                        helpDiv.innerHTML = `
                            <div style="
                                background: #f0f9ff;
                                border: 1px solid #0ea5e9;
                                border-radius: 8px;
                                padding: 15px;
                                margin: 10px 0;
                            ">
                                <h4 style="margin: 0 0 10px 0; color: #0c4a6e; font-size: 16px;">
                                    ?? Credenciales de Prueba
                                </h4>
                                <p style="margin: 5px 0; color: #164e63; font-family: monospace; background: white; padding: 8px; border-radius: 4px;">
                                    <strong>Email:</strong> admin@mdcrm.com<br>
                                    <strong>Password:</strong> Admin123!
                                </p>
                                <small style="color: #64748b;">
                                    ?? Después del login, copia el accessToken y pégalo en el campo "Value" con el prefijo "Bearer "
                                </small>
                            </div>
                        `;
                        authModal.insertBefore(helpDiv, authModal.firstChild);
                    }
                }, 300);
            });
        }
    }

    // 3. Shortcuts de teclado
    function addKeyboardShortcuts() {
        document.addEventListener('keydown', function(e) {
            // Ctrl + A para abrir autorización
            if (e.ctrlKey && e.key === 'a') {
                e.preventDefault();
                const authButton = document.querySelector('.swagger-ui .btn.authorize');
                if (authButton) authButton.click();
            }
            
            // Ctrl + E para expandir/colapsar todo
            if (e.ctrlKey && e.key === 'e') {
                e.preventDefault();
                toggleAllOperations();
            }

            // Ctrl + F para enfocar el filtro
            if (e.ctrlKey && e.key === 'f') {
                e.preventDefault();
                const filterInput = document.querySelector('.swagger-ui .filter input');
                if (filterInput) filterInput.focus();
            }
        });

        // Mostrar shortcuts
        addShortcutsHelp();
    }

    function addShortcutsHelp() {
        const shortcutsDiv = document.createElement('div');
        shortcutsDiv.className = 'mdcrm-shortcuts';
        shortcutsDiv.innerHTML = `
            <div style="
                position: fixed;
                bottom: 20px;
                right: 20px;
                background: rgba(37, 99, 235, 0.9);
                color: white;
                padding: 10px 15px;
                border-radius: 8px;
                font-size: 12px;
                z-index: 10000;
                backdrop-filter: blur(10px);
                box-shadow: 0 4px 12px rgba(0, 0, 0, 0.2);
            ">
                <strong>?? Shortcuts:</strong><br>
                <code>Ctrl+A</code> Authorize<br>
                <code>Ctrl+E</code> Toggle All<br>
                <code>Ctrl+F</code> Filter
            </div>
        `;
        document.body.appendChild(shortcutsDiv);

        // Auto-hide después de 5 segundos
        setTimeout(() => {
            if (shortcutsDiv.parentNode) {
                shortcutsDiv.style.opacity = '0';
                shortcutsDiv.style.transition = 'opacity 0.5s';
                setTimeout(() => shortcutsDiv.remove(), 500);
            }
        }, 5000);
    }

    // 4. Persistir autorización
    function persistAuth() {
        // Escuchar cambios en la autorización
        const observer = new MutationObserver(function(mutations) {
            mutations.forEach(function(mutation) {
                if (mutation.target.classList && mutation.target.classList.contains('auth-btn-wrapper')) {
                    const authBtn = mutation.target.querySelector('.btn.authorize');
                    if (authBtn && authBtn.textContent.includes('Logout')) {
                        // Usuario está autenticado, guardar estado
                        localStorage.setItem('mdcrm_auth_status', 'authenticated');
                    } else {
                        localStorage.removeItem('mdcrm_auth_status');
                    }
                }
            });
        });

        const authWrapper = document.querySelector('.swagger-ui .auth-btn-wrapper');
        if (authWrapper) {
            observer.observe(authWrapper, { childList: true, subtree: true });
        }
    }

    // 5. Tooltips informativos
    function addTooltips() {
        // Tooltip para métodos HTTP
        const httpMethods = document.querySelectorAll('.swagger-ui .opblock-tag-section');
        httpMethods.forEach(method => {
            const httpType = method.querySelector('.opblock-tag');
            if (httpType) {
                const methodName = httpType.textContent.trim();
                httpType.title = getMethodTooltip(methodName);
            }
        });

        // Tooltip para códigos de estado
        const statusCodes = document.querySelectorAll('.swagger-ui .response-col_status');
        statusCodes.forEach(status => {
            const code = status.textContent.trim();
            status.title = getStatusCodeTooltip(code);
        });
    }

    function getMethodTooltip(method) {
        const tooltips = {
            'GET': '?? Obtiene datos sin modificar el servidor',
            'POST': '? Crea nuevos recursos en el servidor',
            'PUT': '?? Actualiza completamente un recurso existente',
            'PATCH': '?? Actualiza parcialmente un recurso existente',
            'DELETE': '??? Elimina un recurso del servidor'
        };
        return tooltips[method] || method;
    }

    function getStatusCodeTooltip(code) {
        const tooltips = {
            '200': '? OK - La solicitud fue exitosa',
            '201': '?? Created - Recurso creado exitosamente',
            '400': '? Bad Request - Error en los datos enviados',
            '401': '?? Unauthorized - Necesita autenticación',
            '403': '?? Forbidden - Sin permisos para esta acción',
            '404': '?? Not Found - Recurso no encontrado',
            '500': '?? Internal Server Error - Error en el servidor'
        };
        return tooltips[code] || `HTTP ${code}`;
    }

    // 6. Feedback visual mejorado
    function enhanceVisualFeedback() {
        // Animación para botones execute
        const style = document.createElement('style');
        style.textContent = `
            .swagger-ui .btn.execute:active {
                transform: scale(0.95) translateY(0);
                transition: all 0.1s ease;
            }
            
            .swagger-ui .opblock.is-open {
                box-shadow: 0 8px 25px rgba(37, 99, 235, 0.15);
            }
            
            .mdcrm-pulse {
                animation: mdcrm-pulse 2s infinite;
            }
            
            @keyframes mdcrm-pulse {
                0% { box-shadow: 0 0 0 0 rgba(37, 99, 235, 0.7); }
                70% { box-shadow: 0 0 0 10px rgba(37, 99, 235, 0); }
                100% { box-shadow: 0 0 0 0 rgba(37, 99, 235, 0); }
            }
        `;
        document.head.appendChild(style);
    }

    // 7. Navegación por secciones
    function addSectionNavigation() {
        const sections = document.querySelectorAll('.swagger-ui .opblock-tag-section');
        if (sections.length > 1) {
            const nav = document.createElement('div');
            nav.className = 'mdcrm-section-nav';
            nav.innerHTML = `
                <div style="
                    position: fixed;
                    top: 50%;
                    left: 20px;
                    transform: translateY(-50%);
                    background: white;
                    border-radius: 12px;
                    box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
                    padding: 10px;
                    z-index: 1000;
                ">
                    <h6 style="margin: 0 0 10px 0; padding: 0 8px; font-size: 12px; color: #64748b;">Sections</h6>
                    ${Array.from(sections).map((section, index) => {
                        const title = section.querySelector('.opblock-tag')?.textContent || `Section ${index + 1}`;
                        return `
                            <button onclick="document.querySelectorAll('.swagger-ui .opblock-tag-section')[${index}].scrollIntoView({behavior: 'smooth'})" 
                                style="
                                    display: block;
                                    width: 100%;
                                    padding: 8px 12px;
                                    margin: 2px 0;
                                    border: none;
                                    background: transparent;
                                    border-radius: 6px;
                                    text-align: left;
                                    font-size: 12px;
                                    color: #374151;
                                    cursor: pointer;
                                    transition: all 0.2s ease;
                                " 
                                onmouseover="this.style.background='#f3f4f6'" 
                                onmouseout="this.style.background='transparent'">
                                ${title}
                            </button>
                        `;
                    }).join('')}
                </div>
            `;
            document.body.appendChild(nav);
        }
    }

    // Función auxiliar para toggle operations
    function toggleAllOperations() {
        const operations = document.querySelectorAll('.swagger-ui .opblock');
        const isAnyOpen = Array.from(operations).some(op => op.classList.contains('is-open'));
        
        operations.forEach(operation => {
            const summary = operation.querySelector('.opblock-summary');
            if (summary && ((isAnyOpen && operation.classList.contains('is-open')) || (!isAnyOpen && !operation.classList.contains('is-open')))) {
                summary.click();
            }
        });
        
        console.log(isAnyOpen ? '?? Collapsed all operations' : '?? Expanded all operations');
    }

    // Función para mostrar notificaciones toast
    function showToast(message, type = 'info') {
        const toast = document.createElement('div');
        const colors = {
            info: '#3b82f6',
            success: '#10b981',
            warning: '#f59e0b',
            error: '#ef4444'
        };
        
        toast.innerHTML = message;
        toast.style.cssText = `
            position: fixed;
            top: 20px;
            right: 20px;
            background: ${colors[type]};
            color: white;
            padding: 15px 20px;
            border-radius: 8px;
            box-shadow: 0 4px 12px rgba(0, 0, 0, 0.2);
            z-index: 10000;
            font-size: 14px;
            font-weight: 500;
            max-width: 300px;
            word-wrap: break-word;
            animation: slideInFromRight 0.3s ease-out;
        `;
        
        document.body.appendChild(toast);
        
        setTimeout(() => {
            toast.style.animation = 'slideInFromRight 0.3s ease-out reverse';
            setTimeout(() => toast.remove(), 300);
        }, 4000);
    }

    // Interceptar respuestas para mostrar feedback
    function interceptResponses() {
        const originalFetch = window.fetch;
        window.fetch = function(...args) {
            return originalFetch.apply(this, args).then(response => {
                if (response.url.includes('/api/')) {
                    const method = args[1]?.method || 'GET';
                    if (response.ok) {
                        if (method === 'POST') showToast('? Recurso creado exitosamente', 'success');
                        if (method === 'PUT' || method === 'PATCH') showToast('? Recurso actualizado', 'success');
                        if (method === 'DELETE') showToast('? Recurso eliminado', 'success');
                    } else {
                        if (response.status === 401) showToast('?? Necesita autenticación', 'warning');
                        if (response.status === 403) showToast('?? Sin permisos', 'error');
                        if (response.status >= 500) showToast('?? Error del servidor', 'error');
                    }
                }
                return response;
            });
        };
    }

    // Inicializar cuando la página esté lista
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', () => {
            waitForSwaggerUI(enhanceSwaggerUI);
        });
    } else {
        waitForSwaggerUI(enhanceSwaggerUI);
    }

    // Interceptar respuestas para feedback
    interceptResponses();

    // API pública para interacciones externas
    window.MDCRM_Swagger = {
        version: MDCRM_CONFIG.version,
        showToast: showToast,
        toggleOperations: toggleAllOperations,
        config: MDCRM_CONFIG
    };

})();