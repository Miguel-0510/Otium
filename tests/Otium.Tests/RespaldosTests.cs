using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Otium.Data;
using Otium.Services;
using Otium.Services.Options;

namespace Otium.Tests;

[Collection("Otium")]
public sealed class RespaldosTests
{
    private readonly OtiumWebAppFactory _fabrica;

    public RespaldosTests(OtiumWebAppFactory fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task Un_respaldo_reciente_es_vigente()
    {
        EscribirEstado(DateTimeOffset.UtcNow.AddHours(-1));

        await using var scope = _fabrica.Services.CreateAsyncScope();
        var servicio = scope.ServiceProvider.GetRequiredService<IBackupService>();

        var estado = await servicio.ObtenerEstadoAsync();

        Assert.True(estado.Vigente);
        Assert.NotNull(estado.UltimoRespaldoUtc);
        Assert.True(estado.Antiguedad >= TimeSpan.FromMinutes(55));
        Assert.True(await servicio.VerificarIntegridadAsync());
    }

    [Fact]
    public async Task Un_respaldo_de_mas_de_48_horas_no_es_vigente()
    {
        EscribirEstado(DateTimeOffset.UtcNow.AddHours(-49));

        await using var scope = _fabrica.Services.CreateAsyncScope();
        var servicio = scope.ServiceProvider.GetRequiredService<IBackupService>();

        var estado = await servicio.ObtenerEstadoAsync();

        Assert.False(estado.Vigente);
        Assert.NotNull(estado.Antiguedad);
        Assert.True(estado.Antiguedad > TimeSpan.FromHours(48));
        Assert.Contains("48", estado.Mensaje, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_estado_corrupto_no_es_vigente_y_registra_aviso()
    {
        File.WriteAllText(_fabrica.RutaEstadoRespaldo, "{ no es json");
        var logger = new LoggerCapturador<BackupService>();

        await using var scope = _fabrica.Services.CreateAsyncScope();
        var servicio = new BackupService(
            Options.Create(new RespaldosOptions
            {
                RutaEstado = _fabrica.RutaEstadoRespaldo,
                HorasMaximas = 48
            }),
            new EntornoPrueba(),
            scope.ServiceProvider.GetRequiredService<IDbContextFactory<ApplicationDbContext>>(),
            logger);

        var estado = await servicio.ObtenerEstadoAsync();

        Assert.False(estado.Vigente);
        Assert.Contains("no se pudo leer", estado.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Warning", logger.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Health_refleja_el_estado_del_ultimo_respaldo()
    {
        using var cliente = _fabrica.CreateClient();

        EscribirEstado(DateTimeOffset.UtcNow.AddHours(-49));
        using var respuestaCaducada = await cliente.GetAsync("/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, respuestaCaducada.StatusCode);
        using (var documento = JsonDocument.Parse(await respuestaCaducada.Content.ReadAsStringAsync()))
        {
            var respaldo = documento.RootElement
                .GetProperty("comprobaciones")
                .GetProperty("respaldo");
            Assert.Equal("Unhealthy", respaldo.GetProperty("estado").GetString());
        }

        EscribirEstado(DateTimeOffset.UtcNow.AddMinutes(-5));
        using var respuestaVigente = await cliente.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, respuestaVigente.StatusCode);
        using (var documento = JsonDocument.Parse(await respuestaVigente.Content.ReadAsStringAsync()))
        {
            var respaldo = documento.RootElement
                .GetProperty("comprobaciones")
                .GetProperty("respaldo");
            Assert.Equal("Healthy", respaldo.GetProperty("estado").GetString());
        }
    }

    private void EscribirEstado(DateTimeOffset fechaUtc)
    {
        File.WriteAllText(
            _fabrica.RutaEstadoRespaldo,
            JsonSerializer.Serialize(new { fechaUtc }));
    }

    private sealed class EntornoPrueba : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Otium.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
