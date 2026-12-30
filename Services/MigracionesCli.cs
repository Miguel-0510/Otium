using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Otium.Data;
using Otium.Services.Extensions;

namespace Otium.Services;

/// <summary>
/// Modo de línea de comandos para aplicar migraciones como paso explícito previo al
/// arranque de la aplicación (<c>dotnet Otium.dll --migraciones</c>).
/// </summary>
public static class MigracionesCli
{
    public const string Argumento = "--migraciones";

    public static bool EsInvocacion(IEnumerable<string> argumentos) =>
        argumentos.Any(argumento =>
            string.Equals(argumento, Argumento, StringComparison.OrdinalIgnoreCase));

    public static async Task<int> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var builder = Host.CreateApplicationBuilder();

        var cadenaConexion = ConfiguracionBaseDatos.ResolverCadena(
            builder.Configuration.GetConnectionString("DefaultConnection"),
            builder.Configuration["DATABASE_URL"],
            builder.Configuration);

        var proveedor = builder.Services.AddBaseDeDatos(cadenaConexion, builder.Configuration);

        using var host = builder.Build();
        var logger = host.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Otium.Migraciones");

        try
        {
            await BaseDatosInicializador.InicializarAsync(host.Services, proveedor, logger, cancellationToken);
            return 0;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudieron aplicar las migraciones de {Proveedor}.", proveedor);
            return 1;
        }
    }
}
