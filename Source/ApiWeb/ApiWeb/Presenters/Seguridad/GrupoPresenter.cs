using ApiWeb.Contracts.Seguridad;
using BizSeguridad.QueryResults;

namespace ApiWeb.Presenters.Seguridad;

/// <summary>Traduce los grupos y el catálogo de permisos al contrato JSON. Funciones puras que usa el controller.</summary>
public static class GrupoPresenter
{
    public static GrupoDTO Present(GrupoDetalle detalle) => new()
    {
        Id = detalle.Id,
        Codigo = detalle.Codigo,
        Nombre = detalle.Nombre,
        Descripcion = detalle.Descripcion,
        Activo = detalle.Activo,
        Permisos = PresentPermisos(detalle.Permisos),
        CantidadUsuarios = detalle.CantidadUsuarios,
        RowVersion = detalle.RowVersion
    };

    public static IReadOnlyList<GrupoResumenDTO> PresentResumenes(IReadOnlyList<GrupoResumen> grupos) =>
        [.. grupos.Select(g => new GrupoResumenDTO
        {
            Id = g.Id,
            Codigo = g.Codigo,
            Nombre = g.Nombre,
            Activo = g.Activo,
            CantidadUsuarios = g.CantidadUsuarios
        })];

    public static IReadOnlyList<PermisoDTO> PresentPermisos(IReadOnlyList<PermisoItem> permisos) =>
        [.. permisos.Select(p => new PermisoDTO { Id = p.Id, Codigo = p.Codigo, Descripcion = p.Descripcion, Modulo = p.Modulo })];
}
