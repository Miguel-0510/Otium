namespace Otium.Services.Options;

public sealed class RespaldosOptions
{
    public const string Seccion = "Respaldos";

    /// <summary>Ruta del archivo JSON que escribe el respaldo del host al terminar.</summary>
    public string RutaEstado { get; set; } = "Data/ultimo-respaldo.json";

    /// <summary>Antigüedad máxima aceptada antes de considerar el respaldo caducado.</summary>
    public double HorasMaximas { get; set; } = 48;
}
