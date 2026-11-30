namespace BizCuentasCorrientes.QueryResults;

/// <summary>
/// Cuenta corriente con los datos del titular y de la moneda que necesita la pantalla.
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
    byte[] RowVersion);
