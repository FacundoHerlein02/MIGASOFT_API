namespace BizEnvases.Commands;

/// <summary>Baja lógica de un envase. RowVersion es la versión que vio la UI.</summary>
public sealed record BajaEnvaseCommand(int UserId, int EnvaseId, byte[] RowVersion);
