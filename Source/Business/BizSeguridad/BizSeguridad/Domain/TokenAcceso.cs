namespace BizSeguridad.Domain;

/// <summary>El token de acceso firmado que manda el cliente en cada request, y cuándo vence.</summary>
public sealed record TokenAcceso(string Token, DateTime ExpiraUtc);
