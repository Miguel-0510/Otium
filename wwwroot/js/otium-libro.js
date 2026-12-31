// otium-libro.js — Animación 3D de apertura/cierre de libro (Fase 7)
// Usa anime.js local (ESM, v5). Máximo 800 ms. Respeta prefers-reduced-motion.
import { createTimeline, cubicBezier } from '../lib/animejs/anime.esm.js';

const EASE_SALIDA = cubicBezier(0.22, 1, 0.36, 1);
const EASE_TAPA = cubicBezier(0.45, 0, 0.2, 1);
const EASE_CIERRE = cubicBezier(0.42, 0, 0.22, 1);
const MEDIA_MOVIL = '(max-width: 767px)';

let estado = 'cerrado'; // 'cerrado' | 'abriendo' | 'abierto' | 'cerrando'
let contenedor = null;
let escena = null;
let fondo = null;
let paginas = null;
let portadaVuelo = null;
let portada = null;
let hojas = [];
let dotNetRef = null;
let libroId = null;
let focoPrevio = null;
let rectOrigen = null;
let animacionActual = null;
let promesaApertura = null;
let solicitudCierreEnCurso = false;

const movimientoReducido = () =>
    window.matchMedia('(prefers-reduced-motion: reduce)').matches;

const esVisible = (elemento) => {
    if (!(elemento instanceof HTMLElement)) return false;
    if (elemento.offsetParent === null && getComputedStyle(elemento).position !== 'fixed') {
        return false;
    }
    return getComputedStyle(elemento).visibility !== 'hidden';
};

const focusablesDe = (raiz) => {
    if (!raiz) return [];
    const selector = [
        'a[href]',
        'button:not([disabled])',
        'input:not([disabled])',
        'select:not([disabled])',
        'textarea:not([disabled])',
        '[tabindex]:not([tabindex="-1"])'
    ].join(',');
    return Array.from(raiz.querySelectorAll(selector)).filter(esVisible);
};

const escaparSelector = (valor) => {
    if (typeof CSS !== 'undefined' && typeof CSS.escape === 'function') {
        return CSS.escape(valor);
    }
    return String(valor).replace(/["\\]/g, '\\$&');
};

const buscarOrigen = () => {
    if (!libroId) return null;
    const selector = `.repisa-contenedor [data-portada="${escaparSelector(libroId)}"]`;
    const elemento = document.querySelector(selector);
    if (!(elemento instanceof HTMLElement)) return null;
    const caratula = elemento.querySelector('.caratula');
    return caratula instanceof HTMLElement ? caratula : elemento;
};

const calcularFlip = (rectOrigenActual, rectDestino) => {
    if (!rectOrigenActual || !rectDestino) return null;
    if (rectDestino.width <= 0 || rectDestino.height <= 0) return null;
    if (rectOrigenActual.width <= 0 || rectOrigenActual.height <= 0) return null;
    return {
        dx: (rectOrigenActual.left + rectOrigenActual.width / 2)
            - (rectDestino.left + rectDestino.width / 2),
        dy: (rectOrigenActual.top + rectOrigenActual.height / 2)
            - (rectDestino.top + rectDestino.height / 2),
        sx: rectOrigenActual.width / rectDestino.width,
        sy: rectOrigenActual.height / rectDestino.height
    };
};

const limpiarEstilosAnimacion = () => {
    const elementos = [fondo, paginas, portadaVuelo, portada, ...hojas];
    for (const elemento of elementos) {
        if (!elemento) continue;
        elemento.style.transform = '';
        elemento.style.opacity = '';
        elemento.style.willChange = '';
    }
};

const enfocarDialogo = () => {
    if (!escena) return;
    const objetivo = escena.querySelector('.libro-cerrar')
        || focusablesDe(escena)[0]
        || escena;
    if (objetivo instanceof HTMLElement) {
        objetivo.focus({ preventScroll: true });
    }
};

const asegurarFocoEnDialogo = () => {
    if (!escena) return;
    if (!escena.contains(document.activeElement)) {
        enfocarDialogo();
    }
};

const restaurarFoco = () => {
    const candidato = focoPrevio && focoPrevio.isConnected
        ? focoPrevio
        : buscarOrigen();
    if (candidato instanceof HTMLElement && candidato.isConnected) {
        candidato.focus({ preventScroll: true });
    }
};

const solicitarCierre = () => {
    if (estado !== 'abierto' || solicitudCierreEnCurso || !dotNetRef) return;
    solicitudCierreEnCurso = true;
    try {
        Promise.resolve(dotNetRef.invokeMethodAsync('SolicitarCierreDesdeJs'))
            .catch((error) => console.error('otiumLibro: no se pudo solicitar el cierre', error))
            .finally(() => { solicitudCierreEnCurso = false; });
    } catch (error) {
        solicitudCierreEnCurso = false;
        console.error('otiumLibro: no se pudo solicitar el cierre', error);
    }
};

const onFondoClick = (evento) => {
    if (estado !== 'abierto') return;
    if (evento.target === fondo || evento.target === contenedor) {
        solicitarCierre();
    }
};

const onKeydown = (evento) => {
    if (!escena) return;

    if (evento.key === 'Escape') {
        if (estado === 'abierto') {
            evento.preventDefault();
            solicitarCierre();
        }
        return;
    }

    if (evento.key !== 'Tab' || (estado !== 'abierto' && estado !== 'abriendo')) {
        return;
    }

    const panel = escena.querySelector('.libro-confirmacion') || escena;
    const focusables = focusablesDe(panel);
    if (focusables.length === 0) {
        evento.preventDefault();
        panel.focus({ preventScroll: true });
        return;
    }

    const primero = focusables[0];
    const ultimo = focusables[focusables.length - 1];
    const activo = document.activeElement;

    if (evento.shiftKey) {
        if (activo === primero || !panel.contains(activo)) {
            evento.preventDefault();
            ultimo.focus({ preventScroll: true });
        }
    } else if (activo === ultimo || !panel.contains(activo)) {
        evento.preventDefault();
        primero.focus({ preventScroll: true });
    }
};

const desconectarActual = () => {
    if (contenedor) {
        contenedor.removeEventListener('click', onFondoClick);
    }
    document.removeEventListener('keydown', onKeydown);
    if (animacionActual) {
        try {
            animacionActual.cancel?.();
        } catch (error) {
            console.warn('otiumLibro: no se pudo cancelar la animación anterior', error);
        }
        animacionActual = null;
    }
};

const reiniciarEstado = () => {
    estado = 'cerrado';
    contenedor = null;
    escena = null;
    fondo = null;
    paginas = null;
    portadaVuelo = null;
    portada = null;
    hojas = [];
    dotNetRef = null;
    libroId = null;
    focoPrevio = null;
    rectOrigen = null;
    animacionActual = null;
    promesaApertura = null;
    solicitudCierreEnCurso = false;
};

export function inicializar(contenedorId, referenciaDotNet, idLibro) {
    desconectarActual();
    reiniciarEstado();

    contenedor = document.getElementById(contenedorId);
    if (!contenedor) return;

    escena = contenedor.querySelector('.libro-3d');
    fondo = contenedor.querySelector('.libro-fondo');
    paginas = contenedor.querySelector('.libro-paginas');
    portadaVuelo = contenedor.querySelector('.libro-portada-vuelo');
    portada = contenedor.querySelector('.libro-portada');
    hojas = Array.from(contenedor.querySelectorAll('.libro-hoja'));

    if (!escena || !portadaVuelo || !portada) {
        reiniciarEstado();
        return;
    }

    dotNetRef = referenciaDotNet ?? null;
    libroId = idLibro == null ? null : String(idLibro);
    contenedor.hidden = true;
    contenedor.classList.remove('animando', 'abierto', 'cerrando');
    contenedor.addEventListener('click', onFondoClick);
    document.addEventListener('keydown', onKeydown);
}

const aplicarEstadoInicialApertura = (flip) => {
    fondo.style.opacity = '0';
    paginas.style.opacity = '0';
    portada.style.transform = 'rotateY(0deg)';
    portadaVuelo.style.transform =
        `translate(${flip.dx}px, ${flip.dy}px) scale(${flip.sx}, ${flip.sy})`;
    for (const hoja of hojas) {
        hoja.style.transform = 'rotateY(0deg)';
    }
};

const finalizarApertura = () => {
    if (!contenedor) return;
    limpiarEstilosAnimacion();
    contenedor.classList.remove('animando');
    contenedor.classList.add('abierto');
    estado = 'abierto';
    animacionActual = null;
    asegurarFocoEnDialogo();
};

export function abrir() {
    if (!contenedor) return Promise.resolve();
    if (estado !== 'cerrado') return promesaApertura ?? Promise.resolve();

    estado = 'abriendo';
    focoPrevio = document.activeElement instanceof HTMLElement
        ? document.activeElement
        : null;

    const origen = buscarOrigen();
    rectOrigen = origen ? origen.getBoundingClientRect() : null;

    contenedor.hidden = false;
    document.documentElement.classList.add('libro-abierto');

    if (movimientoReducido()) {
        contenedor.classList.remove('animando', 'cerrando');
        contenedor.classList.add('abierto');
        estado = 'abierto';
        asegurarFocoEnDialogo();

        const animacion = contenedor.animate(
            [{ opacity: 0 }, { opacity: 1 }],
            { duration: 160, easing: 'ease' }
        );
        animacion.finished
            .catch(() => { /* animación reemplazada por un cierre */ })
            .finally(() => {
                if (contenedor) contenedor.style.opacity = '';
            });
        return Promise.resolve();
    }

    contenedor.classList.remove('abierto', 'cerrando');
    contenedor.classList.add('animando');
    limpiarEstilosAnimacion();

    const rectDestino = portadaVuelo.getBoundingClientRect();
    const flip = calcularFlip(rectOrigen, rectDestino)
        ?? { dx: 0, dy: 24, sx: 0.86, sy: 0.86 };

    aplicarEstadoInicialApertura(flip);
    asegurarFocoEnDialogo();

    const linea = createTimeline({ defaults: { ease: EASE_SALIDA } });

    if (fondo) {
        linea.add(fondo, { opacity: [0, 1], duration: 220, ease: 'linear' }, 0);
    }
    linea.add(portadaVuelo, {
        translateX: [flip.dx, 0],
        translateY: [flip.dy, 0],
        scaleX: [flip.sx, 1],
        scaleY: [flip.sy, 1],
        duration: 320
    }, 0);
    if (paginas) {
        linea.add(paginas, { opacity: [0, 1], duration: 160, ease: 'linear' }, 200);
    }
    linea.add(portada, {
        rotateY: [0, -180],
        duration: 230,
        ease: EASE_TAPA
    }, 270);
    hojas.forEach((hoja, indice) => {
        linea.add(hoja, {
            rotateY: [0, -180],
            duration: 220,
            ease: EASE_TAPA
        }, 460 + indice * 45);
    });

    animacionActual = linea;
    promesaApertura = (async () => {
        try {
            await linea;
        } catch (error) {
            console.error('otiumLibro: error al animar la apertura', error);
        }
        if (estado !== 'abriendo' || !contenedor) return;
        finalizarApertura();
    })();

    return promesaApertura;
}

const finalizarCierre = () => {
    if (!contenedor) return;
    limpiarEstilosAnimacion();
    contenedor.classList.remove('cerrando', 'animando', 'abierto');
    contenedor.hidden = true;
    document.documentElement.classList.remove('libro-abierto');
    estado = 'cerrado';
    animacionActual = null;
    promesaApertura = null;
    restaurarFoco();
};

export async function cerrar() {
    if (!contenedor) return;
    if (estado === 'cerrando' || estado === 'cerrado') return;

    if (estado === 'abriendo' && promesaApertura) {
        try {
            await promesaApertura;
        } catch (error) {
            console.error('otiumLibro: error al esperar la apertura', error);
        }
    }

    if (!contenedor || estado !== 'abierto') return;

    estado = 'cerrando';
    solicitudCierreEnCurso = false;

    if (movimientoReducido()) {
        try {
            const animacion = contenedor.animate(
                [{ opacity: 1 }, { opacity: 0 }],
                { duration: 160, easing: 'ease' }
            );
            await animacion.finished;
        } catch (error) {
            console.warn('otiumLibro: animación de cierre reducido interrumpida', error);
        }
        if (!contenedor || estado !== 'cerrando') return;
        contenedor.style.opacity = '';
        finalizarCierre();
        return;
    }

    contenedor.classList.remove('abierto', 'animando');
    contenedor.classList.add('cerrando');
    limpiarEstilosAnimacion();

    if (fondo) fondo.style.opacity = '1';
    if (paginas) paginas.style.opacity = '1';
    portada.style.transform = 'rotateY(-180deg)';

    const rectDestino = portadaVuelo.getBoundingClientRect();
    const origenActual = buscarOrigen();
    const rectoOrigen = origenActual ? origenActual.getBoundingClientRect() : rectOrigen;
    const flip = calcularFlip(rectoOrigen, rectDestino);

    const linea = createTimeline({ defaults: { ease: EASE_SALIDA } });

    if (paginas) {
        linea.add(paginas, { opacity: [1, 0], duration: 130, ease: 'linear' }, 0);
    }
    linea.add(portada, {
        rotateY: [-180, 0],
        duration: 190,
        ease: EASE_CIERRE
    }, 0);

    if (flip) {
        linea.add(portadaVuelo, {
            translateX: [0, flip.dx],
            translateY: [0, flip.dy],
            scaleX: [1, flip.sx],
            scaleY: [1, flip.sy],
            duration: 240
        }, 170);
    } else {
        linea.add(portadaVuelo, {
            opacity: [1, 0],
            duration: 200,
            ease: 'linear'
        }, 170);
    }

    if (fondo) {
        linea.add(fondo, { opacity: [1, 0], duration: 240, ease: 'linear' }, 180);
    }

    animacionActual = linea;
    try {
        await linea;
    } catch (error) {
        console.error('otiumLibro: error al animar el cierre', error);
    }

    if (!contenedor || estado !== 'cerrando') return;
    finalizarCierre();
}

export function enfocarConfirmacion() {
    if (!escena) return;
    const panel = escena.querySelector('.libro-confirmacion');
    if (!panel) {
        enfocarDialogo();
        return;
    }
    const objetivo = panel.querySelector('[data-foco-inicial]')
        || focusablesDe(panel)[0];
    if (objetivo instanceof HTMLElement) {
        objetivo.focus({ preventScroll: true });
    }
}

export function enfocarLibro() {
    if (!escena) return;
    if (!escena.contains(document.activeElement)) {
        enfocarDialogo();
    }
}

export function esVistaMovil() {
    return window.matchMedia(MEDIA_MOVIL).matches;
}

export function limpiar(contenedorId) {
    if (contenedorId && contenedor && contenedor.id !== contenedorId) {
        return;
    }
    desconectarActual();
    if (contenedor) {
        contenedor.classList.remove('animando', 'abierto', 'cerrando');
    }
    document.documentElement.classList.remove('libro-abierto');
    reiniciarEstado();
}

if (typeof window !== 'undefined') {
    window.otiumLibro = {
        inicializar,
        abrir,
        cerrar,
        enfocarConfirmacion,
        enfocarLibro,
        esVistaMovil,
        limpiar
    };
}
