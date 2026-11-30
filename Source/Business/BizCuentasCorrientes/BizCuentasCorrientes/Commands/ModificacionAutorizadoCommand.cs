namespace BizCuentasCorrientes.Commands;

/// <summary>
/// Lo editable de un autorizado. No lleva el cliente ni la cuenta: para cambiarlos se desvincula y se autoriza de nuevo.
/// Activo = false lo suspende (no puede comprar) sin desvincularlo. RowVersion es la versión que vio la UI.
/// </summary>
public sealed record ModificacionAutorizadoCommand(
    int UserId,
    int CuentaId,
    int Id,
    byte[] RowVersion,
    string? Observaciones,
    bool Activo);
