using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Otium.Data.Migrations.PostgreSql;

/// <summary>
/// Fábrica usada solo por <c>dotnet ef</c> para generar y aplicar migraciones de PostgreSQL
/// sin arrancar la aplicación web ni necesitar una base de datos real.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    private const string CadenaDiseno =
        "Host=localhost;Port=5432;Database=otium_disenno;Username=otium;Password=otium";

    // IdentityDbContext deduce la versión del esquema desde IOptions<IdentityOptions>
    // resuelto a través del ApplicationServiceProvider. Sin esto, las herramientas de
    // diseño generaban el modelo con la versión 1 y la app arrancaba con la versión 3,
    // provocando PendingModelChangesWarning al aplicar migraciones.
    private readonly ServiceProvider _proveedorServicios;

    public DesignTimeDbContextFactory()
    {
        var servicios = new ServiceCollection();
        servicios.Configure<IdentityOptions>(opciones =>
            opciones.Stores.SchemaVersion = IdentitySchemaVersions.Version3);
        _proveedorServicios = servicios.BuildServiceProvider();
    }

    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseApplicationServiceProvider(_proveedorServicios)
            .UseNpgsql(
                CadenaDiseno,
                npgsql => npgsql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.GetName().Name))
            .Options;

        return new ApplicationDbContext(opciones);
    }
}
