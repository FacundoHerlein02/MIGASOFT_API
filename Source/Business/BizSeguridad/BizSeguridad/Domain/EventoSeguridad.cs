namespace BizSeguridad.Domain;

/// <summary>
/// Un renglón de la bitácora de seguridad. UsuarioId es a quién le pasó (null: login con un nombre que no existe);
/// ActorUserId, quién lo hizo cuando no es el propio usuario. Detalle nunca lleva claves, tokens ni el nombre tipeado.
/// </summary>
public sealed record EventoSeguridad(int? UsuarioId, string Tipo, int? ActorUserId, string? Detalle = null, string? Ip = null);
