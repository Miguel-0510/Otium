// Otium Motion System — Fase 3
// Crossfade, FLIP shared elements, Dock magnification, BlurText, Gradual Blur
// Requiere anime.js (ESM) en ./lib/animejs/anime.esm.js

import { animate as anime, Timeline, Timer, createSpring, createTimeline, createTimer, ease, eases, stagger, scrollContainers, utils } from '/lib/animejs/anime.esm.js';

// Exponer API pública INMEDIATAMENTE (antes de cualquier otra lógica)
window.otiumMotion = window.otiumMotion || {};

// ============================================================================
// ESTADO GLOBAL Y UTILIDADES
// ============================================================================

const estado = {
  transicionActiva: false,
  elementosCompartidos: new Map(),
  observadoresBlur: new Map(),
  dockTargets: new Set(),
  prefiereReducido: false,
};

function initPreferencias() {
  const mq = window.matchMedia('(prefers-reduced-motion: reduce)');
  estado.prefiereReducido = mq.matches;
  mq.addEventListener('change', (e) => { estado.prefiereReducido = e.matches; });
}

function elementoEnViewport(el, umbral) {
  umbral = umbral || 0;
  const rect = el.getBoundingClientRect();
  return rect.bottom > umbral && rect.top < (window.innerHeight - umbral);
}

// ============================================================================
// 1. CROSSFADE ENTRE VISTAS (Biblioteca, Diario, Glosario, Travesías)
// ============================================================================

let ultimaRuta = null;

function iniciarCrossfade(rutaNueva) {
  if (estado.prefiereReducido || estado.transicionActiva) return Promise.resolve();
  if (rutaNueva === ultimaRuta) return Promise.resolve();

  const main = document.querySelector('main') || document.querySelector('[role="main"]') || document.body;
  if (!main) return Promise.resolve();

  estado.transicionActiva = true;
  ultimaRuta = rutaNueva;

  const snapshot = main.cloneNode(true);
  snapshot.style.position = 'absolute';
  snapshot.style.inset = '0';
  snapshot.style.zIndex = '9998';
  snapshot.style.pointerEvents = 'none';
  main.parentNode.insertBefore(snapshot, main.nextSibling);

  snapshot.getBoundingClientRect();

  return new Promise((resolve) => {
    anime({
      targets: snapshot,
      opacity: [1, 0],
      translateY: [0, estado.prefiereReducido ? 0 : 8],
      duration: 220,
      easing: 'cubicBezier(0.22, 1, 0.36, 1)',
      complete: () => {
        snapshot.remove();
        estado.transicionActiva = false;
        resolve();
      }
    });

    const mainStyles = getComputedStyle(main);
    if (mainStyles.opacity === '0') {
      anime({
        targets: main,
        opacity: [0, 1],
        translateY: [estado.prefiereReducido ? 0 : -8, 0],
        duration: 300,
        easing: 'cubicBezier(0.22, 1, 0.36, 1)',
      });
    }
  });
}

// ============================================================================
// 2. FLIP SHARED ELEMENTS — Portada/Título del libro
// ============================================================================

function registrarElementoCompartido(id, elemento) {
  if (!elemento) return;
  estado.elementosCompartidos.set(id, elemento);
  elemento.dataset.flipId = id;
}

function prepararFlip(id) {
  const el = estado.elementosCompartidos.get(id);
  if (!el) return null;
  const rect = el.getBoundingClientRect();
  return { rect, el };
}

function animarFlip(id, rectOrigen) {
  if (estado.prefiereReducido) return Promise.resolve();
  const el = estado.elementosCompartidos.get(id);
  if (!el) return Promise.resolve();

  const rectDestino = el.getBoundingClientRect();
  const dx = rectOrigen.rect.left - rectDestino.left;
  const dy = rectOrigen.rect.top - rectDestino.top;
  const sx = rectOrigen.rect.width / rectDestino.width;
  const sy = rectOrigen.rect.height / rectDestino.height;

  return anime({
    targets: el,
    translateX: [dx, 0],
    translateY: [dy, 0],
    scaleX: [sx, 1],
    scaleY: [sy, 1],
    duration: 300,
    easing: 'cubicBezier(0.22, 1, 0.36, 1)',
  }).finished;
}

// ============================================================================
// 3. DOCK MAGNIFICATION — Escala 1.18 con vecinos suaves
// ============================================================================

function initDockMagnification(contenedor, selectores, opciones) {
  if (estado.prefiereReducido) return;
  if (!window.matchMedia('(hover: hover) and (pointer: fine)').matches) return;

  opciones = opciones || {};
  const escalaMax = opciones.escalaMax !== undefined ? opciones.escalaMax : 1.18;
  const radioVecinos = opciones.radioVecinos !== undefined ? opciones.radioVecinos : 120;
  const escalaVecino = opciones.escalaVecino !== undefined ? opciones.escalaVecino : 1.04;
  const duracion = opciones.duracion !== undefined ? opciones.duracion : 200;
  const easing = opciones.easing || 'cubicBezier(0.34, 1.56, 0.64, 1)';

  const items = Array.from(contenedor.querySelectorAll(selectores));
  items.forEach((item) => {
    estado.dockTargets.add(item);
    item.style.transformOrigin = 'center bottom';
    item.style.transition = `transform ${duracion}ms ${easing}, z-index 0ms`;
    item.style.zIndex = '1';
  });

  contenedor.addEventListener('mousemove', (e) => {
    const rect = contenedor.getBoundingClientRect();
    const mx = e.clientX - rect.left;
    const my = e.clientY - rect.top;

    items.forEach((item) => {
      const itemRect = item.getBoundingClientRect();
      const cx = itemRect.left - rect.left + itemRect.width / 2;
      const cy = itemRect.top - rect.top + itemRect.height / 2;
      const dist = Math.hypot(mx - cx, my - cy);

      if (dist < radioVecinos) {
        const factor = 1 - dist / radioVecinos;
        const escala = item === document.elementFromPoint(e.clientX, e.clientY) ? escalaMax : escalaVecino;
        const escalaFinal = 1 + (escala - 1) * factor;
        item.style.transform = `scale(${escalaFinal})`;
        item.style.zIndex = escalaFinal > 1.02 ? '10' : '1';
      } else {
        item.style.transform = 'scale(1)';
        item.style.zIndex = '1';
      }
    });
  });

  contenedor.addEventListener('mouseleave', () => {
    items.forEach((item) => {
      item.style.transform = 'scale(1)';
      item.style.zIndex = '1';
    });
  });

  items.forEach((item) => {
    item.addEventListener('focusin', () => {
      item.style.transform = `scale(${escalaMax})`;
      item.style.zIndex = '10';
    });
    item.addEventListener('focusout', () => {
      item.style.transform = 'scale(1)';
      item.style.zIndex = '1';
    });
  });
}

// ============================================================================
// 4. BLURTEXT / FOCUS REVEAL — Palabra a palabra con stagger
// ============================================================================

function initBlurText(contenedor, selector) {
  selector = selector || '.blur-text';
  const elementos = contenedor.querySelectorAll(selector);
  elementos.forEach((el) => {
    if (el.dataset.blurInited) return;
    el.dataset.blurInited = 'true';

    const texto = el.textContent.trim();
    const palabras = texto.split(/(\s+)/).filter((w) => w.length > 0);
    el.innerHTML = '';
    el.style.display = 'inline';

    const fragmento = document.createDocumentFragment();
    const sr = document.createElement('span');
    sr.className = 'sr-only';
    sr.textContent = texto;
    sr.setAttribute('aria-hidden', 'false');
    fragmento.appendChild(sr);

    palabras.forEach((palabra, i) => {
      const span = document.createElement('span');
      span.className = 'blur-word';
      span.textContent = palabra;
      span.style.cssText = `display: inline-block; filter: blur(8px); opacity: 0; transition: filter 600ms cubic-bezier(0.22,1,0.36,1), opacity 400ms cubic-bezier(0.22,1,0.36,1); transition-delay: ${i * 40}ms;`;
      fragmento.appendChild(span);
    });

    el.appendChild(fragmento);

    const obs = new IntersectionObserver((entries) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          requestAnimationFrame(() => {
            el.querySelectorAll('.blur-word').forEach((w) => {
              w.style.filter = 'blur(0)';
              w.style.opacity = '1';
            });
          });
          obs.unobserve(el);
        }
    });
  }, { threshold: 0.1 });
  obs.observe(el);
  estado.observadoresBlur.set(el, obs);
  });
}

// ============================================================================
// 5. GRADUAL BLUR — Bordes superior/inferior con backdrop-filter
// ============================================================================

function initGradualBlur(contenedor) {
  if (contenedor.dataset.blurInited) return;
  contenedor.dataset.blurInited = true;

  const superior = document.createElement('div');
  superior.className = 'gradual-blur superior';
  superior.style.cssText = 'position: absolute; top: 0; left: 0; right: 0; height: 80px; pointer-events: none; background: linear-gradient(to bottom, var(--fondo), transparent); mask-image: linear-gradient(to bottom, black 30%, transparent); -webkit-mask-image: linear-gradient(to bottom, black 30%, transparent); opacity: 0; transition: opacity 200ms;';

  const inferior = document.createElement('div');
  inferior.className = 'gradual-blur inferior';
  inferior.style.cssText = 'position: absolute; bottom: 0; left: 0; right: 0; height: 80px; pointer-events: none; background: linear-gradient(to top, var(--fondo), transparent); mask-image: linear-gradient(to top, black 30%, transparent); -webkit-mask-image: linear-gradient(to top, black 30%, transparent); opacity: 0; transition: opacity 200ms;';

  contenedor.style.position = 'relative';
  contenedor.appendChild(superior);
  contenedor.appendChild(inferior);

  function actualizar() {
    const scrollTop = contenedor.scrollTop;
    const scrollHeight = contenedor.scrollHeight;
    const clientHeight = contenedor.clientHeight;
    superior.style.opacity = scrollTop > 20 ? '1' : '0';
    inferior.style.opacity = (scrollTop + clientHeight) < (scrollHeight - 20) ? '1' : '0';
  }

  contenedor.addEventListener('scroll', actualizar, { passive: true });
  actualizar();
}

// ============================================================================
// 6. DARK MODE WIPE — Transición de barrido al cambiar tema
// ============================================================================

function crearWipeOverlay() {
  const overlay = document.createElement('div');
  overlay.className = 'theme-wipe-overlay';
  overlay.style.cssText = `
    position: fixed;
    inset: 0;
    pointer-events: none;
    z-index: 9999;
    background: var(--fondo);
    clip-path: inset(0 0 100% 0);
    transition: clip-path 450ms cubic-bezier(0.22, 1, 0.36, 1);
  `;
  document.body.appendChild(overlay);
  return overlay;
}

async function animarWipe(direccion) {
  if (estado.prefiereReducido) return Promise.resolve();

  const overlay = crearWipeOverlay();
  // Forzar reflow
  overlay.getBoundingClientRect();

  return new Promise((resolve) => {
    if (direccion === 'dark') {
      // De claro a oscuro: barrido de arriba a abajo
      overlay.style.clipPath = 'inset(0 0 0 0)';
    } else {
      // De oscuro a claro: barrido de abajo a arriba (inverso)
      overlay.style.clipPath = 'inset(100% 0 0 0)';
    }

    overlay.addEventListener('transitionend', () => {
      overlay.remove();
      resolve();
    }, { once: true });
  });
}

// Asignar a la API pública
window.otiumMotion.animarWipe = animarWipe;

function registrarToggleTema() {
  // Escuchar cambios de tema vía storage (cambio en otra pestaña)
  window.addEventListener('storage', (e) => {
    if (e.key === 'otium-tema' && e.newValue !== e.oldValue) {
      animarWipe(e.newValue).catch(() => {});
    }
  });
}

// ============================================================================
// 7. DELETE COLLAPSE — Animación de colapso al eliminar item (Glosario)
// ============================================================================

async function animarDeleteCollapse(param) {
  if (estado.prefiereReducido) return Promise.resolve();
  if (!param) return Promise.resolve();

  // param puede ser un ElementReference (objeto) o un ID numérico
  let item;
  if (typeof param === 'number' || typeof param === 'string') {
    // Buscar por data-palabra-id
    item = document.querySelector(`[data-palabra-id="${param}"]`);
  } else {
    // Es un ElementReference, usar closest
    item = param.closest ? param.closest('li') : param;
  }
  if (!item) return Promise.resolve();

  return new Promise((resolve) => {
    const altura = item.offsetHeight;
    const estilosOriginales = {
      transition: item.style.transition,
      overflow: item.style.overflow,
      height: item.style.height,
      opacity: item.style.opacity,
      transform: item.style.transform,
      marginTop: item.style.marginTop,
      marginBottom: item.style.marginBottom,
      paddingTop: item.style.paddingTop,
      paddingBottom: item.style.paddingBottom,
    };

    item.style.transition = 'height 250ms cubic-bezier(0.22, 1, 0.36, 1), opacity 200ms cubic-bezier(0.22, 1, 0.36, 1), transform 250ms cubic-bezier(0.22, 1, 0.36, 1), margin 250ms cubic-bezier(0.22, 1, 0.36, 1), padding 250ms cubic-bezier(0.22, 1, 0.36, 1)';
    item.style.overflow = 'hidden';
    item.style.height = altura + 'px';

    // Forzar reflow
    item.getBoundingClientRect();

    // Animar colapso
    item.style.height = '0';
    item.style.opacity = '0';
    item.style.transform = 'translateX(20px)';
    item.style.marginTop = '0';
    item.style.marginBottom = '0';
    item.style.paddingTop = '0';
    item.style.paddingBottom = '0';

    item.addEventListener('transitionend', function handler(e) {
      if (e.propertyName === 'height') {
        item.removeEventListener('transitionend', handler);
        // Restaurar estilos para que el DOM quede limpio
        Object.assign(item.style, estilosOriginales);
        resolve();
      }
    });
  });
}

window.otiumMotion.animarDeleteCollapse = animarDeleteCollapse;

// ============================================================================
// CICLO DE VIDA BLAZOR
// ============================================================================

export function init() {
  const mq = window.matchMedia('(prefers-reduced-motion: reduce)');
  estado.prefiereReducido = mq.matches;
  mq.addEventListener('change', (e) => { estado.prefiereReducido = e.matches; });

  if (window.Blazor && window.Blazor.addEventListener) {
    window.Blazor.addEventListener('enhancedload', () => {
      document.querySelectorAll('[data-blur-text]').forEach((el) => initBlurText(el, '[data-blur-word]'));
      document.querySelectorAll('[data-gradual-blur]').forEach(initGradualBlur);
      document.querySelectorAll('[data-dock-magnify]').forEach((el) => {
        const sel = el.dataset.dockMagnify;
        initDockMagnification(el, sel);
      });
    });
  }

  document.querySelectorAll('[data-blur-text]').forEach((el) => initBlurText(el, '[data-blur-word]'));
  document.querySelectorAll('[data-gradual-blur]').forEach(initGradualBlur);
  document.querySelectorAll('[data-dock-magnify]').forEach((el) => {
    const sel = el.dataset.dockMagnify;
    initDockMagnification(el, sel);
  });

  registrarToggleTema();

  return {
    dispose: () => {
      estado.observadoresBlur.forEach((obs) => obs.disconnect());
      estado.observadoresBlur.clear();
      estado.elementosCompartidos.clear();
      estado.dockTargets.clear();
    },
    crossfade: iniciarCrossfade,
    registrarCompartido: registrarElementoCompartido,
    prepararFlip: prepararFlip,
    animarFlip: animarFlip,
    initDock: initDockMagnification,
    initBlurText,
    initGradualBlur,
  };
}

if (typeof window !== 'undefined' && !window.__otiumMotionInited) {
  window.__otiumMotionInited = true;
  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
}