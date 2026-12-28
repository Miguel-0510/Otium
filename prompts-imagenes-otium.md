# Prompts de imagen para Otium (dirección B: Cuaderno de lector)

## Cómo usarlos
- **Recraft (modelo vectorial):** logo, íconos y ornamentos, porque entrega SVG.
- **ChatGPT (generación de imágenes):** ilustraciones de estados vacíos y exploración de ideas de logo. Entrega imagen de mapa de bits, así que hay que vectorizarla (Inkscape: Trayecto > Vectorizar mapa de bits).
- Haz primero el isotipo. Cuando te guste, adjúntalo como referencia en los demás pedidos.
- En ChatGPT, usa una sola conversación para que el estilo sea consistente.
- En Recraft, pega el bloque de estilo y después el pedido en un mismo prompt.

## 0. Bloque de estilo (pégalo antes de cada pedido)

```
Identidad visual de "Otium", una app de diario de lectura. Concepto: el arte de leer sin prisa.
Estética de cuaderno de lector e imprenta antigua: grabado editorial, línea fina y orgánica,
calma, mucho espacio en blanco. Paleta: tinta #26231C, verde #1F5445, oro viejo #B8892B,
terracota #8C3F2B, papel #F3EAD7.
Evitar: degradados, neón, sombras 3D, brillos, fotorrealismo, estilo corporativo genérico,
clip art, texto o letras dentro de la imagen.
```

## 1. Isotipo

```
Diseña 6 propuestas distintas de isotipo para Otium, en una cuadrícula, sin texto.
Explora: (1) una cinta marcapáginas que forma una O; (2) una O como reloj de sol sereno;
(3) una vela cuya llama parece una página; (4) un sillón de lectura reducido a pocas líneas;
(5) una rama de olivo que cierra un círculo; (6) un cuadernillo cosido visto de canto.
No usar un libro abierto genérico. Un solo color (#1F5445) sobre fondo papel #F3EAD7,
formas simples y sólidas que se reconozcan a 32 px.
```

Cuando elijas:

```
Toma la propuesta número [N] y entrégala sola, centrada, simplificada, con grosor uniforme,
un solo color #1F5445, fondo transparente y margen del 12 %.
```

**Guardar como:** `isotipo.svg`.

**Logo con nombre (`logo.svg`):** no lo generes con IA. En Figma, escribe "Otium" en Newsreader junto al isotipo y convierte el texto a trazos. Así las letras salen correctas.

## 2. Íconos de navegación
Para íconos tan pequeños suele quedar más limpio partir de Phosphor o Tabler. Si prefieres generarlos:

```
Set de 10 íconos de interfaz con el mismo estilo, en una cuadrícula de 5 x 2 bien separada:
estantes (lomos sobre una repisa), diario (cuaderno con cinta), glosario (lupa sobre una línea
de texto), amigos (dos siluetas), añadir libro (libro con signo más), registrar páginas (página
doblada con lápiz), pausar (dos barras), reseña (pluma), tema claro (sol), tema oscuro (luna).
Trazo de 1,5 px sobre cuadrícula de 24 x 24, extremos redondeados, sin relleno, un solo color
#26231C, fondo transparente, sin etiquetas.
```

**Guardar como:** `icons/nav-estantes.svg`, `nav-diario.svg`, `nav-glosario.svg`, `nav-amigos.svg`, `nav-anadir.svg`, `nav-paginas.svg`, `nav-pausar.svg`, `nav-resena.svg`, `nav-sol.svg`, `nav-luna.svg`.

## 3. Ornamentos

```
Hoja de ornamentos tipográficos de imprenta antigua, separados entre sí:
un filete horizontal con rombo central, un filete doble fino, un florón vegetal pequeño,
una esquina decorativa y un marco rectangular vertical en proporción 2:3 para la cubierta
de un libro, con el centro completamente vacío.
Línea fina, un solo color #B8892B, fondo transparente, sin texto.
```

**Guardar como:** `ornamentos/filete-rombo.svg`, `filete-doble.svg`, `floron.svg`, `esquina.svg`, `marco-cubierta.svg`.

## 4. Estados vacíos
Antes de cada escena, pega esta base:

```
Ilustración de línea estilo grabado editorial antiguo, con sombreado mínimo de líneas paralelas,
un solo color #26231C, fondo transparente, composición horizontal 4:3, mucho aire,
sin personas con rostro detallado, sin texto.
Escena:
```

| Archivo en `vacios/` | Escena |
|---|---|
| `estante.svg` | Una repisa de madera casi vacía con un solo libro inclinado y una pequeña planta |
| `diario.svg` | Un cuaderno abierto en blanco, una pluma y una taza humeante |
| `glosario.svg` | Una lupa apoyada sobre una hoja suelta, con líneas que imitan escritura ilegible |
| `amigos.svg` | Dos sillones enfrentados con una mesita y dos libros |
| `sin-conexion.svg` | Un farol apagado junto a un libro cerrado |

## 5. Íconos de la app (PWA)
Adjunta tu isotipo final:

```
Usando exactamente el isotipo adjunto, sin redibujarlo, crea un ícono de app cuadrado de
1024 x 1024: fondo sólido #1F5445, isotipo en #F3EAD7 centrado, ocupando el 60 % del ancho,
sin esquinas redondeadas, sin sombras ni texto.
```

Saca de esa imagen `icon-512.png`, `icon-192.png`, `apple-touch-icon.png` (180 px) y `favicon.png`. Comprueba `icon-maskable-512.png` en Maskable.app: el isotipo debe quedar dentro de la zona segura.

## Antes de entregar a opencode
- Los SVG van en `wwwroot/assets/`, y los PNG de la app en `wwwroot/icons/` (el favicon en `wwwroot/`).
- En los SVG de interfaz, cambia los colores fijos por `currentColor` para que funcionen en modo oscuro. Si la app los carga con `<img>`, pide a opencode que los incruste en línea.
- Quita fondos blancos sobrantes y revisa los íconos a 24 px y el isotipo a 32 px.
- Revisa las condiciones de uso comercial de tu plan en cada herramienta.
