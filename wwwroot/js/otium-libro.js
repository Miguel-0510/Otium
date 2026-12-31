// Recuerda desde dónde "salta" el libro (la portada o el lomo elegido).
// Solo escribe tres variables CSS; la animación es CSS puro.
document.addEventListener('click', e => {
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
