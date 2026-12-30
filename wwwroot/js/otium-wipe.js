// Mancha de tinta que nace en (x, y) y descubre el nuevo tema
function mancha() {
  const n = 28, pts = [];
  for (let i = 0; i < n; i++) {
    const a = i / n * Math.PI * 2, r = i % 2 ? 27 + Math.random() * 3 : 31 + Math.random() * 5;
    pts.push([50 + r * Math.cos(a), 50 + r * Math.sin(a)]);
  }
  const mid = (p, q) => `${((p[0] + q[0]) / 2).toFixed(1)} ${((p[1] + q[1]) / 2).toFixed(1)}`;
  let d = `M${mid(pts[n - 1], pts[0])}`;
  pts.forEach((p, i) => d += `Q${p[0].toFixed(1)} ${p[1].toFixed(1)} ${mid(p, pts[(i + 1) % n])}`);
  let gotas = '';
  for (let i = 0; i < 9; i++) {            // gotas sueltas alrededor
    const a = Math.random() * Math.PI * 2, r = 36 + Math.random() * 10;
    gotas += `<circle cx="${(50 + r * Math.cos(a)).toFixed(1)}" cy="${(50 + r * Math.sin(a)).toFixed(1)}" r="${(1 + Math.random() * 2.5).toFixed(1)}"/>`;
  }
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100"><path d="${d}Z"/>${gotas}</svg>`;
  return `url("data:image/svg+xml,${encodeURIComponent(svg)}")`;
}

window.otiumWipe = function (x, y, aplicarTema) {
  if (!document.startViewTransition || matchMedia('(prefers-reduced-motion: reduce)').matches) {
    aplicarTema(); return Promise.resolve();
  }
  const root = document.documentElement;
  root.classList.add('theme-wipe');
  const t = document.startViewTransition(aplicarTema);
  t.ready.then(() => {
    const lejos = Math.hypot(Math.max(x, innerWidth - x), Math.max(y, innerHeight - y));
    const fin = lejos / 0.27 * 1.05;       // 0.27 = radio sólido mínimo de la mancha
    const imagen = mancha();
    root.animate(
      [0, 0.12, 0.45, 1].map((k, i) => ({
        offset: [0, 0.2, 0.6, 1][i],
        maskImage: imagen, maskRepeat: 'no-repeat',
        maskSize: `${fin * k}px ${fin * k}px`,
        maskPosition: `${x - fin * k / 2}px ${y - fin * k / 2}px`
      })),
      { duration: 1050, easing: 'cubic-bezier(.45,0,.35,1)', fill: 'forwards',
        pseudoElement: '::view-transition-new(root)' });
  });
  return t.finished.finally(() => root.classList.remove('theme-wipe'));
};