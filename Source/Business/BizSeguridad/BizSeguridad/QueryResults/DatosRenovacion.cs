namespace BizSeguridad.QueryResults;

/// <summary>
/// El refresh token que llegó, buscado por su hash. Usado = ya se rotó: si vuelve a llegar, alguien lo copió.
/// Cliente es el de la sesión: pasa al token nuevo.
/// </summary>
public sealed record DatosRenovacion(Guid SesionId, int UsuarioId, bool Usado, string? Cliente);
