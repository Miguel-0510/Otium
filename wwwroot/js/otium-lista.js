// Deslizar para acciones (7) y colapso al eliminar (10). Delegado: sobrevive a Blazor.
let drag = null, bloquearClic = false;
const ANCHO = 160;
const poner = (fila, x, animado) => {
  const f = fila.querySelector('.swipe-frente'), a = fila.querySelector('.swipe-acciones');
  const tr = animado ? '.32s cubic-bezier(.2,.9,.3,1.15)' : '';
  f.style.transition = tr && `transform ${tr}`;
  a.style.transition = tr && `width ${tr}, visibility .32s`;
  f.style.transform = x ? `translateX(${x}px)` : '';
  a.style.width = `${-x}px`;
  a.style.visibility = x ? 'visible' : 'hidden';
  fila.dataset.x = x;
};
const cerrarOtras = fila => document.querySelectorAll('[data-swipe]').forEach(o => {
  if (o !== fila && Number(o.dataset.x)) poner(o, 0, true);
});

document.addEventListener('pointerdown', e => {
  bloquearClic = false;
  const frente = e.target.closest('.swipe-frente');
  if (!frente || e.button !== 0) return;
  const fila = frente.closest('[data-swipe]');
  drag = { fila, x0: e.clientX, y0: e.clientY, base: Number(fila.dataset.x || 0), activo: false };
});
document.addEventListener('pointermove', e => {
  if (!drag) return;
  const dx = e.clientX - drag.x0, dy = e.clientY - drag.y0;
  if (!drag.activo) {
    if (Math.abs(dy) > 8 && Math.abs(dy) > Math.abs(dx)) { drag = null; return; }  // es scroll
    if (Math.abs(dx) < 8) return;
    drag.activo = true; cerrarOtras(drag.fila);
  }
  let x = Math.min(0, drag.base + dx);
  if (x < -ANCHO) x = -ANCHO + (x + ANCHO) * 0.25;   // resistencia elástica
  poner(drag.fila, x, false);
});
const soltar = () => {
  if (!drag) return;
  if (drag.activo) {
    poner(drag.fila, Number(drag.fila.dataset.x) < -ANCHO / 2 ? -ANCHO : 0, true);
    bloquearClic = true;
  }
  drag = null;
};
document.addEventListener('pointerup', soltar);
document.addEventListener('pointercancel', soltar);
document.addEventListener('click', e => {       // un arrastre no debe expandir la fila
  if (bloquearClic && e.target.closest('.swipe-frente')) { e.stopPropagation(); e.preventDefault(); }
  bloquearClic = false;
}, true);
document.addEventListener('keydown', e => { if (e.key === 'Escape') cerrarOtras(null); });

window.otiumLista = {
  async colapsar(id) {
    const fila = document.querySelector(`[data-fila="${id}"]`);
    if (!fila || matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    fila.style.overflow = 'hidden';
    fila.style.transformOrigin = 'top center';
    await fila.animate([{ background: 'transparent', transform: 'none' },
      { background: 'rgb(155 47 34 / .14)', transform: 'scale(.97)' }],
      { duration: 160, fill: 'forwards' }).finished;
    await fila.animate([
      { height: `${fila.offsetHeight}px`, opacity: 1, transform: 'perspective(600px) rotateX(0) scale(.97)' },
      { height: '0px', minHeight: 0, paddingBlock: 0, marginBlock: 0, borderWidth: 0, opacity: 0,
        transform: 'perspective(600px) rotateX(-65deg) scale(.97)' }],
      { duration: 340, easing: 'cubic-bezier(.4,0,.2,1)', fill: 'forwards' }).finished;
  },
  restaurar(id) {
    const fila = document.querySelector(`[data-fila="${id}"]`);
    if (!fila) return;
    fila.getAnimations().forEach(a => a.cancel());
    fila.style.overflow = '';
    poner(fila, 0, false);
  }
};