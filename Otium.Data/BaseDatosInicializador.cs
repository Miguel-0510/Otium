using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Otium.Data;

/// <summary>
/// Aplica las migraciones pendientes al arrancar. Reintenta ante fallos transitorios de red
/// (habituales al desplegar en plataformas gestionadas) y, si no lo consigue o el error es
/// permanente, deja que la excepción detenga el arranque: servir con el esquema incompleto
/// provoca errores 500 en todos los flujos de Identity.
/// </summary>
public static class BaseDatosInicializador
{
    private const int IntentosMaximos = 5;

    public static async Task InicializarAsync(
        IServiceProvider proveedorServicios,
        ProveedorBaseDatos proveedor,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        for (var intento = 1; intento <= IntentosMaximos; intento++)
        {
            try
            {
                using var ambito = proveedorServicios.CreateScope();
                var db = ambito.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                await db.Database.MigrateAsync(cancellationToken);
                logger.LogInformation(
                    "Migraciones de {Proveedor} aplicadas correctamente.",
                    proveedor);
                return;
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
