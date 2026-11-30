namespace BizCuentasCorrientes.Commands;

/// <summary>Baja lógica de una cuenta corriente. RowVersion es la versión que vio la UI.</summary>
public sealed record BajaCuentaCorrienteCommand(int UserId, int Id, byte[] RowVersion);
