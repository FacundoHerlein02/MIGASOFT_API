namespace BizSeguridad.Domain;

/// <summary>Límites de la búsqueda de usuarios: evitan traer la tabla completa y búsquedas demasiado amplias.</summary>
public static class ReglasBusquedaUsuario
{
    public const int LongitudMinimaTexto = 2;

    public const int LimiteMaximo = 100;

    public static bool EsValida(string? texto, int limite) =>
        !string.IsNullOrWhiteSpace(texto)
        && texto.Trim().Length >= LongitudMinimaTexto
        && limite is > 0 and <= LimiteMaximo;
}
