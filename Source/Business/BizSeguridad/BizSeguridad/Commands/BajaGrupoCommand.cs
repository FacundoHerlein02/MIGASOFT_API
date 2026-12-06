namespace BizSeguridad.Commands;

/// <summary>Baja lógica de un grupo sin usuarios. RowVersion es la versión que vio la UI.</summary>
public sealed record BajaGrupoCommand(int UserId, int Id, byte[] RowVersion);
