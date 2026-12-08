namespace BizSeguridad.Commands;

/// <summary>
/// Rotación del refresh token: el anterior queda usado y el nuevo entra en la misma familia (SesionId) con el mismo
/// tope (ExpiraUtc), así renovar nunca estira la sesión.
/// </summary>
public sealed record RotacionSesionCommand(
    int UsuarioId, Guid SesionId, byte[] RefreshTokenHashAnterior, byte[] RefreshTokenHashNuevo, DateTime ExpiraUtc,
    string? Ip, string? Cliente);
