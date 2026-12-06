namespace BizArticulos.Domain;

/// <summary>Límites de la búsqueda de artículos: evitan traer la tabla completa.</summary>
public static class ReglasBusquedaArticulo
{
    // Un carácter alcanza: el código de un artículo puede ser de un solo dígito ("1").
    public const int LongitudMinimaTexto = 1;

    public const int LimiteMaximo = 100;

    public static bool EsValida(string? texto, int limite) =>
        !string.IsNullOrWhiteSpace(texto)
        && texto.Trim().Length >= LongitudMinimaTexto
        && limite is > 0 and <= LimiteMaximo;
}
