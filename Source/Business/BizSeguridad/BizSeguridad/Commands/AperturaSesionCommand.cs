namespace BizSeguridad.Commands;

/// <summary>
/// Sesión nueva. SesionId es la familia de refresh tokens (UsuarioSesion.FamiliaId): no cambia al renovar.
/// ExpiraUtc es el tope absoluto de la sesión.
/// </summary>
public sealed record AperturaSesionCommand(
    int UsuarioId, Guid SesionId, byte[] RefreshTokenHash, DateTime ExpiraUtc, string? Ip, string? Cliente);
