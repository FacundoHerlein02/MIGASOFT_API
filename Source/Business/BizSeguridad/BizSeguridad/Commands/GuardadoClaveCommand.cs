namespace BizSeguridad.Commands;

/// <summary>
/// Clave nueva de un usuario, ya hasheada. DebeCambiarClave = true cuando es temporal (reseteo).
/// ActorUserId queda en la auditoría (UpdatedUserId). Con <paramref name="SecurityStampLeido"/>, solo se guarda si el
/// usuario no cambió desde que se leyó: el cambio de la propia clave no pisa un reseteo que se metió en el medio.
/// </summary>
public sealed record GuardadoClaveCommand(
    int UsuarioId, string ClaveHash, bool DebeCambiarClave, int ActorUserId, Guid? SecurityStampLeido = null);
