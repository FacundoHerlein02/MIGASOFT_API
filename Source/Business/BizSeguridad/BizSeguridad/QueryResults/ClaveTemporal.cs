namespace BizSeguridad.QueryResults;

/// <summary>Clave temporal de un reseteo, en claro: se muestra una sola vez y no queda guardada en ningún lado.</summary>
public sealed record ClaveTemporal(int UsuarioId, string Clave);
