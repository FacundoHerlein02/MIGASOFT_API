namespace BizSeguridad.Commands;

/// <summary>Baja lógica de un usuario. RowVersion es la versión que vio la UI.</summary>
public sealed record BajaUsuarioCommand(int UserId, int Id, byte[] RowVersion);
