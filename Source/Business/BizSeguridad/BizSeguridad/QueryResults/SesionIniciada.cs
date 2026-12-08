namespace BizSeguridad.QueryResults;

/// <summary>Resultado del login. El refresh token en claro sale solo en esta respuesta: en la base queda su hash.</summary>
public sealed record SesionIniciada(SesionVigente Sesion, string AccessToken, DateTime AccessTokenExpiraUtc, string RefreshToken);
