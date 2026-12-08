namespace BizSeguridad.Domain;

/// <summary>
/// Límites del ingreso, configurables (sección "Autenticacion" del appsettings). La duración de la sesión es un tope
/// absoluto desde el login: renovar el token no lo estira.
/// </summary>
public sealed record ParametrosIngreso(int IntentosFallidosMaximos, TimeSpan DuracionBloqueo, TimeSpan DuracionSesion);
