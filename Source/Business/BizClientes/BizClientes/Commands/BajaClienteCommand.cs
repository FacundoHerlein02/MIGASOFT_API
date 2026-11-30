namespace BizClientes.Commands;

/// <summary>Baja lógica de un cliente. RowVersion es la versión que vio la UI.</summary>
public sealed record BajaClienteCommand(int UserId, int ClienteId, byte[] RowVersion);
