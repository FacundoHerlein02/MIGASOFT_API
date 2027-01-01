using BizCuentasCorrientes.Domain;

namespace BizCuentasCorrientes.QueryResults;

/// <summary>
/// Cuenta corriente con los datos del titular y de la moneda que necesita la pantalla.
/// Deuda es la de toda la cuenta: lo que compraron el titular y sus autorizados y sigue sin cancelar, con los intereses.
/// BizCuentasCorrientes no conoce la entidad Cliente: solo trae lo que muestra.
/// </summary>
public sealed record CuentaCorrienteDetalle(
    int Id,
    int ClienteId,
    string ClienteCodigo,
    string ClienteRazonSocial,
    string ClienteCUIT,
    int MonedaId,
    string MonedaCodigo,
    string MonedaDescripcion,
    decimal? LimiteCredito,
    string? Observaciones,
    bool Activo,
    decimal Deuda,
    byte[] RowVersion)
{
    /// <summary>Cuánto se puede comprar todavía. null = sin límite.</summary>
    public decimal? Disponible => ReglasLimiteCredito.Disponible(LimiteCredito, Deuda);
}
