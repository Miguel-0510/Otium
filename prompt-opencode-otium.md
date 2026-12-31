# Rol
Actúa como Senior Frontend Engineer y Director Creativo, experto en diseño editorial digital y Blazor Web App (.NET 10, Interactive Server). Vas a rediseñar **Otium** (diario de lectura, catálogo con Open Library, travesías y glosario con IA) con la dirección **"B · Refinamiento Editorial: Cuaderno de lector"**.

# 0. Antes de escribir código
1. Lee `AGENTS.md`, `ROADMAP.md`, `Components/`, `wwwroot/` y `Program.cs` (cabeceras CSP).
2. Ejecuta `dotnet build Otium.csproj -c Release` y `dotnet test Otium.slnx -c Release`, y anota el estado inicial.
3. Entrégame un plan corto por fase. Trabaja **una fase a la vez** y detente al terminar cada una para que la revise.

# 1. Estado actual (verifícalo)
- `/` y `/estantes`: `Estantes.razor`, pestañas Leyendo / Leídos / Quiero leer, vista lomos o portadas (`RepisaLibros`). El detalle del libro es un panel lateral, sin ruta propia.
- Travesías: registros (página inicial, final, resumen, fecha) en `EditorResena.razor`. No hay sesión en curso.
- `/glosario`: página completa. `/amigos` y `/amigos/{AmigoId}`: social.
- No existen: vista Diario, drawer de glosario, estantería de recientes, total de páginas por libro.
- Identity en `Components/Account/` (usa Bootstrap).
- Tema claro/oscuro con `data-theme`, `wwwroot/tema.js` y `localStorage`.

# 2. Restricciones
- No rompas rutas, Identity, autorización por propietario, servicios ni EF Core.
- La interfaz va en español.
- CSP: `script-src 'self' 'unsafe-inline'`. Nada de scripts desde CDN: `anime.js` va copiado en `wwwroot/lib/animejs/`. Google Fonts ya está permitido. No amplíes la CSP sin preguntarme.
- No edites migraciones aplicadas.
- CSS compartido en `wwwroot/css/{tokens,typography,motion,components}.css`, enlazado en `App.razor` con `@Assets[...]`. Lo propio de una página sigue en su `.razor.css`. Elimina las reglas duplicadas entre `app.css` y los estilos de página.
- Prohibido: fondos `#000` o `#09090b`, degradados neón morado/azul, glassmorphism con bordes brillantes, tarjetas idénticas sin carácter, fuentes Inter o Roboto.

# 3. Sistema de diseño

## Color
| Token | Claro | Oscuro |
|---|---|---|
| fondo (papel) | #F3EAD7 | #171512 |
| tarjeta | #FBF5E8 | #201D18 |
| tinta | #26231C | #EDE6D6 |
| tinta suave | #625C4E | #ADA593 |
| verde (acciones) | #1F5445 | #2F6E5B |
| verde hover | #2A6B58 | #285F4F |
| texto sobre verde | #F3EAD7 | #F3EAD7 |
| enlace | #1F5445 | #8CCBB3 |
| oro para texto | #765718 | #D4AF37 |
| oro decorativo (nunca texto en claro) | #B8892B | #CBA135 |
| terracota (acento puntual) | #8C3F2B | #D9917A |
| filete decorativo | #DDCDA6 | #38332A |
| borde de control | #8F7C52 | #817765 |
| tinte | #E4E6D6 | #2A2F27 |
| peligro | #9B2F22 | #E08A7A |

Conserva los nombres de variables existentes (`--crema`, `--esmeralda`, etc.) como alias para no romper estilos. Sustituye los hexadecimales sueltos por tokens, incluidos los azules de `ReconnectModal`. Todo texto normal debe cumplir 4,5:1 y los controles 3:1.

## Tipografía
- **Newsreader**: títulos, citas, definiciones, lomos.
- **Alegreya Sans**: interfaz y formularios.
- Escala: 0.8 / 0.9 / 1 / 1.25 / 1.6 / 2.4 rem. Texto de lectura con `line-height: 1.65` y máximo 68ch.

## Carácter
Página impresa: cabecera sobre papel (ya no franja verde), filetes finos, márgenes amplios, menos cajas, radios pequeños (2 a 6 px), numeración y versalitas como recursos editoriales. Grano de papel SVG con `opacity: 0.025`, fijo y con `pointer-events: none`. Actualiza `theme-color` en `App.razor`, `tema.js` y `manifest.json`.

# 4. Navegación
- **Cabecera:** logo, "Mis estantes", "Diario", "Glosario", "Amigos", tema, instalar y menú de usuario. Enlace activo marcado con un subrayado que se desliza.
- **Móvil (<700 px):** barra inferior con las 4 secciones, íconos con etiqueta y zonas táctiles de 44 px como mínimo.
- **Acciones rápidas de lectura:** registrar páginas, buscar palabra, escribir reseña.
- Conserva el pie (Privacidad, Términos, Soporte), el banner de bienvenida, la pantalla de reconexión y la de error, restilizados.
- Teclado completo, foco visible y `aria-current` en la sección activa.

# 5. Movimiento (obligatorio)
Crea `wwwroot/js/otium-motion.js` (módulo ES) que importe la versión ESM local de `anime.js`. Comprueba la API en la versión que instales (v4 cambió respecto a v3).

**Ciclo de vida**
- La navegación mejorada se escucha con `Blazor.addEventListener('enhancedload', ...)`, no con un evento DOM.
- `init()` debe ser idempotente; `dispose()` cancela animaciones, listeners y observers. Los componentes que usen interop implementan `IAsyncDisposable` y toleran `JSDisconnectedException`.
- Nada de interop durante el prerender.
- Anima solo `transform`, `opacity` y `filter`.
- Con `prefers-reduced-motion: reduce` no hay desplazamientos, escalados ni blur.
- Si no hay soporte de View Transitions, la app funciona igual sin ellas.

**5.1 Crossfade** entre Biblioteca, Diario, Glosario y Travesías: opacidad y 8 px de desplazamiento, 220 a 300 ms. Prueba tanto la navegación mejorada como los cambios de pestaña interactivos.

**5.2 Elementos compartidos:** la portada (o lomo) y el título pasan de forma continua al detalle o a la travesía activa, con `view-transition-name` asignado **solo al libro seleccionado** (debe ser único). En Blazor Server el cambio de DOM llega del servidor, así que:
1. JS llama a `document.startViewTransition` y avisa a .NET cuando ya capturó el estado anterior.
2. .NET cambia el estado y renderiza.
3. En `OnAfterRenderAsync`, .NET avisa a JS para resolver la transición.
4. Pon un tiempo límite para que nunca quede congelada.

Alternativa sin soporte: FLIP con `anime.js`. Haz primero un prototipo de esto y enséñamelo.

**5.3 Magnificación** tipo dock editorial en la estantería de recientes, la barra de navegación y las acciones rápidas: escala máxima 1.18, vecinos con caída suave, curva de resorte. Solo con `(hover: hover) and (pointer: fine)`; con teclado, el elemento enfocado escala igual. Sin saltos de layout.

**5.4 BlurText / Focus Reveal** en títulos principales y definiciones del glosario: componente `BlurText.razor` que genera un `span` por palabra con `--i`, animado con CSS de `blur(8px)` y `opacity: 0` a nítido, stagger de 40 ms y total máximo de 900 ms. No dividas con JS el DOM que controla Blazor. Incluye el texto completo para lectores de pantalla y oculta los fragmentos con `aria-hidden`.

**5.5 Gradual Blur** en los bordes superior e inferior de los contenedores con scroll (biblioteca, diario, resultados de búsqueda): capas con `backdrop-filter` y máscara degradada, `pointer-events: none`, visibles solo si queda contenido en esa dirección.

# 6. Producto
- **Estantería:** tarjetas limpias. Sin portada de Open Library (o si la imagen falla), genera una cubierta tipográfica: título en serif, autor, filete ornamental y un color elegido de forma **estable** por título entre verde, terracota, oro viejo, tinta y oliva, con contraste 4,5:1.
- **Glosario IA:** drawer lateral (hoja inferior en móvil) abierto desde un libro, con fondo ligeramente desenfocado y texto de aparición progresiva. Cierra con Escape, atrapa el foco y lo devuelve al cerrar. `/glosario` se mantiene. Usa `IGlosarioService`; no cambies el proveedor de IA.
- **Travesía activa:** vista sin distracciones, portada, título, anillo de progreso SVG con `stroke` animado por `anime.js`, registrar páginas y pausar.
- **Diario:** línea de tiempo de travesías por fecha, con estado vacío cuidado.
- **Estados:** carga, vacío, error y deshabilitado en cada vista.

# 7. Fases
1. Tokens, tipografía, componentes base, cabecera, navegación y tema oscuro.
2. Estantería, cubiertas tipográficas, detalle, glosario, amigos y pantallas de cuenta.
3. Movimiento completo (empezando por el prototipo de elementos compartidos).
4. **Requiere backend; pídeme confirmación antes:** total de páginas y fecha de actividad en `Libro`; consulta de travesías del usuario para el Diario; travesía activa con pausa. Migraciones nuevas para SQLite (`Data/Migrations`) y PostgreSQL (`Otium.Data.Migrations.PostgreSql`), DTOs, validación, exportación de datos y pruebas.

# 8. Assets
Van en `wwwroot/assets/`. Si alguno falta, usa un SVG provisional y sigue: `logo.svg`, `isotipo.svg`, `icons/nav-*.svg`, `ornamentos/*.svg`, `vacios/*.svg`. Los SVG de interfaz usan `currentColor`. Los íconos PWA reemplazan los de `wwwroot/icons/` y `favicon.png`.

# 9. Criterios de aceptación (por fase)
- Compila sin errores nuevos y las pruebas pasan.
- Revisado en claro y oscuro, a 360, 768 y 1280 px.
- Navegación por teclado y movimiento reducido comprobados.
- Sin errores de consola ni violaciones de CSP.
- Tras navegar 20 veces no se acumulan listeners ni observers.
- Resume qué cambiaste, qué no pudiste verificar y qué queda pendiente.
