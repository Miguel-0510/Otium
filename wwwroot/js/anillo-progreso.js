// AnilloProgreso - animación SVG con anime.js
import { animate as anime } from '../lib/animejs/anime.esm.js';

export function animar(circunferencia, progreso) {
    // progreso es 0 a 1
    const desplazamientoFinal = circunferencia * (1 - progreso);
    const circulo = document.querySelector('.anillo-progreso-circulo');
    if (!circulo) return;

    // Cancelar animación anterior
    anime.remove(circulo);

    anime({
        targets: circulo,
        strokeDashoffset: [circunferencia, desplazamientoFinal],
        duration: 800,
        easing: 'cubicBezier(0.22, 1, 0.36, 1)',
    });
}