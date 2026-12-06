using ApiWeb.Contracts.Articulos;
using BizArticulos.Entities;

namespace ApiWeb.Presenters.Articulos;

/// <summary>Traduce los catálogos de artículos al contrato JSON. Funciones puras que usa el controller.</summary>
public static class CatalogosArticuloPresenter
{
    public static IReadOnlyList<TipoArticuloDTO> PresentTipos(IReadOnlyList<ArticuloTipo> tipos) =>
        [.. tipos.Select(t => new TipoArticuloDTO { Id = t.Id, Descripcion = t.Descripcion })];

    public static IReadOnlyList<UnidadMedidaDTO> PresentUnidades(IReadOnlyList<UnidadMedida> unidades) =>
        [.. unidades.Select(u => new UnidadMedidaDTO { Id = u.Id, Descripcion = u.Descripcion, Simbolo = u.Simbolo })];
}
