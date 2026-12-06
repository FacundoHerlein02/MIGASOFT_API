namespace TestsUnidad.Core;

/// <summary>Reloj de prueba: siempre devuelve la misma hora, y la hora local es la UTC (sin depender de la máquina).</summary>
internal sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => ahora;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
