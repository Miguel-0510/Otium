using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Otium.Data;
using Otium.Services.Options;

namespace Otium.Services;

/// <summary>
/// Verifica el estado del último respaldo escrito por el proceso del host.
/// La generación, cifrado, subida y retención viven en <c>ops/respaldos</c>.
/// </summary>
public sealed class BackupService : IBackupService
{
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web);

    private readonly RespaldosOptions _opciones;
    private readonly string _rutaEstado;
    private readonly IDbContextFactory<ApplicationDbContext> _fabrica;
    private readonly ILogger<BackupService> _logger;

    public BackupService(
        IOptions<RespaldosOptions> opciones,
        IWebHostEnvironment entorno,
        IDbContextFactory<ApplicationDbContext> fabrica,
        ILogger<BackupService> logger)
    {
        _opciones = opciones.Value;
        _fabrica = fabrica;
        _logger = logger;
        _rutaEstado = Path.IsPathRooted(_opciones.RutaEstado)
            ? _opciones.RutaEstado
            : Path.GetFullPath(Path.Combine(entorno.ContentRootPath, _opciones.RutaEstado));
    }

    public async Task<EstadoRespaldo> ObtenerEstadoAsync(CancellationToken cancellationToken = default)
    {
        string contenido;
        try
        {
            contenido = await File.ReadAllTextAsync(_rutaEstado, cancellationToken);
        }
        catch (FileNotFoundException)
        {
            _logger.LogWarning("No existe el archivo de estado de respaldos en {Ruta}.", _rutaEstado);
            return new EstadoRespaldo(false, null, null, "No hay ningún respaldo registrado.");
        }
        catch (DirectoryNotFoundException)
        {
            _logger.LogWarning("No existe el directorio del archivo de estado de respaldos en {Ruta}.", _rutaEstado);
            return new EstadoRespaldo(false, null, null, "No hay ningún respaldo registrado.");
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "No se pudo leer el archivo de estado de respaldos en {Ruta}.", _rutaEstado);
            return new EstadoRespaldo(false, null, null, "No se pudo leer el estado del último respaldo.");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Sin permisos para leer el archivo de estado de respaldos en {Ruta}.", _rutaEstado);
            return new EstadoRespaldo(false, null, null, "No se pudo leer el estado del último respaldo.");
        }

        ArchivoEstado? archivo;
        try
        {
            archivo = JsonSerializer.Deserialize<ArchivoEstado>(contenido, OpcionesJson);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "El archivo de estado de respaldos en {Ruta} contiene JSON inválido.", _rutaEstado);
            return new EstadoRespaldo(false, null, null, "El estado del último respaldo no se pudo leer.");
        }

        if (archivo is null || archivo.FechaUtc == default)
        {
            _logger.LogWarning("El archivo de estado de respaldos en {Ruta} no incluye una fecha válida.", _rutaEstado);
            return new EstadoRespaldo(false, null, null, "El estado del último respaldo no se pudo leer.");
        }

        var ahora = DateTimeOffset.UtcNow;
        var antiguedad = ahora - archivo.FechaUtc;
        if (antiguedad < TimeSpan.FromMinutes(-5))
        {
            _logger.LogWarning(
                "El archivo de estado de respaldos en {Ruta} tiene una fecha futura: {Fecha}.",
                _rutaEstado,
                archivo.FechaUtc);
            return new EstadoRespaldo(false, archivo.FechaUtc, null, "El estado del último respaldo tiene una fecha futura.");
        }

        if (antiguedad < TimeSpan.Zero)
        {
            antiguedad = TimeSpan.Zero;
        }

        var maximo = TimeSpan.FromHours(_opciones.HorasMaximas);
        if (antiguedad > maximo)
        {
            _logger.LogWarning(
                "El último respaldo tiene {Horas:0.#} h y supera el máximo de {Maximo:0.#} h.",
                antiguedad.TotalHours,
                _opciones.HorasMaximas);
            var mensaje = string.Create(
                CultureInfo.InvariantCulture,
                $"El último respaldo tiene {antiguedad.TotalHours:0.#} h y supera el máximo de {_opciones.HorasMaximas:0.#} h.");
            return new EstadoRespaldo(false, archivo.FechaUtc, antiguedad, mensaje);
        }

        _logger.LogDebug(
            "Último respaldo hace {Horas:0.##} h (fecha {Fecha:O}).",
            antiguedad.TotalHours,
            archivo.FechaUtc);
        return new EstadoRespaldo(
            true,
            archivo.FechaUtc,
            antiguedad,
            string.Create(CultureInfo.InvariantCulture, $"Último respaldo hace {antiguedad.TotalHours:0.#} h."));
    }

    public async Task<bool> VerificarIntegridadAsync(CancellationToken cancellationToken = default)
    {
        using var db = _fabrica.CreateDbContext();
        if (!db.Database.IsSqlite())
        {
            _logger.LogInformation(
                "La verificación de integridad SQLite no aplica al proveedor {Proveedor}.",
                db.Database.ProviderName);
            return true;
        }

        var conexion = db.Database.GetDbConnection();
        var abrirConexion = conexion.State != System.Data.ConnectionState.Open;
        if (abrirConexion)
        {
            await db.Database.OpenConnectionAsync(cancellationToken);
        }

        try
        {
            using var comando = conexion.CreateCommand();

            comando.CommandText = "PRAGMA integrity_check";
            var integridad = new List<string>();
            using (var lector = await comando.ExecuteReaderAsync(cancellationToken))
            {
                while (await lector.ReadAsync(cancellationToken))
                {
                    integridad.Add(lector.GetString(0));
                }
            }

            comando.CommandText = "PRAGMA foreign_key_check";
            var problemasClavesForaneas = 0;
            using (var lector = await comando.ExecuteReaderAsync(cancellationToken))
            {
                while (await lector.ReadAsync(cancellationToken))
                {
                    problemasClavesForaneas++;
                }
            }

            return integridad.Count > 0
                && integridad.All(r => string.Equals(r, "ok", StringComparison.OrdinalIgnoreCase))
                && problemasClavesForaneas == 0;
        }
        finally
        {
            if (abrirConexion)
            {
                await db.Database.CloseConnectionAsync();
            }
        }
    }

    private sealed class ArchivoEstado
    {
        public DateTimeOffset FechaUtc { get; set; }
    }
}
