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
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.DuplicateTable)
            {
                logger.LogError(
                    ex,
                    "La base de datos PostgreSQL ya contiene tablas sin registrar en __EFMigrationsHistory. " +
                    "Aplica el procedimiento de baseline descrito en DOCS/despliegue.md §5 antes de arrancar.");
                throw;
            }
            catch (Exception ex) when (intento < IntentosMaximos && !EsErrorPermanente(ex))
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
        }
    }

    private static bool EsErrorPermanente(Exception ex)
    {
        for (var actual = ex; actual is not null; actual = actual.InnerException)
        {
            if (actual is PostgresException pg && pg.SqlState is
                PostgresErrorCodes.DuplicateTable
                or PostgresErrorCodes.DuplicateObject
                or PostgresErrorCodes.InvalidPassword
                or PostgresErrorCodes.InvalidCatalogName)
            {
                return true;
            }
        }

        return false;
    }
}
