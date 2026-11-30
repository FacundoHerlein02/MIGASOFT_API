namespace BizCuentasCorrientes.Commands;

/// <summary>
/// Lo editable de una cuenta corriente. No lleva titular ni moneda: no se pueden cambiar por diseño.
/// RowVersion es la versión que vio la UI.
/// </summary>
public sealed record ModificacionCuentaCorrienteCommand(
    int UserId,
    int Id,
    byte[] RowVersion,
    decimal? LimiteCredito,
    string? Observaciones,
    bool Activo);
