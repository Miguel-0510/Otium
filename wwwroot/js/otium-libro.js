// Recuerda desde dónde "salta" el libro (la portada o el lomo elegido).
// Solo escribe tres variables CSS; la animación es CSS puro.
// Se ejecuta en fase de captura ANTES de los handlers de Blazor (@onclick).
// No llama a stopPropagation ni preventDefault: el evento burbujea a Blazor.
document.addEventListener('click', e => {
  // Si el clic es dentro de un botón interactivo de la ficha o del libro abierto, no tocar el FLIP.
  if (e.target.closest?.('.estrella, .pestana, .boton, .boton-tema, .boton-icono, .boton-instalar, .libro-cerrar, .acciones-rapidas, .libro-opcion, .libro-quitar, .libro-estrella, .libro-campo, .libro-textarea, .libro-aviso, .libro-error, .libro-confirmacion, [data-dock-item]')) {
    return;
  }
  const pulsado = e.target.closest?.('.tarjeta-libro, .lomo')
    ?? document.querySelector('.tarjeta-libro.elegido, .lomo.elegido');
  if (!pulsado || e.target.closest?.('.libro-velo')) return;
  const r = (pulsado.querySelector('.caratula') ?? pulsado).getBoundingClientRect();
  const alto = Math.min(680, innerHeight - 56);
  const raiz = document.documentElement.style;
  raiz.setProperty('--libro-x', `${r.left + r.width / 2 - innerWidth / 2}px`);
  raiz.setProperty('--libro-y', `${r.top + r.height / 2 - innerHeight / 2}px`);
  raiz.setProperty('--libro-escala', Math.min(1, r.height / alto).toFixed(3));
}, true);
