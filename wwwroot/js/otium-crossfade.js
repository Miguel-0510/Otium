// Crossfade entre secciones (Estantes, Diario, Glosario, Amigos)
// Se ejecuta en cada enhancedload de Blazor
(function () {
  if (matchMedia('(prefers-reduced-motion: reduce)').matches) return;

  let registrado = false;

  function animarCrossfade() {
    const contenido = document.getElementById('contenido');
    if (!contenido) return;

    contenido.animate(
      [
        { opacity: 0, transform: 'translateY(8px)' },
        { opacity: 1, transform: 'translateY(0)' }
      ],
      { duration: 320, easing: 'ease' }
    );
  }

  // Registrar listener una sola vez
  if (window.Blazor && window.Blazor.addEventListener && !registrado) {
    window.Blazor.addEventListener('enhancedload', animarCrossfade);
    registrado = true;
  }

  // También ejecutar al cargar si ya está listo
  if (document.readyState === 'complete' || document.readyState === 'interactive') {
    animarCrossfade();
  } else {
    document.addEventListener('DOMContentLoaded', animarCrossfade, { once: true });
  }
})();