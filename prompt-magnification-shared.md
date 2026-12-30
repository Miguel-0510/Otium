# Animaciones de Otium (como los videos de referencia)

Aplica en este orden, una por una: magnification, shared elements, dark mode wipe, deslizar y colapso al eliminar. Tras cada una, graba un video y espera mi aprobación. Reemplaza las versiones anteriores de estos efectos, incluido cualquier wipe circular.

## 1. MAGNIFICATION: reemplaza el actual, no lo parches

Lo que hace el video:
- El ícono bajo el cursor crece hasta 1.8x, el vecino a ~1.45x y el siguiente a ~1.1x (curva de campana).
- Crecen **hacia arriba**: el borde inferior no se mueve.
- **Los íconos no se desplazan de lado** y la barra no cambia de tamaño.
- Sigue al cursor de forma continua, no por saltos al entrar en cada ícono.
- El más cercano tiene borde y halo de color (en Otium: oro #B8892B).

Pasos:
1. Borra el código de magnification anterior, incluidas sus reglas `:hover { transform }` y `transition: transform` / `transition: all`. Pelean con el JS y son una causa habitual de que se vea mal.
2. Copia el código de abajo en `wwwroot/js/otium-dock.js` sin cambiar la lógica. Llama a `init()` una sola vez.
3. CSS:
```css
[data-dock] { position: relative; display: flex; gap: 24px; overflow: visible; }
[data-dock-item] { position: relative; width: 32px; height: 32px; transform-origin: bottom center; }
[data-dock-item][data-dock-near] { border-color: #B8892B; box-shadow: 0 0 14px rgb(184 137 43 / .45); }
```
La separación debe ser ~0.75 del ancho del ícono para que no se tapen.

4. Dónde: navegación y acciones rápidas como barra de **íconos** (etiqueta en `aria-label` y tooltip). No escales enlaces de texto. En los lomos, que están pegados, usa `data-dock="push" data-dock-max="1.25"`.
5. Ningún contenedor padre puede tener `overflow: hidden` o `auto` que recorte el crecimiento. Deja espacio libre arriba.
6. Con teclado, `:focus-visible` puede usar `scale: 1.3`.

```js
// Magnification tipo dock. HTML: <nav data-dock><a data-dock-item>…</a></nav>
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
      const target = 1 + (max - 1) * Math.exp(-(d * d) / (2 * sigma * sigma));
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
      item.style.transform = item._s === 1 && !x ? '' : `translateX(${x.toFixed(2)}px) scale(${item._s.toFixed(3)})`;
    });
    if (resting && dock !== active) docks.delete(dock);
  }
  frame = moving ? requestAnimationFrame(tick) : 0;
}

export function init() {
  // Delegado en document: sobrevive a los re-render de Blazor. Repetir init no duplica.
  document.addEventListener('pointermove', onMove, { passive: true });
  document.documentElement.addEventListener('pointerleave', onLeave);
}
export function dispose() {
  document.removeEventListener('pointermove', onMove);
  document.documentElement.removeEventListener('pointerleave', onLeave);
  cancelAnimationFrame(frame); frame = 0; active = null; docks.clear();
}
```

## 2. SHARED ELEMENTS

Lo que hace el video (unos 600 ms):
1. Al pulsar, aparece un anillo en el punto del clic y la tarjeta se ilumina (~150 ms).
2. **El mismo título** sale de la tarjeta, viaja hasta la cabecera y crece. No desaparece ni se duplica.
3. A la vez, la lista se desvanece y el detalle aparece. Entran el botón de volver y el bloque principal.
4. Al volver, el recorrido es inverso.

En el video solo viaja el título. En Otium deben viajar **el título y la portada** (en la vista de lomos, el lomo hace de portada).

Implementación en Blazor Server:

```js
// wwwroot/js/otium-shared.js
let finish = null;

const tag = (el, name) => { if (el) el.style.viewTransitionName = name; };

// .NET: await begin(...) -> cambia el estado -> en OnAfterRenderAsync llama a end(...)
export function begin(coverSel, titleSel) {
  if (!document.startViewTransition ||
      matchMedia('(prefers-reduced-motion: reduce)').matches) return;
  const cover = document.querySelector(coverSel);
  const title = document.querySelector(titleSel);
  tag(cover, 'book-cover'); tag(title, 'book-title');
  return new Promise(captured => {
    const t = document.startViewTransition(() => new Promise(resolve => {
      finish = resolve;
      tag(cover, ''); tag(title, '');     // quitar del origen ANTES de capturar el destino
      captured();
      setTimeout(resolve, 1000);          // nunca dejar la pantalla congelada
    }));
    t.finished.finally(() => {
      document.querySelectorAll('[style*="view-transition-name"]')
        .forEach(el => tag(el, ''));
    });
  });
}

export async function end(coverSel, titleSel) {
  if (!finish) return;
  const cover = document.querySelector(coverSel);
  tag(cover, 'book-cover'); tag(document.querySelector(titleSel), 'book-title');
  try { await cover?.querySelector('img')?.decode(); } catch { }
  finish(); finish = null;
}
```

```css
::view-transition-group(book-cover),
::view-transition-group(book-title),
::view-transition-old(root),
::view-transition-new(root) {
  animation-duration: 600ms;
  animation-timing-function: cubic-bezier(.4, 0, .2, 1);
}
.titulo-libro { width: fit-content; }  /* evita que el título se estire */
```

- Usa selectores por id de libro, por ejemplo `[data-portada="12"]`, distintos para origen y destino.
- En .NET: `begin` del origen, cambiar estado, marcar una bandera, `StateHasChanged()`, y en `OnAfterRenderAsync` llamar a `end` del destino una sola vez.
- Al cerrar se hace igual, invirtiendo origen y destino.

## Cómo comprobarlo
Con Playwright, pon el cursor sobre el cuarto ícono y confirma que las escalas son ~1.8 (ese), ~1.45 (vecinos) y ~1.1 (siguientes), y que los centros y el borde inferior no cambian. Graba un video de cada efecto y compáralo conmigo antes de darlo por terminado.

## 3. DARK MODE WIPE: mancha de tinta

Lo que hace el video:
1. Al pulsar el interruptor, la perilla se desliza y el sol se transforma en luna (~150 ms).
2. Desde el botón brota una **mancha de tinta de borde irregular, con gotas sueltas**. No es un círculo.
3. Crece unos 850 ms hasta cubrir la pantalla. Dentro de la mancha ya se ve el tema nuevo, con el texto invertido.
4. Al volver a claro ocurre lo mismo, con la mancha clara.

Cómo se logra: View Transitions deja el tema viejo debajo y el nuevo encima. Al nuevo se le pone como máscara un SVG con forma de mancha, y se anima su tamaño desde 0, centrado en el botón.

Archivo `wwwroot/js/otium-wipe.js`, cargado como script normal en App.razor antes de `tema.js`:

```js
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
      { duration: 850, easing: 'cubic-bezier(.45,0,.35,1)', fill: 'forwards',
        pseudoElement: '::view-transition-new(root)' });
  });
  return t.finished.finally(() => root.classList.remove('theme-wipe'));
};
```

```css
.theme-wipe::view-transition-old(root),
.theme-wipe::view-transition-new(root) { animation: none; mix-blend-mode: normal; }
```

En `wwwroot/tema.js`, sustituye `alternar` (BotonTema.razor ya espera su resultado):

```js
alternar: async function () {
    var actual = document.documentElement.getAttribute('data-theme') || 'light';
    var nuevo = actual === 'dark' ? 'light' : 'dark';
    var r = document.querySelector('.boton-tema').getBoundingClientRect();
    try { localStorage.setItem('otium-tema', nuevo); } catch (e) { }
    await window.otiumWipe(r.left + r.width / 2, r.top + r.height / 2, function () { aplicar(nuevo); });
    return nuevo;
}
```

El botón pasa a ser un interruptor (pista y perilla). La perilla y el ícono sol/luna se animan con CSS según `[data-theme]`, sin esperar a .NET.

## 4. DESLIZAR PARA ACCIONES (solo en Glosario, `Glosario.razor`)

Lo que hace el video:
- La fila sigue al dedo o al ratón hacia la izquierda.
- Por la derecha aparecen dos botones que **se ensanchan a medida que se arrastra**: primero son píldoras delgadas y luego muestran ícono y texto.
- Al soltar pasada la mitad queda abierta, con un pequeño rebote. Si no, se cierra. Solo hay una abierta a la vez.

En Otium los botones son **Editar** (verde) y **Eliminar** (rojo, `--peligro`), que ya existen. No crees "Archivar".

## 5. COLAPSO AL ELIMINAR (solo en Glosario)

Lo que hace el video:
- La fila se tiñe de rojo suave y se encoge un poco.
- Se pliega hacia atrás mientras su altura llega a cero (~340 ms).
- Las filas de abajo suben de forma continua y la tarjeta se acorta. No hay salto.

### Código para 4 y 5

Estructura de cada palabra. `@key` es obligatorio para que Blazor no reutilice el elemento en otra fila:

```razor
<li @key="p.Id" data-swipe data-fila="@p.Id">
  <div class="swipe-acciones">
    <button @onclick="() => Editar(p)">Editar</button>
    <button class="peligro" @onclick="() => Quitar(p)">Eliminar</button>
  </div>
  <div class="swipe-frente">
    <!-- botón que expande la palabra, definición, edición y un ícono de papelera visible -->
  </div>
</li>
```

El ícono de papelera llama a `Quitar(p)` y es la vía para teclado y ratón. Al pulsar Editar, expande la fila y ciérrala.

```css
li[data-swipe] { position: relative; overflow: hidden; }
.swipe-frente { position: relative; background: var(--tarjeta); touch-action: pan-y; }
.swipe-acciones { position: absolute; inset: 0 0 0 auto; width: 0; display: flex; gap: 4px; overflow: hidden; visibility: hidden; }
.swipe-acciones button { flex: 1; min-width: 0; white-space: nowrap; }
```

`wwwroot/js/otium-lista.js`, como script normal:

```js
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
```

```csharp
// inyectar IJSRuntime JS
private async Task Quitar(PalabraGlosarioDTO p)
{
    await JS.InvokeVoidAsync("otiumLista.colapsar", p.Id);
    var ok = false;
    try { ok = await Servicio.EliminarAsync(usuarioId, p.Id); }
    finally { if (!ok) await JS.InvokeVoidAsync("otiumLista.restaurar", p.Id); }
    if (ok) { palabras.Remove(p); expandidas.Remove(p.Id); }
}
```

Evita que un doble clic lance dos eliminaciones. Comprueba deslizar con ratón y con pantalla táctil, y que eliminar solo borre esa palabra.
