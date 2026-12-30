using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Otium.Data;

/// <summary>
/// Indica que el esquema de la base de datos no es compatible con el modelo o la versión
/// de la aplicación (migraciones pendientes, desconocidas o modelo sin migrar).
/// </summary>
public sealed class IncompatibilidadEsquemaException : InvalidOperationException
{
    public IncompatibilidadEsquemaException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Aplica las migraciones pendientes o verifica la compatibilidad del esquema. Reintenta
/// ante fallos transitorios de red (habituales al desplegar en plataformas gestionadas) y,
/// si no lo consigue o el error es permanente, deja que la excepción detenga el arranque:
/// servir con el esquema incompleto provoca errores 500 en todos los flujos de Identity.
/// </summary>
public static class BaseDatosInicializador
{
    private const int IntentosMaximos = 5;

    public static Task InicializarAsync(
        IServiceProvider proveedorServicios,
        ProveedorBaseDatos proveedor,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        return EjecutarConReintentosAsync(
            proveedorServicios,
            proveedor,
            logger,
            async (db, ct) =>
            {
                await db.Database.MigrateAsync(ct);
                await VerificarEstadoAsync(db, proveedor, logger, ct);
                logger.LogInformation(
                    "Migraciones de {Proveedor} aplicadas correctamente.",
                    proveedor);
            },
            cancellationToken);
    }

    /// <summary>
    /// Comprueba que la base de datos ya tiene todas las migraciones de esta versión, que no
    /// contiene migraciones más recientes (base adelantada a la imagen) y que el modelo no
    /// tiene cambios sin migración.
    /// </summary>
    public static Task VerificarCompatibilidadAsync(
        IServiceProvider proveedorServicios,
        ProveedorBaseDatos proveedor,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        return EjecutarConReintentosAsync(
            proveedorServicios,
            proveedor,
            logger,
            (db, ct) => VerificarEstadoAsync(db, proveedor, logger, ct),
            cancellationToken);
    }

    private static async Task VerificarEstadoAsync(
        ApplicationDbContext db,
        ProveedorBaseDatos proveedor,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (db.Database.HasPendingModelChanges())
        {
            throw new IncompatibilidadEsquemaException(
                "El modelo de EF Core tiene cambios sin migración. Genera la migración correspondiente antes de desplegar.");
        }

        var conocidas = db.Database.GetMigrations().ToList();
        var pendientes = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();

        if (pendientes.Count > 0)
        {
            throw new IncompatibilidadEsquemaException(
                $"Hay {pendientes.Count} migraciones pendientes ({string.Join(", ", pendientes)}). " +
                "Ejecuta el paso de migraciones (--migraciones) antes de arrancar la aplicación.");
        }

        var aplicadas = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
        var desconocidas = aplicadas
            .Where(migracion => !conocidas.Contains(migracion, StringComparer.Ordinal))
            .ToList();

        if (desconocidas.Count > 0)
        {
            throw new IncompatibilidadEsquemaException(
                $"La base de datos tiene migraciones más recientes que esta versión de la aplicación " +
                $"({string.Join(", ", desconocidas)}). Despliega una imagen compatible con el esquema actual.");
        }

        logger.LogInformation(
            "Esquema de {Proveedor} compatible: {Total} migraciones aplicadas.",
            proveedor,
            aplicadas.Count);
    }

    private static async Task EjecutarConReintentosAsync(
        IServiceProvider proveedorServicios,
        ProveedorBaseDatos proveedor,
        ILogger logger,
        Func<ApplicationDbContext, CancellationToken, Task> operacion,
        CancellationToken cancellationToken)
    {
        for (var intento = 1; intento <= IntentosMaximos; intento++)
        {
            try
            {
                using var ambito = proveedorServicios.CreateScope();
                var db = ambito.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                await operacion(db, cancellationToken);
                return;
            }
            catch (IncompatibilidadEsquemaException ex)
            {
                logger.LogError(ex, "Esquema incompatible para la aplicación ({Proveedor}).", proveedor);
                throw;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ContienePostgres(ex, PostgresErrorCodes.DuplicateTable, PostgresErrorCodes.DuplicateObject))
            {
                logger.LogError(
                    ex,
                    "La base de datos PostgreSQL ya contiene tablas sin registrar en __EFMigrationsHistory. " +
                    "Aplica el procedimiento de baseline descrito en DOCS/despliegue.md §5 antes de arrancar.");
                throw;
            }
            catch (Exception ex) when (EsErrorPermanente(ex))
            {
                logger.LogError(
                    ex,
                    "No se pudo preparar la base de datos {Proveedor} por un error permanente de configuración o esquema.",
                    proveedor);
                throw;
            }
            catch (Exception ex) when (intento < IntentosMaximos)
            {
                var espera = TimeSpan.FromSeconds(Math.Pow(2, intento));
                logger.LogWarning(
                    ex,
                    "No se pudo preparar la base de datos {Proveedor} (intento {Intento}/{Total}). Reintentando en {Segundos} s.",
                    proveedor,
                    intento,
                    IntentosMaximos,
                    espera.TotalSeconds);

                await Task.Delay(espera, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "No se pudo preparar la base de datos {Proveedor} tras {Total} intentos.",
                    proveedor,
                    IntentosMaximos);
                throw;
            }
        }
    }

    private static bool EsErrorPermanente(Exception ex)
    {
        return ContienePostgres(
            ex,
            PostgresErrorCodes.DuplicateTable,
            PostgresErrorCodes.DuplicateObject,
            PostgresErrorCodes.InvalidPassword,
            PostgresErrorCodes.InvalidCatalogName);
    }

    private static bool ContienePostgres(Exception ex, params string[] codigos)
    {
        for (var actual = ex; actual is not null; actual = actual.InnerException)
        {
            if (actual is PostgresException pg && codigos.Contains(pg.SqlState))
            {
                return true;
            }
        }

        return false;
    }
}
