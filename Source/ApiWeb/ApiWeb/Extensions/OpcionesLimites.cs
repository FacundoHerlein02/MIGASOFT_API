namespace ApiWeb.Extensions;

/// <summary>
/// Sección "Limites" del appsettings: topes de cada request (ver LimitesExtensions). Cambiar un valor = editarlo y
/// reiniciar la API.
/// </summary>
public sealed class OpcionesLimites
{
    public const string Seccion = "Limites";

    /// <summary>Tamaño máximo del body. El request más grande legítimo (un lote de movimientos) queda muy por debajo.</summary>
    public long BytesPorRequest { get; init; }

    /// <summary>Tiempo máximo de un request: pasado ese tiempo se cancela, junto con la consulta SQL que esté corriendo.</summary>
    public int SegundosPorRequest { get; init; }

    /// <summary>Lee y valida la sección. Si un valor falta o no es positivo, la API no arranca.</summary>
    public static OpcionesLimites Leer(IConfiguration configuration)
    {
        var opciones = configuration.GetSection(Seccion).Get<OpcionesLimites>() ?? new OpcionesLimites();
        if (opciones.BytesPorRequest <= 0 || opciones.SegundosPorRequest <= 0)
            throw new InvalidOperationException(
                $"Los valores de '{Seccion}' (BytesPorRequest y SegundosPorRequest) tienen que ser mayores que cero.");
        return opciones;
    }
}
