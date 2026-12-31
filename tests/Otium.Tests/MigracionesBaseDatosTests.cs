using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Otium.Data;
using Otium.Services.Extensions;

namespace Otium.Tests;

public sealed class MigracionesBaseDatosTests
{
    [Fact]
    public void PostgreSql_usa_el_ensamblado_de_migraciones_propio()
    {
        using var proveedor = CrearProveedor(
            "Host=localhost;Port=5432;Database=otium;Username=otium;Password=otium");

        using var ambito = proveedor.CreateScope();
        var db = ambito.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", db.Database.ProviderName);

        var migraciones = db.Database.GetMigrations().ToList();
        Assert.Contains(migraciones, m => m.EndsWith("_InicialPostgreSql", StringComparison.Ordinal));
        Assert.DoesNotContain(migraciones, m => m.Contains("AgregarLibros", StringComparison.Ordinal));

        var script = db.GetService<IMigrator>().GenerateScript();
        Assert.Contains("CREATE TABLE \"AspNetUsers\"", script);
        Assert.Contains("CREATE TABLE \"AspNetUserPasskeys\"", script);
        Assert.Contains(
            "CREATE UNIQUE INDEX \"IX_EntradasLectura_LibroId_Numero\" ON \"EntradasLectura\" (\"LibroId\", \"Numero\")",
            script);
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public void Sqlite_usa_las_migraciones_del_ensamblado_web()
    {
        using var proveedor = CrearProveedor("Data Source=:memory:");

        using var ambito = proveedor.CreateScope();
        var db = ambito.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Assert.Equal("Microsoft.EntityFrameworkCore.Sqlite", db.Database.ProviderName);

        var migraciones = db.Database.GetMigrations().ToList();
        Assert.Contains(migraciones, m => m.Contains("AgregarLibros", StringComparison.Ordinal));
        Assert.DoesNotContain(migraciones, m => m.EndsWith("_InicialPostgreSql", StringComparison.Ordinal));
        Assert.False(db.Database.HasPendingModelChanges());
    }

    private static ServiceProvider CrearProveedor(string cadenaConexion)
    {
        var configuracion = new ConfigurationBuilder().Build();
        var servicios = new ServiceCollection();

        servicios.AddBaseDeDatos(cadenaConexion, configuracion);
        servicios.AddIdentityCore<ApplicationUser>(options =>
            {
                // Debe coincidir con Program.cs: IdentityDbContext deriva el modelo
                // de esta opción, que también afecta a las migraciones.
                options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>();

        return servicios.BuildServiceProvider();
    }
}
