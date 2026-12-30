// GlosarioDrawer interop - maneja foco, Escape y detección móvil
window.otiumGlosarioDrawer = {
    init(drawerRef, dotNetRef) {
        // En Blazor Server, ElementReference se resuelve con findElementByRef
        // Si no está disponible (prerender), reintentar
        let drawer = null;
        let intentos = 0;
        const maxIntentos = 50; // 50 * 50ms = 2.5s

        const resolverDrawer = () => {
            if (window.Blazor?.platform?.findElementByRef) {
                drawer = window.Blazor.platform.findElementByRef(drawerRef);
            }
            return drawer;
        };

        const esperarDrawer = () => {
            drawer = resolverDrawer();
            if (drawer || intentos >= maxIntentos) {
                if (!drawer) {
                    console.warn('GlosarioDrawer: no se pudo resolver ElementReference');
                }
                inicializar();
            } else {
                intentos++;
                setTimeout(esperarDrawer, 50);
            }
        };

        const inicializar = () => {
            if (!drawer) return;

            const fondo = drawer?.parentElement;

            // Detectar si es móvil (ancho < 700px) y notificar a .NET
            const actualizarEsMovil = () => {
                const esMovil = window.innerWidth < 700;
                dotNetRef.invokeMethodAsync('ActualizarEsMovil', esMovil).catch(() => {});
            };

            actualizarEsMovil();
            window.addEventListener('resize', actualizarEsMovil);

            // Atrapar foco en el drawer
            const enfocables = () => drawer?.querySelectorAll(
                'button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])'
            ) ?? [];

            const atraparFoco = (e) => {
                if (e.key !== 'Tab') return;
                const elementos = enfocables();
                if (elementos.length === 0) return;

                const primero = elementos[0];
                const ultimo = elementos[elementos.length - 1];

                if (e.shiftKey) {
                    if (document.activeElement === primero) {
                        e.preventDefault();
                        ultimo.focus();
                    }
                } else {
                    if (document.activeElement === ultimo) {
                        e.preventDefault();
                        primero.focus();
                    }
                }
            };

            drawer?.addEventListener('keydown', atraparFoco);

            // Enfocar el input de búsqueda al abrir
            const input = drawer?.querySelector('input[placeholder="Escribe aquí la palabra o frase"]');
            input?.focus();

            // Devolver función de limpieza
            return {
                dispose: () => {
                    window.removeEventListener('resize', actualizarEsMovil);
                    drawer?.removeEventListener('keydown', atraparFoco);
                }
            };
        };

        esperarDrawer();
    }
};