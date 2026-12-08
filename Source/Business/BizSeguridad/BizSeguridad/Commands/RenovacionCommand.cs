namespace BizSeguridad.Commands;

/// <summary>Renovación del token de acceso con el refresh token que entregó el login o la renovación anterior.</summary>
public sealed record RenovacionCommand(string RefreshToken, string? Ip);
