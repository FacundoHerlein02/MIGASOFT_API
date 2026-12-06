namespace BizSeguridad.QueryResults;

/// <summary>Cómo llega un permiso a un usuario activo: por alguno de sus grupos y/o por una excepción individual.</summary>
public sealed record AccesoPermiso(int UsuarioId, bool OtorgadoPorGrupo, bool? Excepcion);
