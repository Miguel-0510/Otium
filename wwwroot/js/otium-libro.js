// Recuerda desde dónde "salta" el libro (la portada o el lomo elegido).
// Solo escribe tres variables CSS; la animación es CSS puro.
// Se ejecuta en fase de captura ANTES de los handlers de Blazor (@onclick).
// SOLO actúa si el clic es DIRECTAMENTE en .tarjeta-libro o .lomo (o sus hijos que NO sean botones interactivos).
// No llama a stopPropagation ni preventDefault: el evento burbujea a Blazor.
document.addEventListener('click', e => {
  // Objetivo del FLIP: solo las tarjetas de portada o lomos que INICIAN la apertura del libro.
  const pulsado = e.target.closest?.('.tarjeta-libro, .lomo');
  if (!pulsado) return; // No es un trigger de libro -> no hacer nada, dejar que el evento siga su curso.

  // Si el clic cae en un elemento interactivo DENTRO de la tarjeta/lomo, no iniciar FLIP.
  // (botones de acción, estrellas, pestanas, inputs, etc. que Blazor maneja con @onclick)
  if (e.target.closest?.('button, a, input, select, textarea, [role="button"], [tabindex]:not([tabindex="-1"])')) {
    return;
  }

  // No iniciar FLIP si ya hay un libro abierto (evita re-entrada accidental).
  if (e.target.closest?.('.libro-velo')) return;

  const r = (pulsado.querySelector('.caratula') ?? pulsado).getBoundingClientRect();
  const alto = Math.min(680, innerHeight - 56);
  const raiz = document.documentElement.style;
  raiz.setProperty('--libro-x', `${r.left + r.width / 2 - innerWidth / 2}px`);
  raiz.setProperty('--libro-y', `${r.top + r.height / 2 - innerHeight / 2}px`);
  raiz.setProperty('--libro-escala', Math.min(1, r.height / alto).toFixed(3));
}, true);
