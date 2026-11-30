namespace BizEnvases.Commands;

/// <summary>Entrada de la modificación de un envase. RowVersion es la versión que la UI leyó en el GET.</summary>
public sealed record ModificacionEnvaseCommand(int UserId, int EnvaseId, byte[] RowVersion, string Codigo, string Descripcion);
