namespace BizSeguridad.Domain;

/// <summary>
/// Un renglón de la bitácora de seguridad. UsuarioId es a quién le pasó; ActorUserId, quién lo hizo.
/// Detalle nunca lleva claves ni tokens.
/// </summary>
public sealed record EventoSeguridad(int UsuarioId, string Tipo, int ActorUserId, string? Detalle = null);
