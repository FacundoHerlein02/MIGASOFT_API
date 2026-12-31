using BizFacturacion.Domain;

namespace ApiWeb.Extensions;

/// <summary>
/// Sección "Facturacion" del appsettings: valores que cambian por resolución de ARCA. Cambiar uno = editarlo y reiniciar
/// la API; no toca las facturas ya emitidas.
/// </summary>
public sealed class OpcionesFacturacion
{
    public const string Seccion = "Facturacion";

    /// <summary>Desde este total, inclusive, una venta a consumidor final lleva nombre y DNI (RG 5700/2025).</summary>
    public decimal ImporteReceptorObligatorio { get; init; }

    /// <summary>Lee y valida la sección. Si el valor falta o no es positivo, la API no arranca.</summary>
    public static ParametrosFacturacion Leer(IConfiguration configuration)
    {
        var opciones = configuration.GetSection(Seccion).Get<OpcionesFacturacion>() ?? new OpcionesFacturacion();
        return opciones.ImporteReceptorObligatorio > 0
            ? new ParametrosFacturacion(opciones.ImporteReceptorObligatorio)
            : throw new InvalidOperationException($"El valor de '{Seccion}:{nameof(ImporteReceptorObligatorio)}' tiene que ser mayor que cero.");
    }
}
