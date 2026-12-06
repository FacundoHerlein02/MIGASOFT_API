namespace BizCore.Paginacion;

/// <summary>Límites de una consulta paginada: la página arranca en 1 y nunca trae más de TamanioMaximo filas.</summary>
public static class ReglasPaginacion
{
    public const int TamanioMaximo = 200;

    public static bool EsValida(int numeroPagina, int tamanioPagina) =>
        numeroPagina >= 1 && tamanioPagina is >= 1 and <= TamanioMaximo;

    /// <summary>Filas a saltear para llegar a la página pedida.</summary>
    public static int Salteo(int numeroPagina, int tamanioPagina) => (numeroPagina - 1) * tamanioPagina;
}
