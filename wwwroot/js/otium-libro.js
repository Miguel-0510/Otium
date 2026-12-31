// otium-libro.js — Animación 3D de apertura/cierre de libro (Fase 7)
// Usa anime.js local (ESM). Máximo 800 ms. Respeta prefers-reduced-motion.
import anime from '../lib/animejs/anime.esm.js';

let estado = 'cerrado'; // 'cerrado' | 'abriendo' | 'abierto' | 'cerrando'
let libroEl = null;
let portadaEl = null;
let lomoEl = null;
let paginasEl = null;
let tapasEl = null;
let focoPrevio = null;
let onCerradoCallback = null;

const REDUCED = () => matchMedia('(prefers-reduced-motion: reduce)').matches;

export function inicializar(contenedorId, callbackCerrado) {
  if (REDUCED()) return;
  libroEl = document.getElementById(contenedorId);
  if (!libroEl) return;
  portadaEl = libroEl.querySelector('.libro-portada');
  lomoEl = libroEl.querySelector('.libro-lomo');
  paginasEl = libroEl.querySelector('.libro-paginas');
  tapasEl = libroEl.querySelector('.libro-tapas');
  onCerradoCallback = callbackCerrado;

  // Click fuera para cerrar
  libroEl.addEventListener('click', (e) => {
    if (e.target === libroEl || e.target.closest('.libro-fondo')) {
      cerrar();
    }
  });

  // Escape para cerrar
  document.addEventListener('keydown', onKeydown);
}

function onKeydown(e) {
  if (e.key === 'Escape' && estado === 'abierto') {
    cerrar();
  }
}

export function abrir(datosPortada) {
  if (REDUCED()) {
    estado = 'abierto';
    libroEl?.classList.add('abierto');
    focoPrevio = document.activeElement;
    const primerFoco = libroEl?.querySelector('[autofocus], button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])');
    primerFoco?.focus();
    return Promise.resolve();
  }

  if (!libroEl || estado !== 'cerrado') return Promise.resolve();

  estado = 'abriendo';
  libroEl.classList.add('animando');
  libroEl.hidden = false;

  // FLIP: obtener posición inicial de la portada en la estantería
  const portadaOrigen = document.querySelector(`[data-portada="${datosPortada.id}"]`);
  if (!portadaOrigen) {
    // Fallback: animación desde el centro
    return animarAperturaDirecta(datosPortada);
  }

  const rectOrigen = portadaOrigen.getBoundingClientRect();
  const rectDestino = libroEl.getBoundingClientRect();

  // Configurar estado inicial para FLIP
  portadaEl.style.transformOrigin = 'left center';
  portadaEl.style.transform = `translate(${rectOrigen.left - rectDestino.left}px, ${rectOrigen.top - rectDestino.top}px) scale(${rectOrigen.width / rectDestino.width})`;
  portadaEl.style.opacity = '1';

  // Forzar reflow
  portadaEl.getBoundingClientRect();

  // Animación FLIP + apertura 3D
  return anime.timeline({ duration: 800, easing: 'cubicBezier(.45,0,.35,1)' })
    .add({
      targets: portadaEl,
      translateX: 0,
      translateY: 0,
      scale: 1,
      duration: 500,
      easing: 'cubicBezier(.45,0,.35,1)'
    })
    .add({
      targets: portadaEl,
      rotateY: [-90, 0],
      duration: 300,
      easing: 'cubicBezier(.45,0,.35,1)'
    }, '-=200')
    .add({
      targets: lomoEl,
      rotateY: [90, 0],
      duration: 300,
      easing: 'cubicBezier(.45,0,.35,1)'
    }, '-=200')
    .add({
      targets: paginasEl.querySelectorAll('.libro-pagina'),
      rotateY: [90, 0],
      opacity: [0, 1],
      delay: anime.stagger(50, { start: 100 }),
      duration: 250,
      easing: 'cubicBezier(.45,0,.35,1)'
    }, '-=250')
    .add({
      targets: tapasEl,
      opacity: 1,
      duration: 100
    }, '-=150')
    .finished.then(() => {
      estado = 'abierto';
      libroEl.classList.remove('animando');
      libroEl.classList.add('abierto');
      // Quitar transform 3D para nitidez
      limpiarTransforms3D();
      // Foco
      focoPrevio = document.activeElement;
      const primerFoco = libroEl.querySelector('[autofocus], button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])');
      primerFoco?.focus();
    });
}

function animarAperturaDirecta(datosPortada) {
  // Animación simple desde el centro si no hay elemento origen
  libroEl.hidden = false;
  libroEl.classList.add('animando');
  return anime.timeline({ duration: 600, easing: 'cubicBezier(.45,0,.35,1)' })
    .add({
      targets: portadaEl,
      rotateY: [-90, 0],
      opacity: [0, 1],
      duration: 400
    })
    .add({
      targets: lomoEl,
      rotateY: [90, 0],
      opacity: [0, 1],
      duration: 400
    }, '-=300')
    .add({
      targets: paginasEl.querySelectorAll('.libro-pagina'),
      rotateY: [90, 0],
      opacity: [0, 1],
      delay: anime.stagger(50),
      duration: 250
    }, '-=300')
    .add({
      targets: tapasEl,
      opacity: [0, 1],
      duration: 100
    }, '-=200')
    .finished.then(() => {
      estado = 'abierto';
      libroEl.classList.remove('animando');
      libroEl.classList.add('abierto');
      limpiarTransforms3D();
      focoPrevio = document.activeElement;
      const primerFoco = libroEl.querySelector('[autofocus], button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])');
      primerFoco?.focus();
    });
}

function limpiarTransforms3D() {
  // Quitar transformaciones 3D persistentes para que el texto quede nítido
  [portadaEl, lomoEl, paginasEl, tapasEl].forEach(el => {
    if (el) {
      el.style.transform = '';
      el.style.transformOrigin = '';
      el.style.willChange = '';
    }
  });
  paginasEl?.querySelectorAll('.libro-pagina').forEach(p => {
    p.style.transform = '';
    p.style.transformOrigin = '';
    p.style.willChange = '';
  });
}

export function cerrar() {
  if (REDUCED()) {
    estado = 'cerrado';
    libroEl?.classList.remove('abierto');
    libroEl?.classList.add('animando');
    setTimeout(() => {
      libroEl?.classList.remove('animando');
      libroEl.hidden = true;
      focoPrevio?.focus();
      onCerradoCallback?.();
    }, 200);
    return Promise.resolve();
  }

  if (!libroEl || estado !== 'abierto') return Promise.resolve();

  estado = 'cerrando';
  libroEl.classList.add('animando');
  libroEl.classList.remove('abierto');

  // Secuencia inversa más rápida
  return anime.timeline({ duration: 500, easing: 'cubicBezier(.45,0,.35,1)' })
    .add({
      targets: tapasEl,
      opacity: 0,
      duration: 100
    })
    .add({
      targets: paginasEl.querySelectorAll('.libro-pagina'),
      rotateY: [0, 90],
      opacity: [1, 0],
      delay: anime.stagger(30, { fromLast: true }),
      duration: 200
    }, '-=50')
    .add({
      targets: lomoEl,
      rotateY: [0, 90],
      opacity: [1, 0],
      duration: 200
    }, '-=100')
    .add({
      targets: portadaEl,
      rotateY: [0, -90],
      opacity: [1, 0],
      duration: 250
    }, '-=150')
    .finished.then(() => {
      estado = 'cerrado';
      libroEl.classList.remove('animando');
      libroEl.hidden = true;
      // Restaurar foco
      focoPrevio?.focus();
      onCerradoCallback?.();
    });
}

export function limpiar() {
  document.removeEventListener('keydown', onKeydown);
  estado = 'cerrado';
  libroEl = portadaEl = lomoEl = paginasEl = tapasEl = null;
  focoPrevio = null;
  onCerradoCallback = null;
}

if (typeof window !== 'undefined') {
  window.otiumLibro = { inicializar, abrir, cerrar, limpiar };
}