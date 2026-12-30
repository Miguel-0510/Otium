namespace Otium.Services;

public interface IBackupService
{
    Task<EstadoRespaldo> ObtenerEstadoAsync(CancellationToken cancellationToken = default);
    Task<bool> VerificarIntegridadAsync(CancellationToken cancellationToken = default);
}

public sealed record EstadoRespaldo(
    bool Vigente,
    DateTimeOffset? UltimoRespaldoUtc,
    TimeSpan? Antiguedad,
    string Mensaje);
