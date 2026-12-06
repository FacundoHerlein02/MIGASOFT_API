namespace BizSeguridad.QueryResults;

/// <summary>Renglón de la lista de grupos.</summary>
public sealed record GrupoResumen(int Id, string Codigo, string Nombre, bool Activo, int CantidadUsuarios);
