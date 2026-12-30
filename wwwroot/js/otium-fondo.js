(function () {
  if (!matchMedia('(hover: hover) and (pointer: fine)').matches ||
      matchMedia('(prefers-reduced-motion: reduce)').matches) return;
  let tx = innerWidth / 2, ty = innerHeight / 4, x = tx, y = ty, raf = 0;
  function paso() {
    x += (tx - x) * .12; y += (ty - y) * .12;            // la luz va con un poco de inercia
    const capa = document.querySelector('.fondo-vivo');
    if (capa) { capa.style.setProperty('--x', x + 'px'); capa.style.setProperty('--y', y + 'px'); }
    raf = Math.abs(tx - x) + Math.abs(ty - y) > .5 ? requestAnimationFrame(paso) : 0;
  }
  addEventListener('pointermove', e => { tx = e.clientX; ty = e.clientY; raf ||= requestAnimationFrame(paso); }, { passive: true });
})();