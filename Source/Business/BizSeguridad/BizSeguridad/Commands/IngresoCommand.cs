namespace BizSeguridad.Commands;

/// <summary>Un intento de login. Ip y Cliente (aplicación y versión) quedan en la sesión y en la bitácora.</summary>
public sealed record IngresoCommand(string NombreUsuario, string Clave, string? Ip, string? Cliente);
