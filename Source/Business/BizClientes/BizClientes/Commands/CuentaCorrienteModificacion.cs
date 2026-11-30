namespace BizClientes.Commands;

/// <summary>
/// Lo único editable de una cuenta corriente existente. La moneda no cambia nunca.
/// RowVersion es la versión de la cuenta que vio la UI: la cuenta también se edita desde su propio ABM.
/// </summary>
public sealed record CuentaCorrienteModificacion(
    int Id, byte[] RowVersion, decimal? LimiteCredito, string? Observaciones, bool Activo);
