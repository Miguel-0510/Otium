// Luz sobre la línea de la cabecera: descansa en la sección activa y sigue al cursor/foco.
const SEL = '.menu-principal [data-dock-item]';
let apuntado = null;

function colocar() {
  const luz = document.querySelector('.nav-luz');
  if (!luz) return;
  const item = apuntado?.isConnected ? apuntado : document.querySelector(SEL + '.activo');
  if (!item || !item.offsetWidth) {
    if (luz.classList.contains('visible')) luz.classList.remove('visible');
    return;
  }
  const r = item.getBoundingClientRect();
  const x = r.left + r.width / 2 - luz.parentElement.getBoundingClientRect().left;
  luz.style.setProperty('--x', `${x}px`);
  if (!luz.classList.contains('visible')) {
    void luz.offsetWidth; // fija la posición antes de aparecer (no entra deslizándose desde la izquierda)
    luz.classList.add('visible');
  }
}

function apuntar(objetivo) {
  const item = objetivo?.closest?.(SEL) ?? null;
  if (item === apuntado) return;
  apuntado = item;
  colocar();
}

document.addEventListener('pointerover', e => apuntar(e.target));
document.documentElement.addEventListener('pointerleave', () => apuntar(null));
document.addEventListener('focusin', e => apuntar(e.target));
document.addEventListener('focusout', e => apuntar(e.relatedTarget));
addEventListener('resize', colocar);
new MutationObserver(colocar).observe(document.body, { subtree: true, childList: true, attributes: true, attributeFilter: ['class'] });
document.fonts.ready.then(colocar);
colocar();