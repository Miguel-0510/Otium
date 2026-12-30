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

if (typeof window !== 'undefined') {
  window.otiumShared = { begin, end };
}