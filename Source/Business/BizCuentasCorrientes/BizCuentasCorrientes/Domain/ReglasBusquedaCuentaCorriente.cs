namespace BizCuentasCorrientes.Domain;

/// <summary>Límites de las búsquedas: evitan traer tablas completas y búsquedas demasiado amplias.</summary>
public static class ReglasBusquedaCuentaCorriente
{
    public const int LongitudMinimaTexto = 2;

    public const int LimiteMaximo = 100;

    public static bool EsValida(string? texto, int limite) =>
        !string.IsNullOrWhiteSpace(texto)
        && texto.Trim().Length >= LongitudMinimaTexto
        && limite is > 0 and <= LimiteMaximo;
}
