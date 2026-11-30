namespace BizCuentasCorrientes.Commands;

/// <summary>Desvincula (baja lógica) a un autorizado de la cuenta. RowVersion es la versión que vio la UI.</summary>
public sealed record BajaAutorizadoCommand(int UserId, int CuentaId, int Id, byte[] RowVersion);
