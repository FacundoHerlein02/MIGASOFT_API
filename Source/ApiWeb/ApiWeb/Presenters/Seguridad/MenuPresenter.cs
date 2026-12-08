using ApiWeb.Contracts.Seguridad;
using BizSeguridad.QueryResults;

namespace ApiWeb.Presenters.Seguridad;

/// <summary>El árbol del menú visible, tal como lo arma ReglasMenu.</summary>
public static class MenuPresenter
{
    public static IReadOnlyList<OpcionMenuDTO> Present(IReadOnlyList<OpcionMenu> opciones) =>
        [.. opciones.Select(o => new OpcionMenuDTO
        {
            Codigo = o.Codigo,
            Descripcion = o.Descripcion,
            Tooltip = o.Tooltip,
            Icono = o.Icono,
            Hijas = Present(o.Hijas)
        })];
}
