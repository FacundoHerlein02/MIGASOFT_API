namespace BizSeguridad.QueryResults;

/// <summary>
/// Resultado del cambio de clave: el SecurityStamp cambió y el token anterior ya no vale, así que va uno nuevo para la
/// misma sesión. El refresh token de la sesión sigue sirviendo.
/// </summary>
public sealed record ClaveCambiada(SesionVigente Sesion, string AccessToken, DateTime AccessTokenExpiraUtc);
