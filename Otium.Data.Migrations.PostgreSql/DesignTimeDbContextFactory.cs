using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Otium.Data.Migrations.PostgreSql;

/// <summary>
/// Fábrica usada solo por <c>dotnet ef</c> para generar y aplicar migraciones de PostgreSQL
/// sin arrancar la aplicación web ni necesitar una base de datos real.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    private const string CadenaDiseno =
        "Host=localhost;Port=5432;Database=otium_disenno;Username=otium;Password=otium";

    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(
                CadenaDiseno,
                npgsql => npgsql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.GetName().Name))
            .Options;

        return new ApplicationDbContext(opciones);
    }
}
