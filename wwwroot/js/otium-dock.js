// Magnification tipo dock. HTML: <nav data-dock><a data-dock-item>...</a></nav>
const MAX = 1.8;
const fine = matchMedia('(hover: hover) and (pointer: fine)');
const reduced = matchMedia('(prefers-reduced-motion: reduce)');
const docks = new Set();
let pointerX = null, active = null, frame = 0, last = 0;

function onMove(e) {
  if (!fine.matches || reduced.matches) return;
  const dock = e.target.closest?.('[data-dock]') ?? null;
  if (dock) docks.add(dock);
  active = dock;
  pointerX = e.clientX;
  wake();
}
function onLeave() { active = null; wake(); }
function wake() { if (!frame) { last = performance.now(); frame = requestAnimationFrame(tick); } }

function tick(now) {
  const k = 1 - Math.exp(-Math.max(0, now - last) / 60);
  last = now;
  let moving = false;
  for (const dock of docks) {
    if (!dock.isConnected) { docks.delete(dock); continue; }
    const items = [...dock.querySelectorAll('[data-dock-item]')];
    // Centros EN REPOSO: offsetLeft/offsetWidth ignoran los transform
    const origin = dock.getBoundingClientRect().left + dock.clientLeft - dock.scrollLeft;
    const centers = items.map(i => origin + i.offsetLeft + i.offsetWidth / 2);
    const step = items.length > 1 ? Math.abs(centers[1] - centers[0]) : 55;
    const sigma = step * 0.9;
    let nearest = -1, best = step;
    if (dock === active) centers.forEach((c, n) => {
      const d = Math.abs(pointerX - c);
      if (d < best) { best = d; nearest = n; }
    });
    let resting = true;
    items.forEach((item, n) => {
      const d = dock === active ? pointerX - centers[n] : Infinity;
      const max = Number(dock.dataset.dockMax) || MAX;
      let target = 1 + (max - 1) * Math.exp(-(d * d) / (2 * sigma * sigma));
      if (item.classList.contains('activo')) target = Math.max(target, 1 + (max - 1) * 0.45);
      const current = item._s ?? 1;
      let s = current + (target - current) * k;
      if (Math.abs(target - s) < 0.002) s = target; else moving = true;
      item._s = s;
      if (s !== 1) resting = false;
      item.style.zIndex = s === 1 ? '' : Math.round(s * 100);
      item.toggleAttribute('data-dock-near', n === nearest);
    });
    // data-dock="push" (lomos pegados): los vecinos se apartan para no taparse
    const extra = items.map(i => dock.dataset.dock === 'push' ? i.offsetWidth * (i._s - 1) : 0);
    const total = extra.reduce((a, b) => a + b, 0);
    let before = 0;
    items.forEach((item, n) => {
      const x = before + extra[n] / 2 - total / 2;
      before += extra[n];
      if (dock.dataset.dock === 'icono') { // solo crece el icono: el botón y el subtítulo no se mueven
        const icono = item.querySelector('.icono');
        if (icono) icono.style.transform = item._s === 1 ? '' : `scale(${item._s.toFixed(3)})`;
        return;
      }
      const y = item.classList.contains('activo') ? -4 : 0;
      item.style.transform = item._s === 1 && !x && !y ? ''
        : `translate(${x.toFixed(2)}px, ${y}px) scale(${item._s.toFixed(3)})`;
    });
    if (resting && dock !== active) docks.delete(dock);
  }
  frame = moving ? requestAnimationFrame(tick) : 0;
}

function fijar() {
  if (reduced.matches) return;
  document.querySelectorAll('[data-dock]').forEach(d => docks.add(d));
  wake();
}
const observador = new MutationObserver(fijar);

export function init() {
  observador.observe(document.body, { subtree: true, childList: true, attributes: true, attributeFilter: ['class'] });
  fijar();
  // Delegado en document: sobrevive a los re-render de Blazor. Repetir init no duplica.
  document.addEventListener('pointermove', onMove, { passive: true });
  document.documentElement.addEventListener('pointerleave', onLeave);
}
export function dispose() {
  observador.disconnect();
  document.removeEventListener('pointermove', onMove);
  document.documentElement.removeEventListener('pointerleave', onLeave);
  cancelAnimationFrame(frame); frame = 0; active = null; docks.clear();
}
init();