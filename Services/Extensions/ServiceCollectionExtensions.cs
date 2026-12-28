using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Otium.Data;

namespace Otium.Services.Extensions;

public static class ServiceCollectionExtensions
{
    private const string EnsambladoMigracionesPostgreSql = "Otium.Data.Migrations.PostgreSql";

    private static readonly string EnsambladoMigracionesSqlite =
        typeof(ServiceCollectionExtensions).Assembly.GetName().Name ?? "Otium";

    public static ProveedorBaseDatos AddBaseDeDatos(
        this IServiceCollection servicios,
        string cadenaConexion,
        IConfiguration configuracion)
    {
        var configuracionBaseDatos = ConfiguracionBaseDatos.Crear(cadenaConexion, configuracion);

        Action<DbContextOptionsBuilder> opciones = configuracionBaseDatos.Proveedor switch
        {
            ProveedorBaseDatos.PostgreSql => builder => builder.UseNpgsql(
                configuracionBaseDatos.CadenaConexion,
                npgsql =>
                {
                    npgsql.EnableRetryOnFailure();
                    npgsql.MigrationsAssembly(EnsambladoMigracionesPostgreSql);
                }),
            _ => builder => builder.UseSqlite(
                configuracionBaseDatos.CadenaConexion,
                sqlite => sqlite.MigrationsAssembly(EnsambladoMigracionesSqlite))
        };

        // Solo AddDbContextFactory: registra también ApplicationDbContext como servicio scoped
        // para Identity sin duplicar la configuración del proveedor (F-14).
        servicios.AddDbContextFactory<ApplicationDbContext>(opciones, ServiceLifetime.Scoped);

        return configuracionBaseDatos.Proveedor;
    }
}
