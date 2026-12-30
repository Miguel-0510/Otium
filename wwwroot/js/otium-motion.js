// Otium Motion System — Fase 3
// Crossfade, BlurText, Gradual Blur
// Requiere anime.js (ESM) en ./lib/animejs/anime.esm.js

import { animate as anime, Timeline, Timer, createSpring, createTimeline, createTimer, ease, eases, stagger, scrollContainers, utils } from '/lib/animejs/anime.esm.js';

// Exponer API pública INMEDIATAMENTE (antes de cualquier otra lógica)
window.otiumMotion = window.otiumMotion || {};

// ============================================================================
// ESTADO GLOBAL Y UTILIDADES
// ============================================================================

const estado = {
  transicionActiva: false,
  observadoresBlur: new Map(),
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
// 2. BLURTEXT / FOCUS REVEAL — Palabra a palabra con stagger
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
// 3. GRADUAL BLUR — Bordes superior/inferior con backdrop-filter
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
    });
  }

  document.querySelectorAll('[data-blur-text]').forEach((el) => initBlurText(el, '[data-blur-word]'));
  document.querySelectorAll('[data-gradual-blur]').forEach(initGradualBlur);

  return {
    dispose: () => {
      estado.observadoresBlur.forEach((obs) => obs.disconnect());
      estado.observadoresBlur.clear();
    },
    crossfade: iniciarCrossfade,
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