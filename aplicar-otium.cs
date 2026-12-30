#:property PublishAot=false
// =====================================================================================
// INSTRUCCIONES PARA OPENCODE
// Este archivo es un programa que aplica los cambios de Otium ya preparados y probados.
// No necesitas leer el resto del archivo, ni copiar o reescribir código a mano.
//
// 1. Trabaja desde la carpeta del proyecto (la que contiene Otium.csproj).
// 2. Si hay cambios sin guardar, haz un commit antes (sin incluir secretos).
// 3. No copies este archivo dentro del proyecto: rompería la compilación.
// 4. Ejecuta, con la ruta real de este archivo (la opción --file es necesaria):
//        dotnet run --file "RUTA_DE/aplicar-otium.cs" -- "."
// 5. Si se detiene con un error, muéstralo y no improvises arreglos.
// 6. Ejecuta: dotnet build
//    Corrige solo errores causados por estos cambios.
// 7. No toques servicios, rutas, Identity, EF Core ni la Content-Security-Policy.
// 8. Al terminar, muestra "git status" y pide al usuario que compruebe:
//    - al pasar de un icono a otro, la luz de la barra no salta a la sección activa;
//    - "Abrir libro": sale de la portada, se abre la tapa, pasan las hojas y queda la ficha;
//    - dentro del libro funcionan estante, estrellas, páginas, reseña, palabra y quitar;
//    - se cierra con la X, con Escape y al pulsar fuera;
//    - no queda el rectángulo gris arriba a la izquierda.
//
// Qué cambia: LibroAbierto.razor, Estantes.razor, libro.css, otium-libro.js,
// MainLayout.razor.css (se añade al final) y components.css (se quita un bloque).
// =====================================================================================
using System.Security.Cryptography;
using System.Text;

var raiz = args.Length > 0 ? args[0] : ".";
string Ruta(string r) => Path.Combine(raiz, r);
string Leer(string r) => File.ReadAllText(Ruta(r)).Replace("\r\n", "\n");
void Guardar(string r, string texto)
{
    File.WriteAllText(Ruta(r), texto.Replace("\r\n", "\n").TrimEnd() + "\n", new UTF8Encoding(false));
    Console.WriteLine("  escrito  " + r);
}

if (!File.Exists(Ruta("Otium.csproj")))
{
    Console.Error.WriteLine("No encuentro Otium.csproj. Pasa la carpeta del proyecto como argumento.");
    return 1;
}

// Estantes.razor se reemplaza entero: solo si no ha cambiado desde que se preparó este archivo
var huella = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Leer("Components/Pages/Estantes.razor").Trim())));
if (huella != "8C51DA577342D128697FE09D9336F02F7A04235F678C79A207B17B58B067C328" && huella != "84043CE584B6AA1B48505CA3FAF0EFC426017F0E59DCA5BE4D59EAC93992CC06")
{
    Console.Error.WriteLine("Estantes.razor cambió desde que se preparó este archivo. No se modificó nada.");
    return 1;
}

Guardar("Components/Pages/LibroAbierto.razor", """"""
@using Otium.Models
@using Otium.Models.DTOs

<div class="libro-velo @(cerrando ? "cerrando" : "")" @onkeydown="Tecla">
    <div class="libro-velo-fondo" @onclick="Cerrar"></div>

    <div class="libro-marco">
        <div class="libro" role="dialog" aria-modal="true" aria-label="@Libro.Titulo" tabindex="-1" @ref="raiz">
            <div class="libro-lado izq">
                <div class="libro-hoja">
                    <div class="libro-interior portadilla">
                        <p class="libro-exlibris">Ex libris · Otium</p>
                        <div class="libro-lamina">
                            @if (!string.IsNullOrEmpty(Libro.PortadaUrl))
                            {
                                <img src="@Libro.PortadaUrl" alt="Portada de @Libro.Titulo" />
                            }
                            else
                            {
                                <CubiertaTipografica Titulo="@Libro.Titulo" Autor="@Libro.Autor" Semilla="@Libro.Id" />
                            }
                        </div>
                        <h2 class="libro-titulo">@Libro.Titulo</h2>
                        <p class="libro-autor">@Libro.Autor</p>
                        <p class="libro-adorno" aria-hidden="true">❦</p>
                        @if (!string.IsNullOrWhiteSpace(Libro.Resena))
                        {
                            <blockquote class="libro-nota">@Libro.Resena</blockquote>
                        }
                    </div>
                </div>
            </div>
            <div class="libro-lado der">
                <div class="libro-hoja">
                    <div class="libro-interior">@ChildContent</div>
                </div>
            </div>
            <span class="libro-cinta" aria-hidden="true"></span>
            <button type="button" class="libro-cerrar" @onclick="Cerrar" aria-label="Cerrar libro">✕</button>
        </div>

        @* Maqueta 3D: solo se ve durante la apertura y el cierre. La clave hace que la animación se reinicie al cerrar. *@
        <div class="escena" aria-hidden="true" @key="cerrando">
            <div class="modelo">
                <div class="p3 tablero"></div>
                <div class="p3 canto-der"></div>
                <div class="p3 canto-inf"></div>
                <div class="p3 pagina-fija"></div>

                @for (var h = 0; h < 4; h++)
                {
                    <div class="vuela" style="--h:@h">@Tira(0)</div>
                }

                <div class="tapa">
                    <div class="cara tapa-frente">
                        @if (!string.IsNullOrEmpty(Libro.PortadaUrl))
                        {
                            <img src="@Libro.PortadaUrl" alt="" />
                        }
                        else
                        {
                            <span class="tapa-titulo">@Libro.Titulo</span>
                            <span class="tapa-adorno">❦</span>
                            <span class="tapa-autor">@Libro.Autor</span>
                        }
                    </div>
                    <div class="cara tapa-dorso"></div>
                    <div class="tapa-canto"></div>
                </div>
            </div>
        </div>
    </div>
</div>

@code {
    [Parameter, EditorRequired] public LibroDTO Libro { get; set; } = default!;
    [Parameter] public RenderFragment? ChildContent { get; set; }
    [Parameter] public EventCallback OnCerrar { get; set; }

    private const int Tiras = 8;
    private ElementReference raiz;
    private bool cerrando;

    // Una hoja son 8 tiras encadenadas: al girar, cada una se dobla un poco y la hoja se curva
    private RenderFragment Tira(int i) => @<div class="tira" style="--i:@i">
        @if (i < Tiras - 1)
        {
            @Tira(i + 1)
        }
    </div>;

    protected override async Task OnAfterRenderAsync(bool primeraVez)
    {
        if (primeraVez)
        {
            await raiz.FocusAsync(preventScroll: true);
        }
    }

    private async Task Tecla(KeyboardEventArgs e)
    {
        if (e.Key == "Escape") await Cerrar();
    }

    private async Task Cerrar()
    {
        if (cerrando) return;
        cerrando = true;
        StateHasChanged();
        await Task.Delay(1000);
        await OnCerrar.InvokeAsync();
    }
}
"""""");

Guardar("Components/Pages/Estantes.razor", """"""
@page "/"
@page "/estantes"
@rendermode InteractiveServer
@attribute [Authorize]
@using System.Security.Claims
@using Microsoft.AspNetCore.Authorization
@using Microsoft.AspNetCore.Components.Authorization
@using Otium.Models
@using Otium.Models.DTOs
@using Otium.Services
@inject ILibroService Servicio
@inject IEntradaLecturaService ServicioEntradas
@inject AuthenticationStateProvider ProveedorAuth
@inject NavigationManager Navegacion

<PageTitle>Mis estantes | Otium</PageTitle>

<h1>Mis estantes</h1>

@if (!string.IsNullOrEmpty(errorGeneral))
{
    <p class="error">@errorGeneral</p>
}

<div class="acciones">
    <button class="boton" @onclick="() => mostrarFormulario = !mostrarFormulario">
        @(mostrarFormulario ? "Cerrar" : "Añadir libro")
    </button>
</div>

@if (mostrarFormulario)
{
    <section class="ficha nuevo">
        <h2>Nuevo libro</h2>

        <BuscadorLibros TextoInicial="@textoBusqueda"
                        ResultadoSeleccionado="OnResultadoSeleccionado" />

        <FormularioLibro Titulo="@nuevoTitulo"
                         Autor="@nuevoAutor"
                         Estante="@nuevoEstante"
                         PortadaUrl="@nuevaPortada"
                         IdExterno="@nuevoIdExterno"
                         OnGuardar="OnGuardarLibro"
                         OnCancelar="CerrarFormulario" />
    </section>
}

<div class="disposicion">

    <section>
        <div class="pestanas">
            @foreach (var e in Enum.GetValues<Estante>())
            {
                <button class="pestana @(e == estanteActual ? "activa" : "")"
                        @onclick="() => IrAEstante(e)">
                    @Nombre(e) @libros.Count(l => l.Estante == e)
                </button>
            }
        </div>

        <RepisaLibros Libros="libros"
                      EstanteActual="estanteActual"
                      @bind-Vista="vista"
                      LibroSeleccionado="seleccionado"
                      LibroSeleccionadoChanged="OnLibroSeleccionado" />

        <p class="resumen">@Resumen()</p>
    </section>

    @if (seleccionado is not null)
    {
        <section class="ficha">
            <FichaDetalleLibro Libro="@seleccionado" UsuarioId="@usuarioId" />

            @if (!libroAbierto)
            {
                @ControlesFicha
            }
        </section>
    }

    @if (libroAbierto && seleccionado is not null)
    {
        <LibroAbierto @key="seleccionado.Id" Libro="@seleccionado" OnCerrar="CerrarLibroAbierto">
            @ControlesFicha
        </LibroAbierto>
    }

</div>

<GlosarioDrawer @ref="glosarioDrawer"
                Abierto="@glosarioDrawerAbierto"
                AbiertoChanged="@(v => glosarioDrawerAbierto = v)"
                LibroContextoInicial="@glosarioDrawerLibro" />

@code {
    private string usuarioId = "";
    private List<LibroDTO> libros = new();
    private Estante estanteActual = Estante.Leido;
    private LibroDTO? seleccionado;
    private bool confirmandoQuitar = false;
    private string vista = "lomos";
    private bool libroAbierto = false;

    private bool mostrarFormulario;
    private string textoBusqueda = "";
    private string nuevoTitulo = "";
    private string nuevoAutor = "";
    private Estante nuevoEstante = Estante.QuieroLeer;
    private string nuevaPortada = "";
    private string nuevoIdExterno = "";
    private string errorFormulario = "";
    private string errorGeneral = "";

    private string errorEntrada = "";
    private HashSet<int> entradasExpandidas = new();
    private List<EntradaLectura> entradasLectura = new();
    private EditorResena? editorResena;
private GlosarioDrawer? glosarioDrawer;
private bool glosarioDrawerAbierto;
private string? glosarioDrawerLibro;

    protected override async Task OnInitializedAsync()
    {
        var estado = await ProveedorAuth.GetAuthenticationStateAsync();
        usuarioId = estado.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

        libros = await Servicio.ObtenerDeUsuarioAsync(usuarioId);
        await Elegir(libros.FirstOrDefault(l => l.Estante == estanteActual));
    }

    private async Task Elegir(LibroDTO? libro)
    {
        seleccionado = libro;
        confirmandoQuitar = false;
        entradasExpandidas = new();
        editorResena?.Reiniciar();

        entradasLectura = libro is not null
            ? await ServicioEntradas.ObtenerDeLibroAsync(usuarioId, libro.Id)
            : new();
    }

    private async Task IrAEstante(Estante estante)
    {
        estanteActual = estante;
        await Elegir(libros.FirstOrDefault(l => l.Estante == estante));
    }

    private async Task OnLibroSeleccionado(LibroDTO? libro)
    {
        await Elegir(libro);
    }

    // La ficha se escribe una sola vez: la usan la tarjeta lateral y la página derecha del libro
    private RenderFragment ControlesFicha => @<text>
            @if (seleccionado is LibroDTO libro)
            {
                <h3>Estante</h3>
                <div class="pestanas">
                    @foreach (var e in Enum.GetValues<Estante>())
                    {
                        <button class="pestana pequena @(libro.Estante == e ? "activa" : "")"
                                @onclick="() => CambiarEstante(e)">
                            @Nombre(e)
                        </button>
                    }
                </div>

                <h3>Tu puntuación</h3>
                <div class="estrellas">
                    @for (var i = 1; i <= 5; i++)
                    {
                        var valor = i;
                        <button class="estrella @(valor <= libro.Puntuacion ? "encendida" : "")"
                                aria-label="Puntuar con @valor"
                                @onclick="() => Puntuar(valor)">★</button>
                    }
                </div>
            }

            @if (seleccionado is LibroDTO libroActual)
            {
                <div class="acciones-rapidas" role="group" aria-label="Acciones rápidas de lectura">
                    <button type="button" class="boton secundario sm" @onclick="AbrirTravesia">
                        <Icono Nombre="paginas" />
                        Registrar páginas
                    </button>
                    <button type="button" class="boton secundario sm" @onclick="AbrirResena">
                        <Icono Nombre="resena" />
                        Escribir reseña
                    </button>
                    <button type="button" class="boton secundario sm" @onclick="() => AbrirGlosarioDrawer(libroActual.Titulo)">
                        <Icono Nombre="glosario" />
                        Buscar palabra
                    </button>
                    @if (!libroAbierto)
                    {
                        <button type="button" class="boton primario sm" @onclick="AbrirLibro">
                            <Icono Nombre="libro-abierto" />
                            Abrir libro
                        </button>
                    }
                </div>

                <EditorResena @ref="editorResena"
                              Libro="@seleccionado"
                              UsuarioId="@usuarioId"
                              Entradas="entradasLectura"
                              OnGuardarReseña="OnGuardarReseña"
                              OnAñadirTravesía="OnAñadirTravesía"
                              OnQuitarTravesía="OnQuitarTravesía"
                              PaginaTotalLibro="0" />

                <h3>Quitar</h3>
                @if (!confirmandoQuitar)
                {
                    <button class="boton secundario" @onclick="() => confirmandoQuitar = true">Quitar del diario</button>
                }
                else
                {
                    <p class="error">¿Seguro que quieres quitar este libro? No se puede deshacer.</p>
                    <div class="acciones">
                        <button class="boton peligro" @onclick="OnQuitarLibro">Sí, quitar</button>
                        <button class="boton secundario" @onclick="() => confirmandoQuitar = false">Cancelar</button>
                    </div>
                }
            }
    </text>;

    private void CerrarLibroAbierto()
    {
        libroAbierto = false;
    }

    private async Task AbrirLibro()
    {
        if (seleccionado is not null)
        {
            libroAbierto = true;
        }
    }

    private async Task OnGuardarLibro((string Titulo, string Autor, Estante Estante, string PortadaUrl, string IdExterno) datos)
    {
        var dto = new LibroCrearDTO
        {
            Titulo = datos.Titulo,
            Autor = datos.Autor,
            Estante = datos.Estante,
            PortadaUrl = datos.PortadaUrl,
            IdExterno = datos.IdExterno
        };

        var (exito, mensaje, creado) = await Servicio.AgregarAsync(usuarioId, dto);

        if (!exito || creado is null)
        {
            errorFormulario = mensaje;
            return;
        }

        libros.Add(creado);
        estanteActual = datos.Estante;
        await Elegir(creado);
        CerrarFormulario();
    }

    private void OnResultadoSeleccionado(ResultadoLibro resultado)
    {
        nuevoTitulo = resultado.Titulo;
        nuevoAutor = resultado.Autor;
        nuevaPortada = resultado.PortadaUrl;
        nuevoIdExterno = resultado.IdExterno;
        textoBusqueda = "";
    }

    private void CerrarFormulario()
    {
        mostrarFormulario = false;
        nuevoTitulo = "";
        nuevoAutor = "";
        nuevoEstante = Estante.QuieroLeer;
        nuevaPortada = "";
        nuevoIdExterno = "";
        errorFormulario = "";
    }

    private async Task OnQuitarLibro()
    {
        if (seleccionado is not null && seleccionado.UsuarioId == usuarioId)
        {
            await Servicio.EliminarAsync(usuarioId, seleccionado.Id);

            libros.Remove(seleccionado);
            libroAbierto = false;
            await Elegir(libros.FirstOrDefault(l => l.Estante == estanteActual));
        }
    }

    private void IrAGlosario(string titulo)
    {
        Navegacion.NavigateTo($"/glosario?libro={System.Web.HttpUtility.UrlEncode(titulo)}");
    }

    private void AbrirGlosarioDrawer(string titulo)
    {
        glosarioDrawerLibro = titulo;
        glosarioDrawerAbierto = true;
    }

    private void AbrirTravesia() => editorResena?.IniciarTravesiaActiva();

    private void AbrirResena() => editorResena?.AbrirResena();

    private async Task CambiarEstante(Estante destino)
    {
        if (seleccionado is not null)
        {
            var dto = new LibroActualizarDTO
            {
                Id = seleccionado.Id,
                Titulo = seleccionado.Titulo,
                Autor = seleccionado.Autor,
                Estante = destino,
                Puntuacion = seleccionado.Puntuacion,
                Resena = seleccionado.Resena,
                PortadaUrl = seleccionado.PortadaUrl,
                IdExterno = seleccionado.IdExterno
            };

            var (exito, mensaje) = await Servicio.ActualizarAsync(usuarioId, dto);
            if (!exito)
            {
                errorGeneral = mensaje;
                return;
            }

            seleccionado.Estante = destino;
            estanteActual = destino;

            var idx = libros.FindIndex(l => l.Id == seleccionado.Id);
            if (idx >= 0)
            {
                libros[idx] = seleccionado;
            }
        }
    }

    private async Task Puntuar(int valor)
    {
        if (seleccionado is not null)
        {
            var dto = new LibroActualizarDTO
            {
                Id = seleccionado.Id,
                Titulo = seleccionado.Titulo,
                Autor = seleccionado.Autor,
                Estante = seleccionado.Estante,
                Puntuacion = valor,
                Resena = seleccionado.Resena,
                PortadaUrl = seleccionado.PortadaUrl,
                IdExterno = seleccionado.IdExterno
            };

            var (exito, mensaje) = await Servicio.ActualizarAsync(usuarioId, dto);
            if (!exito)
            {
                errorGeneral = mensaje;
                return;
            }

            seleccionado.Puntuacion = valor;

            var idx = libros.FindIndex(l => l.Id == seleccionado.Id);
            if (idx >= 0)
            {
                libros[idx] = seleccionado;
            }
        }
    }

    private async Task OnGuardarReseña(string reseña)
    {
        if (seleccionado is not null)
        {
            var dto = new LibroActualizarDTO
            {
                Id = seleccionado.Id,
                Titulo = seleccionado.Titulo,
                Autor = seleccionado.Autor,
                Estante = seleccionado.Estante,
                Puntuacion = seleccionado.Puntuacion,
                Resena = reseña,
                PortadaUrl = seleccionado.PortadaUrl,
                IdExterno = seleccionado.IdExterno
            };

            var (exito, mensaje) = await Servicio.ActualizarAsync(usuarioId, dto);
            if (!exito)
            {
                errorGeneral = mensaje;
                return;
            }

            seleccionado.Resena = reseña;

            var idx = libros.FindIndex(l => l.Id == seleccionado.Id);
            if (idx >= 0)
            {
                libros[idx] = seleccionado;
            }
        }
    }

    private async Task OnAñadirTravesía((int? PaginaInicio, int? PaginaFin, string Resumen) datos)
    {
        if (seleccionado is null) return;

        errorEntrada = "";

        var (exito, mensaje, entrada) = await ServicioEntradas.AgregarAsync(
            usuarioId,
            seleccionado.Id,
            datos.PaginaInicio,
            datos.PaginaFin,
            datos.Resumen);

        if (!exito || entrada is null)
        {
            errorEntrada = mensaje;
            return;
        }

        entradasLectura.Add(entrada);
        editorResena?.ActualizarPaginaActual(entrada.PaginaFin ?? 0);
    }

    private async Task OnQuitarTravesía(int entradaId)
    {
        errorEntrada = "";

        if (!await ServicioEntradas.EliminarAsync(usuarioId, entradaId))
        {
            errorEntrada = "No se pudo quitar la travesía.";
            return;
        }

        var entrada = entradasLectura.FirstOrDefault(e => e.Id == entradaId);
        if (entrada is not null)
        {
            entradasLectura.Remove(entrada);
            entradasExpandidas.Remove(entradaId);
        }
    }

    private string Resumen()
    {
        var leidos = libros.Where(l => l.Estante == Estante.Leido).ToList();
        var puntuados = leidos.Where(l => l.Puntuacion > 0).ToList();

        if (puntuados.Count == 0)
            return $"{leidos.Count} leídos";

        var promedio = puntuados.Average(l => l.Puntuacion);
        return $"{leidos.Count} leídos, promedio {promedio:0.0} de 5";
    }

    private static string Nombre(Estante e) => e switch
    {
        Estante.Leyendo => "Leyendo",
        Estante.Leido => "Leídos",
        _ => "Quiero leer"
    };
}
"""""");

Guardar("wwwroot/css/libro.css", """"""
/* ==========================================================================
   LIBRO ABIERTO — cuero, papel envejecido y tinta. Apertura 3D en CSS puro.
   ========================================================================== */
.libro-marco {
    --vel: 1;
    --total: 1.9s;
    position: relative;
    width: min(1040px, 100%);
    height: min(680px, 100%);
}

.libro-velo {
    position: fixed;
    inset: 0;
    z-index: 900; /* por debajo del cajón del glosario */
    display: flex;
    align-items: center;
    justify-content: center;
    padding: 28px;
}

.libro-velo-fondo {
    position: absolute;
    inset: 0;
    background: radial-gradient(ellipse at 50% 45%, rgb(62 40 20 / .82), rgb(14 9 5 / .94));
    animation: velo-entra .35s ease backwards;
}

.libro {
    /* paleta propia: el papel es crema en ambos temas */
    color-scheme: light;
    --tinta: #2E2416;
    --tinta-suave: #6B5A3E;
    --fondo: #EFDFBC;
    --tarjeta: #F4E7C9;
    --enlace: #5A2E1A;
    --enlace-hover: #7A3F22;
    --verde: #6B3420;
    --verde-hover: #84442C;
    --texto-sobre-verde: #F7ECD2;
    --filete: #C9AD76;
    --borde-control: #8A6A3C;
    --tinte: rgb(122 86 40 / .13);
    --oro-texto: #7A5410;
    --peligro: #8C2A1C;

    position: relative;
    display: flex;
    width: 100%;
    height: 100%;
    color: var(--tinta);
    outline: none;
    --d: 1.5s;
    --l: .35s;
    animation: libro-tinta calc(var(--l) * var(--vel)) ease calc(var(--d) * var(--vel)) backwards;
}

/* ---------- Tapas de cuero ---------- */
.libro-lado {
    position: relative;
    flex: 1 1 50%;
    min-width: 0;
    padding: 14px 0;
    background:
        radial-gradient(120% 80% at 30% 20%, rgb(255 220 170 / .12), transparent 60%),
        linear-gradient(135deg, #5A3320, #321A0E 70%);
    box-shadow: 0 30px 60px rgb(0 0 0 / .55);
}

.libro-lado::before { /* pespunte dorado */
    content: "";
    position: absolute;
    inset: 6px;
    border: 1px dashed rgb(217 178 76 / .45);
    pointer-events: none;
}

.libro-lado.izq { padding-left: 14px; border-radius: 12px 0 0 12px; }
.libro-lado.der { padding-right: 14px; border-radius: 0 12px 12px 0; }

/* ---------- Páginas ---------- */
.libro-hoja {
    position: relative;
    z-index: 1;
    height: 100%;
    background-color: #F0E1BF;
    background-image:
        url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='180' height='180'%3E%3Cfilter id='g'%3E%3CfeTurbulence type='fractalNoise' baseFrequency='.8' numOctaves='3' stitchTiles='stitch'/%3E%3CfeColorMatrix values='0 0 0 0 .35 0 0 0 0 .22 0 0 0 0 .08 0 0 0 .16 0'/%3E%3C/filter%3E%3Crect width='180' height='180' filter='url(%23g)'/%3E%3C/svg%3E"),
        radial-gradient(ellipse at center, transparent 55%, rgb(140 98 44 / .28));
}

/* canto de hojas apiladas y sombra del lomo central */
.izq .libro-hoja {
    border-radius: 6px 0 0 6px;
    box-shadow: inset -34px 0 34px -22px rgb(70 42 14 / .55), -2px 1px 0 #E4D0A2, -4px 2px 0 #C9B17E, -6px 3px 0 #E4D0A2;
}

.der .libro-hoja {
    border-radius: 0 6px 6px 0;
    box-shadow: inset 34px 0 34px -22px rgb(70 42 14 / .55), 2px 1px 0 #E4D0A2, 4px 2px 0 #C9B17E, 6px 3px 0 #E4D0A2;
}

.libro-interior {
    height: 100%;
    overflow-y: auto;
    padding: 30px 38px;
    scrollbar-width: thin;
    scrollbar-color: #B89A62 transparent;
}

/* ---------- Página izquierda ---------- */
.portadilla { display: flex; flex-direction: column; align-items: center; text-align: center; }

.libro-exlibris {
    margin: 0 0 18px;
    padding: 4px 18px;
    font-size: .72rem;
    letter-spacing: .22em;
    text-transform: uppercase;
    color: var(--tinta-suave);
    border-block: 3px double var(--filete);
}

.libro-lamina {
    position: relative;
    flex: none;
    width: 172px;
    aspect-ratio: 2 / 3;
    padding: 7px;
    background: #FBF3DF;
    box-shadow: 0 1px 2px rgb(60 35 10 / .35), 0 10px 22px rgb(60 35 10 / .28);
    transform: rotate(-1.6deg);
}

.libro-lamina > * {
    position: absolute;
    top: 7px;
    left: 7px;
    width: calc(100% - 14px) !important;
    height: calc(100% - 14px) !important;
    margin: 0 !important;
    box-sizing: border-box;
    object-fit: cover;
}

.libro .libro-titulo { margin: 20px 0 4px; font-family: var(--serif); font-size: 1.7rem; line-height: 1.15; color: var(--tinta); }
.libro-autor { margin: 0; font-family: var(--serif); font-style: italic; color: var(--tinta-suave); }
.libro-adorno { margin: 12px 0; font-size: 1.3rem; color: var(--oro-texto); }

.libro-nota {
    margin: 0;
    font-family: var(--serif);
    font-style: italic;
    line-height: 1.7;
    overflow-wrap: anywhere;
}

/* ---------- Página derecha: la ficha ---------- */
.libro h3 {
    margin: 0 0 10px;
    padding-bottom: 4px;
    font-family: var(--serif);
    font-size: 1rem;
    font-weight: 600;
    font-variant-caps: small-caps;
    letter-spacing: .08em;
    color: var(--tinta-suave);
    border-bottom: 1px solid var(--filete);
}

.libro h3:not(:first-child) { margin-top: 24px; }
.libro .acciones-rapidas { display: flex; flex-wrap: wrap; gap: 10px; margin: 22px 0; padding: 0; border: 0; }
.libro .acciones-rapidas .boton { flex: 1 1 150px; }

/* botones como sellos estampados */
.libro .boton,
.libro .pestana {
    border-radius: 2px;
    box-shadow: inset 0 0 0 2px var(--tarjeta), inset 0 0 0 3px rgb(90 46 26 / .35);
}

.libro textarea,
.libro input {
    color: var(--tinta);
    background-color: #F8EED6;
    border-color: var(--filete);
}

/* ---------- Cinta marcapáginas ---------- */
.libro-cinta {
    position: absolute;
    z-index: 2;
    top: 8px;
    bottom: -26px;
    left: calc(50% + 6px);
    width: 14px;
    pointer-events: none;
    background: linear-gradient(90deg, #6E2416, #A2442C 45%, #6E2416);
    clip-path: polygon(0 0, 100% 0, 100% 100%, 50% calc(100% - 10px), 0 100%);
}

.libro-cerrar {
    position: absolute;
    z-index: 6;
    top: -16px;
    right: -16px;
    width: 40px;
    height: 40px;
    font-size: 1rem;
    color: #2E1A0C;
    background: radial-gradient(circle at 35% 30%, #F0D488, #B8892B 70%);
    border: 1px solid #6B4A12;
    border-radius: 50%;
    box-shadow: 0 4px 12px rgb(0 0 0 / .4);
    cursor: pointer;
}

/* ---------- Maqueta 3D ---------- */
.escena {
    --d: 1.62s;
    --l: .28s;
    position: absolute;
    z-index: 8;
    inset: 0;
    perspective: 2400px;
    pointer-events: none;
    animation: escena-sale calc(var(--l) * var(--vel)) linear calc(var(--d) * var(--vel)) both;
}

.modelo {
    --d: 0s;
    --l: 1.55s;
    position: absolute;
    inset: 0;
    transform-style: preserve-3d;
    animation: libro-vuela calc(var(--l) * var(--vel)) cubic-bezier(.35, .1, .25, 1) calc(var(--d) * var(--vel)) both;
}

.p3, .vuela, .tapa { position: absolute; left: 50%; }

.tablero {
    top: 0; bottom: 0; width: 50%;
    border-radius: 0 12px 12px 0;
    background: linear-gradient(135deg, #5A3320, #2A150A);
    transform: translateZ(-34px);
    box-shadow: 0 40px 70px rgb(0 0 0 / .5);
}

.pagina-fija, .vuela { top: 14px; bottom: 14px; width: calc(50% - 14px); }

.pagina-fija {
    border-radius: 0 6px 6px 0;
    background: #F0E1BF;
    box-shadow: inset 34px 0 34px -22px rgb(70 42 14 / .55), inset 0 0 60px rgb(140 98 44 / .25);
}

.canto-der {
    top: 14px; bottom: 14px; left: calc(100% - 14px); width: 34px;
    transform-origin: left center;
    transform: rotateY(90deg);
    background: repeating-linear-gradient(90deg, #F3E6C6 0 2px, #C7AE78 2px 3px);
    box-shadow: inset 0 0 14px rgb(90 55 20 / .35);
}

.canto-inf {
    top: calc(100% - 14px); width: calc(50% - 14px); height: 34px;
    transform-origin: center top;
    transform: rotateX(-90deg);
    background: repeating-linear-gradient(#F3E6C6 0 2px, #C7AE78 2px 3px);
}

/* hojas que pasan */
.vuela {
    --d: calc(.78s + var(--h) * .11s);
    --l: .62s;
    transform-style: preserve-3d;
    transform-origin: left center;
    animation: hoja-gira calc(var(--l) * var(--vel)) cubic-bezier(.45, .05, .35, 1) calc(var(--d) * var(--vel)) both;
}

.tira {
    position: absolute;
    top: 0;
    bottom: 0;
    left: 100%;
    width: 100%;
    transform-style: preserve-3d;
    transform-origin: left center;
}

.vuela > .tira { left: 0; width: 12.5%; }

.tira .tira {
    animation: hoja-curva calc(var(--l) * var(--vel)) ease-in-out calc(var(--d) * var(--vel)) both;
}

.tira::before,
.tira::after {
    content: "";
    position: absolute;
    top: 0;
    bottom: 0;
    left: 0;
    width: calc(100% + 1px);
    backface-visibility: hidden;
    background-color: #F0E1BF;
    background-image:
        linear-gradient(90deg, #F0E1BF 0 12%, transparent 12% 88%, #F0E1BF 88%),
        repeating-linear-gradient(transparent 0 23px, rgb(90 60 25 / .2) 23px 24px);
    background-size: 800% 100%, 100% 100%;
    background-position: calc(var(--i) * 100% / 7) 0, 0 44px;
    animation: sombra-frente calc(var(--l) * var(--vel)) ease-in-out calc(var(--d) * var(--vel)) both;
}

.tira::after {
    transform: rotateY(180deg);
    background-position: calc((7 - var(--i)) * 100% / 7) 0, 0 44px;
    animation-name: sombra-dorso;
}

/* tapa dura con grosor */
.tapa {
    --d: .55s;
    --l: .62s;
    top: 0; bottom: 0; width: 50%;
    transform-style: preserve-3d;
    transform-origin: left center;
    animation: tapa-abre calc(var(--l) * var(--vel)) cubic-bezier(.5, .05, .3, 1) calc(var(--d) * var(--vel)) both;
}

.cara {
    position: absolute;
    inset: 0;
    overflow: hidden;
    backface-visibility: hidden;
    border-radius: 0 12px 12px 0;
}

.tapa-frente {
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    gap: 18px;
    padding: 40px;
    text-align: center;
    color: #E8CB82;
    background: linear-gradient(135deg, #6A3D26, #321A0E 75%);
    transform: translateZ(4px);
}

.tapa-frente img { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; }

.tapa-frente::after { /* bisagra, brillo y esquinas gastadas */
    content: "";
    position: absolute;
    inset: 0;
    background:
        linear-gradient(90deg, rgb(0 0 0 / .45) 0, rgb(255 255 255 / .22) 14px, rgb(0 0 0 / .28) 24px, transparent 40px),
        linear-gradient(115deg, transparent 35%, rgb(255 240 210 / .16) 48%, transparent 62%);
    box-shadow: inset 0 0 26px rgb(20 8 0 / .45);
}

.tapa-titulo { font-family: var(--serif); font-size: 2rem; line-height: 1.15; }
.tapa-autor { font-family: var(--serif); font-style: italic; }
.tapa-adorno { font-size: 1.6rem; }

.tapa-dorso {
    border-radius: 12px 0 0 12px;
    background: repeating-radial-gradient(circle at 20% 30%, #8C4A30 0 9px, #7A3E28 9px 18px);
    box-shadow: inset 0 0 0 14px #3D2011;
    transform: rotateY(180deg) translateZ(4px);
}

.tapa-canto {
    position: absolute;
    top: 0; bottom: 0; left: calc(100% - 4px);
    width: 8px;
    background: #2A150A;
    transform: rotateY(90deg);
}

/* ---------- Animaciones ---------- */
@keyframes velo-entra { from { opacity: 0; } }
@keyframes libro-tinta { from { opacity: 0; } }
@keyframes escena-sale { from { opacity: 1; visibility: visible; } to { opacity: 0; visibility: hidden; } }

@keyframes libro-vuela { /* sale de la repisa, se presenta de lado y se posa abierto */
    0% {
        transform: translate3d(var(--libro-x, 0px), var(--libro-y, 40px), 0) scale(var(--libro-escala, .3))
                   translateX(-25%) rotateX(0deg) rotateY(0deg);
    }
    34% { transform: translate3d(0px, -14px, 0) scale(1.03) translateX(-25%) rotateX(9deg) rotateY(-26deg); }
    55% { transform: translate3d(0px, 0px, 0) scale(1) translateX(-19%) rotateX(12deg) rotateY(-12deg); }
    100% { transform: translate3d(0px, 0px, 0) scale(1) translateX(0%) rotateX(0deg) rotateY(0deg); }
}

@keyframes tapa-abre {
    from { transform: translateZ(14px) rotateY(0deg); }
    to   { transform: translateZ(-3px) rotateY(-180deg); }
}

@keyframes hoja-gira {
    from { transform: translateZ(calc(8px - var(--h) * 2px)) rotateY(0deg); }
    to   { transform: translateZ(calc(1px + var(--h) * 2px)) rotateY(-180deg); }
}

@keyframes hoja-curva { 45% { transform: rotateY(9deg); } }
@keyframes sombra-frente { 50% { filter: brightness(.78); } }
@keyframes sombra-dorso { 0% { filter: brightness(.8); } 50% { filter: brightness(.93); } }

/* ---------- Cierre: la misma película al revés ---------- */
.libro-velo.cerrando .libro-marco { --vel: .5; }

.libro-velo.cerrando .vuela,
.libro-velo.cerrando .tira .tira,
.libro-velo.cerrando .tira::before,
.libro-velo.cerrando .tira::after,
.libro-velo.cerrando .tapa {
    animation-delay: calc((var(--total) - var(--d) - var(--l)) * var(--vel));
    animation-direction: reverse;
    animation-fill-mode: both;
}

.libro-velo.cerrando .libro { animation: libro-tinta-sale .16s ease .04s both; }
@keyframes libro-tinta-sale { from { opacity: 1; } to { opacity: 0; } }

.libro-velo.cerrando .libro-velo-fondo { animation: velo-sale .25s ease .72s forwards; }
.libro-velo.cerrando .modelo { animation: libro-regresa .97s ease-in-out both; }
@keyframes libro-regresa {
    0%, 28% { transform: translate3d(0px, 0px, 0) scale(1) translateX(0%) rotateX(0deg) rotateY(0deg); }
    70% { transform: translate3d(0px, -10px, 0) scale(1) translateX(-25%) rotateX(8deg) rotateY(-18deg); }
    100% {
        transform: translate3d(var(--libro-x, 0px), var(--libro-y, 40px), 0) scale(var(--libro-escala, .3))
                   translateX(-25%) rotateX(0deg) rotateY(0deg);
    }
}

/* la opacidad va fuera de la maqueta: animarla dentro aplanaría el 3D */
.libro-velo.cerrando .escena { animation: escena-cierra .97s linear both; }
@keyframes escena-cierra {
    0% { opacity: 0; }
    14%, 80% { opacity: 1; }
    100% { opacity: 0; }
}
@keyframes velo-sale { to { opacity: 0; } }

/* ---------- Móvil: una sola columna, sin maqueta 3D ---------- */
@media (max-width: 800px) {
    .libro-velo { padding: 14px; }
    .libro-marco { height: 100%; }
    .libro {
        flex-direction: column;
        overflow-y: auto;
        border-radius: 12px;
        animation: velo-entra .25s ease backwards;
    }
    .libro-lado { flex: none; }
    .libro-lado.izq { padding: 12px 12px 0; border-radius: 12px 12px 0 0; }
    .libro-lado.der { padding: 0 12px 12px; border-radius: 0 0 12px 12px; }
    .libro-lado::before { display: none; }
    .libro-hoja, .libro-interior { height: auto; }
    .libro-interior { overflow: visible; padding: 24px 20px; }
    .izq .libro-hoja, .der .libro-hoja { border-radius: 4px; box-shadow: none; }
    .libro-cinta, .escena { display: none; }
    .libro-cerrar { position: fixed; top: 6px; right: 6px; }
}

@media (prefers-reduced-motion: reduce) {
    .libro { animation: velo-entra .2s ease backwards; }
    .escena { display: none; }
}
"""""");

Guardar("wwwroot/js/otium-libro.js", """"""
// Recuerda desde dónde "salta" el libro (la portada o el lomo elegido).
// Solo escribe tres variables CSS; la animación es CSS puro.
document.addEventListener('click', e => {
  const pulsado = e.target.closest?.('.tarjeta-libro, .lomo')
    ?? document.querySelector('.tarjeta-libro.elegido, .lomo.elegido');
  if (!pulsado || e.target.closest?.('.libro-velo')) return;
  const r = (pulsado.querySelector('.caratula') ?? pulsado).getBoundingClientRect();
  const alto = Math.min(680, innerHeight - 56);
  const raiz = document.documentElement.style;
  raiz.setProperty('--libro-x', `${r.left + r.width / 2 - innerWidth / 2}px`);
  raiz.setProperty('--libro-y', `${r.top + r.height / 2 - innerHeight / 2}px`);
  raiz.setProperty('--libro-escala', Math.min(1, r.height / alto).toFixed(3));
}, true);
"""""");

// Barra superior: se añade al final, una sola vez
const string cssBarra = "Components/Layout/MainLayout.razor.css";
var barra = Leer(cssBarra);
if (!barra.Contains("Iconos pegados: sin huecos"))
    Guardar(cssBarra, barra.TrimEnd() + "\n\n" + """"""
/* ---------- Iconos pegados: sin huecos entre ellos ---------- */
.menu-principal {
    gap: 0;
    margin-right: 6px;
}

/* cada botón ocupa 80x64 (la misma separación visual de antes) */
.menu-principal ::deep .enlace-nav,
.menu-principal ::deep .menu-usuario-resumen {
    width: 80px;
    height: 64px;
    margin: -10px 0;
}

.menu-principal ::deep .enlace-nav-subtitulo {
    top: 48px;
}

@media (max-width: 900px) and (min-width: 700px) {
    .menu-principal {
        gap: 0;
    }

    .menu-principal ::deep .enlace-nav,
    .menu-principal ::deep .menu-usuario-resumen {
        width: 62px;
    }
}
"""""");

// Sombra gris arriba a la izquierda: el "grabado de margen" se mezclaba con el grano de body::after
const string cssBase = "wwwroot/css/components.css";
var componentes = Leer(cssBase);
var ini = componentes.IndexOf("/* Grabados en márgenes", StringComparison.Ordinal);
var fin = componentes.IndexOf("/* Grabado por vista", StringComparison.Ordinal);
if (ini >= 0 && fin > ini)
    Guardar(cssBase, componentes.Remove(ini, fin - ini));
else
    Console.WriteLine("  aviso: no encontré el bloque del grabado en components.css (¿ya estaba quitado?)");

Console.WriteLine("Listo. Ahora ejecuta: dotnet build");
return 0;
