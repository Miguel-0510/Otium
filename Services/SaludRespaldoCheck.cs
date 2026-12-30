using System.Globalization;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Otium.Services;

public sealed class SaludRespaldoCheck : IHealthCheck
{
    private readonly IBackupService _respaldos;

    public SaludRespaldoCheck(IBackupService respaldos)
    {
        _respaldos = respaldos;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var estado = await _respaldos.ObtenerEstadoAsync(cancellationToken);
        var datos = new Dictionary<string, object>
        {
            ["ultimoRespaldoUtc"] = estado.UltimoRespaldoUtc?.ToString("O", CultureInfo.InvariantCulture) ?? "ninguno",
            ["antiguedadHoras"] = estado.Antiguedad is { } antiguedad
                ? Math.Round(antiguedad.TotalHours, 2)
                : 0d
        };

        return estado.Vigente
            ? HealthCheckResult.Healthy(estado.Mensaje, datos)
            : HealthCheckResult.Unhealthy(estado.Mensaje, data: datos);
    }
}
