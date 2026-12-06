using ApiWeb.Contracts.Seguridad;
using BizSeguridad.QueryResults;

namespace ApiWeb.Presenters.Seguridad;

/// <summary>Traduce los usuarios al contrato JSON. Funciones puras que usa el controller.</summary>
public static class UsuarioPresenter
{
    public static UsuarioDTO Present(UsuarioDetalle detalle) => new()
    {
        Id = detalle.Id,
        NombreUsuario = detalle.NombreUsuario,
        Nombre = detalle.Nombre,
        Apellido = detalle.Apellido,
        Email = detalle.Email,
        Activo = detalle.Activo,
        EsSistema = detalle.EsSistema,
        TieneClave = detalle.TieneClave,
        DebeCambiarClave = detalle.DebeCambiarClave,
        BloqueadoHastaDateUtc = detalle.BloqueadoHastaDateUtc,
        UltimoIngresoDateUtc = detalle.UltimoIngresoDateUtc,
        Grupos = [.. detalle.Grupos.Select(g => new GrupoAsignadoDTO { Id = g.Id, Codigo = g.Codigo, Nombre = g.Nombre })],
        Excepciones = [.. detalle.Excepciones.Select(e => new ExcepcionAsignadaDTO
        {
            PermisoId = e.PermisoId,
            Codigo = e.Codigo,
            Descripcion = e.Descripcion,
            Permitido = e.Permitido
        })],
        RowVersion = detalle.RowVersion
    };

    public static IReadOnlyList<UsuarioResumenDTO> PresentResumenes(IReadOnlyList<UsuarioResumen> usuarios) =>
        [.. usuarios.Select(u => new UsuarioResumenDTO
        {
            Id = u.Id,
            NombreUsuario = u.NombreUsuario,
            Nombre = u.Nombre,
            Apellido = u.Apellido,
            Activo = u.Activo
        })];

    public static IReadOnlyList<PermisoEfectivoDTO> PresentPermisos(IReadOnlyList<PermisoEfectivo> permisos) =>
        [.. permisos.Select(p => new PermisoEfectivoDTO
        {
            PermisoId = p.PermisoId,
            Codigo = p.Codigo,
            Descripcion = p.Descripcion,
            Modulo = p.Modulo,
            Efectivo = p.Efectivo,
            Origen = p.Origen,
            Grupos = p.Grupos
        })];
}
