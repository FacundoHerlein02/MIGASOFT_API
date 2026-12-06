namespace BizSeguridad.QueryResults;

/// <summary>Renglón de la búsqueda de usuarios.</summary>
public sealed record UsuarioResumen(int Id, string NombreUsuario, string Nombre, string Apellido, bool Activo);
