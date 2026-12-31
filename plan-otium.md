# Otium: plan único de ajustes visuales

Este documento reemplaza los prompts anteriores de fondo y efectos. Si algo se contradice, manda este.

## Reglas
- Antes de empezar: ejecuta `git log --oneline -8` y `git status`, revisa el código y dime qué de esta
  lista ya está hecho. No rehagas lo que funciona.
- Una fase a la vez. Muestra capturas o video y espera mi aprobación.
- No rompas rutas, Identity, autorización ni datos. La CSP no permite scripts de CDN.
- Respeta prefers-reduced-motion. No quiero blur de entrada ni en los bordes.
- No digas "listo" sin pruebas: build, tests, consola sin errores y capturas en claro y oscuro.
- Haz commit por fase y pregúntame antes del push.

# FASE 1. Comprobar lo básico
- No aparece la barra "Ocurrió un error inesperado" y el botón de tema cambia ida y vuelta.
- La tinta del cambio de tema dura 1050 ms.
- En Glosario funcionan deslizar (Editar y Eliminar) y el colapso al eliminar.

# FASE 2. Barra superior (dock)
Reemplaza `wwwroot/js/otium-dock.js` por este código y cárgalo con `type="module"`. Si hay otra
implementación de la elevación de la sección activa, bórrala para que no se sumen.
```js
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
```
En MainLayout.razor.css: `.menu-principal { gap: 36px; margin-right: 24px; }`; cada enlace de 44x44 px,
sin relleno, `transform-origin: top center`, e ícono de 24 px con `flex: none`.
Resultado: ~1.8 bajo el cursor, sin cajas que choquen; la sección activa queda más grande y 4 px arriba.

# FASE 3. Fondo vivo
Reemplaza los intentos anteriores de textura (texture.css, grano de body::before o similares):
bórralos para que no se acumulen. Usa este código, ya probado en una muestra, sin rebajar valores.

1. En MainLayout.razor, al principio:
```html
<div class="fondo-vivo" aria-hidden="true"><i class="papel"></i><i class="luz"></i><i class="fibra"></i></div>
```
2. wwwroot/css/texture.css (enlazado en App.razor después de los demás CSS):
```css
:root { --mesa:#E6D9BD; --hoja:#FBF5E8; --luz:rgb(255 244 214 / .85); --relieve:.35; --mezcla:multiply; }
[data-theme="dark"] { --mesa:#17140F; --hoja:#201D18; --luz:rgb(212 160 80 / .20); --relieve:.55; --mezcla:multiply; }
html { background: var(--mesa); }
body { background: transparent; }
.fondo-vivo, .fondo-vivo > i { position: fixed; inset: 0; pointer-events: none; }
.fondo-vivo { z-index: -1; background: var(--mesa); isolation: isolate; }
/* papel con relieve real: ruido iluminado de lado */
.fondo-vivo .papel, .fondo-vivo .fibra {
  background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='320' height='320'%3E%3Cfilter id='p' x='0' y='0' width='100%25' height='100%25'%3E%3CfeTurbulence type='fractalNoise' baseFrequency='.045' numOctaves='5' stitchTiles='stitch'/%3E%3CfeDiffuseLighting surfaceScale='2.2' lighting-color='%23fff'%3E%3CfeDistantLight azimuth='45' elevation='55'/%3E%3C/feDiffuseLighting%3E%3C/filter%3E%3Crect width='320' height='320' filter='url(%23p)'/%3E%3C/svg%3E");
  mix-blend-mode: var(--mezcla);
}
.fondo-vivo .papel { opacity: var(--relieve); }
/* luz de lámpara que sigue al cursor */
.fondo-vivo .luz { background: radial-gradient(480px circle at var(--x,50%) var(--y,25%), var(--luz), transparent 70%); }
/* el relieve se marca más donde cae la luz */
.fondo-vivo .fibra { opacity: calc(var(--relieve) * 1.4);
  mask-image: radial-gradient(320px circle at var(--x,50%) var(--y,25%), #000, transparent 75%); }
/* las hojas se levantan sobre la mesa */
.ficha { background: var(--hoja); box-shadow: 0 1px 2px rgb(60 40 10/.18), 0 14px 34px rgb(60 40 10/.16); transition: translate .3s, box-shadow .3s; }
@media (hover: hover) and (prefers-reduced-motion: no-preference) {
  .ficha:hover { translate: 0 -4px; box-shadow: 0 2px 3px rgb(60 40 10/.2), 0 24px 48px rgb(60 40 10/.24); }
}
```
3. wwwroot/js/otium-fondo.js, como script normal:
```js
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
```
Ningún contenedor entre body y las tarjetas (layout, main, página) puede tener fondo opaco.
Si la cabecera o el pie lo tienen, hazlo transparente.


# FASE 4. Espacios vacíos

a) Escala en pantallas grandes (sin usar `zoom` ni `transform` en la página, rompen las animaciones):
```css
html { font-size: clamp(16px, 0.35vw + 11px, 19px); }
:root { --ancho-contenido: clamp(1180px, 72vw, 1560px); }
```
Revisa los tamaños fijos en px (portadas, lomos, iconos) y pásalos a rem para que crezcan.

b) Grabados en los márgenes, solo desde 1600 px de ancho. Los PNG de wwwroot/vacios tienen
fondo transparente, así que se usan como máscara y toman el color del tema:
```css
@media (min-width: 1600px) {
  body::after {
    content: ""; position: fixed; right: 1rem; bottom: 1rem;
    width: calc((100vw - var(--ancho-contenido)) / 2 + 6rem); aspect-ratio: 1216 / 896;
    background: var(--tinta); opacity: .09; pointer-events: none; z-index: -1;
    mask: var(--grabado) center / contain no-repeat;
  }
}
```
Define --grabado según la vista: estante, diario, glosario o amigos. Comprueba que el fondo
de body o del layout no lo tape, y que no quede detrás de ningún texto.

c) En "Mis estantes", que las repisas ocupen todo el ancho disponible y repitan filas
(una repisa por cada tanda de libros), en vez de una sola caja con hueco a la derecha.

# FASE 5. Sol y luna al ritmo de la tinta

Un solo SVG que se transforma. En BotonTema.razor, reemplaza el `<Icono>` condicional por
este SVG (siempre el mismo; no dependas de esOscuro para el dibujo):
```html
<svg class="astro" viewBox="0 0 24 24" aria-hidden="true">
  <mask id="astro-mordida">
    <rect width="24" height="24" fill="#fff" />
    <circle class="astro-sombra" cx="17" cy="7" r="7" fill="#000" />
  </mask>
  <circle class="astro-disco" cx="12" cy="12" r="9" fill="currentColor" mask="url(#astro-mordida)" />
  <g class="astro-rayos" stroke="currentColor" stroke-width="1.8" stroke-linecap="round">
    <path d="M12 2v2.5M12 19.5V22M2 12h2.5M19.5 12H22M4.9 4.9l1.8 1.8M17.3 17.3l1.8 1.8M4.9 19.1l1.8-1.8M17.3 6.7l1.8-1.8" />
  </g>
</svg>
```
En motion.css (global, no en el .razor.css):
```css
.astro { width: 24px; height: 24px; transition: transform 1050ms cubic-bezier(.45,0,.35,1); }
.astro-sombra, .astro-disco, .astro-rayos { transition: transform 1050ms cubic-bezier(.45,0,.35,1), opacity 600ms ease; transform-origin: 12px 12px; }
/* tema claro: luna (la sombra muerde el disco, sin rayos) */
.astro-rayos { opacity: 0; transform: rotate(-90deg) scale(.4); }
/* tema oscuro: sol (la sombra se va, el disco encoge y salen los rayos) */
[data-theme="dark"] .astro { transform: rotate(180deg); }
[data-theme="dark"] .astro-sombra { transform: translate(12px, -12px); }
[data-theme="dark"] .astro-disco { transform: scale(.55); }
[data-theme="dark"] .astro-rayos { opacity: 1; transform: none; }
/* El botón va en su propia capa, por encima de la tinta, y se ve animar en vivo */
.boton-tema { view-transition-name: tema-toggle; }
::view-transition-group(tema-toggle), ::view-transition-new(tema-toggle) { animation: none; }
::view-transition-old(tema-toggle) { display: none; }
@media (prefers-reduced-motion: reduce) { .astro, .astro * { transition: none !important; } }
.boton-tema { transition: color 200ms ease 80ms; }
```
La tinta (otium-wipe.js) debe durar 1050 ms, igual que el icono.

# FASE 6. Magnification en botones y crossfade

La barra superior queda como está. Para el resto, solo CSS, con intensidad menor para que no
se pisen. Usa la propiedad `scale`, que no pelea con `transform`:
```css
@media (hover: hover) and (prefers-reduced-motion: no-preference) {
  :is(button, .boton, .pestana, .boton-cuenta, .estrella):not([data-dock-item], .boton-tema) {
    transition: scale 260ms cubic-bezier(.34, 1.56, .64, 1), color 200ms, background-color 200ms;
  }
  :is(.boton, .boton-cuenta):not(:disabled):hover { scale: 1.06; }
  /* grupos: el elemento crece y sus vecinos un poco menos */
  :is(.pestanas, .estrellas) { gap: .6rem; }
  :is(.pestanas, .estrellas) > :hover { scale: 1.15; }
  :is(.pestanas, .estrellas) > :hover + *,
  :is(.pestanas, .estrellas) > :has(+ :hover) { scale: 1.06; }
  :is(button, .boton):not(:disabled):active { scale: .96; }
}

@media (prefers-reduced-motion: no-preference) {
  .vista-fundido { animation: fundido 320ms ease backwards; }
  @keyframes fundido { from { opacity: 0; transform: translateY(8px); } }
}
```
- Crossfade entre secciones (Estantes, Diario, Glosario, Amigos): en cada `enhancedload`, anima
  `#contenido` con `element.animate([{opacity:0, transform:'translateY(8px)'}, {opacity:1, transform:'none'}],
  {duration:320, easing:'ease'})`. Registra el listener una sola vez y respeta prefers-reduced-motion.
- Crossfade entre pestañas (Leyendo, Leídos, Quiero leer) y entre Lomos y Portadas: envuelve el
  contenido en `<div class="vista-fundido" @key="...">`, con la pestaña y la vista como clave.
- No quiero blur: quita BlurText (deja el texto normal) y Gradual Blur, con su CSS, su JS y sus
  usos. No toques el fondo desenfocado de ningún panel si no forma parte de esos dos efectos.
- Si algún botón está en una fila muy junta, aumenta la separación antes que reducir el efecto.
- No apliques scale a campos de texto ni a enlaces dentro de párrafos.
- Comprueba que las reglas de cada .razor.css no pisen estas.
- Los lomos conservan su efecto actual de salir de la repisa.

# FASE 7. Libro que se abre
CSS 3D y el anime.js local, máximo 800 ms:
1. La portada salta desde la estantería al centro (FLIP). Esta es la transición de elementos
   compartidos de la ficha: no uses además otium-shared.js para lo mismo; si queda sin uso, elimínalo.
2. La tapa gira sobre el lomo y pasan 2 o 3 hojas.
3. Componente `LibroAbierto.razor`: dos páginas en escritorio, una en móvil, con pestañas como
   marcapáginas (Ficha, Reseña, Travesías y Glosario de ese libro, solo datos propios).
4. Al terminar quita las transformaciones 3D para que el texto quede nítido y los campos funcionen.
- Cierra con Escape o clic fuera, con la secuencia inversa más corta. Atrapa y devuelve el foco.
- No pierdas cambios sin guardar. Con movimiento reducido, solo un fundido.
- Primero un prototipo con un libro.
