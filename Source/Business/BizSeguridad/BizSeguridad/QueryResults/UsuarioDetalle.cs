namespace BizSeguridad.QueryResults;

/// <summary>
/// Usuario con sus grupos y sus excepciones, para el ABM. Nunca lleva el hash de la clave ni el SecurityStamp:
/// TieneClave alcanza para saber si puede ingresar.
/// </summary>
public sealed record UsuarioDetalle(
    int Id,
    string NombreUsuario,
    string Nombre,
    string Apellido,
    string? Email,
    bool Activo,
    bool EsSistema,
    bool TieneClave,
    bool DebeCambiarClave,
    DateTime? BloqueadoHastaDateUtc,
    DateTime? UltimoIngresoDateUtc,
    IReadOnlyList<GrupoAsignado> Grupos,
    IReadOnlyList<ExcepcionAsignada> Excepciones,
    byte[] RowVersion);

/// <summary>Grupo vigente al que pertenece un usuario.</summary>
public sealed record GrupoAsignado(int Id, string Codigo, string Nombre);

/// <summary>Excepción individual vigente de un usuario.</summary>
public sealed record ExcepcionAsignada(int PermisoId, string Codigo, string Descripcion, bool Permitido);
