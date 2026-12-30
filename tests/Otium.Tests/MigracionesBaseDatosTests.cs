using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Otium.Data;
using Otium.Services;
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

    [Fact]
    public void MigracionesCli_reconoce_el_argumento()
    {
        Assert.True(MigracionesCli.EsInvocacion(["--migraciones"]));
        Assert.True(MigracionesCli.EsInvocacion(["--otro", "--MIGRACIONES"]));
        Assert.False(MigracionesCli.EsInvocacion(["--urls", "http://localhost:5000"]));
    }

    [Fact]
    public async Task VerificarCompatibilidad_rechaza_migraciones_pendientes()
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"otium-migraciones-{Guid.NewGuid():N}.db");

        try
        {
            using var proveedor = CrearProveedor($"Data Source={ruta}");
            var logger = new LoggerCapturador<ApplicationDbContext>();

            var excepcion = await Assert.ThrowsAsync<IncompatibilidadEsquemaException>(
                () => BaseDatosInicializador.VerificarCompatibilidadAsync(
                    proveedor,
                    ProveedorBaseDatos.Sqlite,
                    logger));

            Assert.Contains("migraciones pendientes", excepcion.Message, StringComparison.OrdinalIgnoreCase);

            await BaseDatosInicializador.InicializarAsync(
                proveedor,
                ProveedorBaseDatos.Sqlite,
                logger);

            await BaseDatosInicializador.VerificarCompatibilidadAsync(
                proveedor,
                ProveedorBaseDatos.Sqlite,
                logger);
        }
        finally
        {
            LimpiarSqlite(ruta);
        }
    }

    [Fact]
    public async Task VerificarCompatibilidad_rechaza_migraciones_desconocidas_en_la_base()
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"otium-migraciones-{Guid.NewGuid():N}.db");

        try
        {
            using var proveedor = CrearProveedor($"Data Source={ruta}");
            var logger = new LoggerCapturador<ApplicationDbContext>();

            await BaseDatosInicializador.InicializarAsync(
                proveedor,
                ProveedorBaseDatos.Sqlite,
                logger);

            using (var ambito = proveedor.CreateScope())
            {
                var db = ambito.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await db.Database.ExecuteSqlRawAsync(
                    "INSERT INTO \"__EFMigrationsHistory\" (\"MigrationId\", \"ProductVersion\") " +
                    "VALUES ('29991231235959_Futura', '10.0.16')");
            }

            var excepcion = await Assert.ThrowsAsync<IncompatibilidadEsquemaException>(
                () => BaseDatosInicializador.VerificarCompatibilidadAsync(
                    proveedor,
                    ProveedorBaseDatos.Sqlite,
                    logger));

            Assert.Contains("29991231235959_Futura", excepcion.Message);
        }
        finally
        {
            LimpiarSqlite(ruta);
        }
    }

    private static void LimpiarSqlite(string ruta)
    {
        SqliteConnection.ClearAllPools();

        foreach (var archivo in new[] { ruta, $"{ruta}-wal", $"{ruta}-shm" })
        {
            if (File.Exists(archivo))
            {
                File.Delete(archivo);
            }
        }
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
