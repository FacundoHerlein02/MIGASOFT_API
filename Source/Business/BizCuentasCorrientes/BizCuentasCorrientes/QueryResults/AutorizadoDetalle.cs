namespace BizCuentasCorrientes.QueryResults;

/// <summary>
/// Autorizado de una cuenta corriente con los datos del cliente que necesita la pantalla.
/// Deuda es solo lo que compró él en esta cuenta y sigue sin cancelar (en la moneda de la cuenta);
/// la deuda total de la cuenta, por la que responde el titular, incluye además la del titular y la de los otros autorizados.
/// </summary>
public sealed record AutorizadoDetalle(
    int Id,
    int CuentaCorrienteId,
    int ClienteId,
    string ClienteCodigo,
    string ClienteRazonSocial,
    string ClienteCUIT,
    string? Observaciones,
    bool Activo,
    decimal Deuda,
    byte[] RowVersion);
