namespace BizEnvases.Domain;

/// <summary>
/// Impacto de un tipo de movimiento de kardex. 'S' suma stock y baja la deuda del cliente;
/// 'R' resta stock y sube la deuda del cliente.
/// </summary>
public static class ImpactoMovimiento
{
    public const string Suma = "S";
    public const string Resta = "R";

    public static bool EsValido(string? impacto) => impacto is Suma or Resta;
}
