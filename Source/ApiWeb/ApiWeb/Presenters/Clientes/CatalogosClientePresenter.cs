using ApiWeb.Contracts.Clientes;
using BizClientes.Entities;

namespace ApiWeb.Presenters.Clientes;

/// <summary>Traduce los catálogos de la ficha del cliente al contrato JSON.</summary>
public static class CatalogosClientePresenter
{
    public static IReadOnlyList<TipoDireccionDTO> PresentTiposDireccion(IReadOnlyList<TipoDireccion> tipos) =>
        [.. tipos.Select(t => new TipoDireccionDTO { Id = t.Id, Descripcion = t.Descripcion })];

    public static IReadOnlyList<TipoContactoDTO> PresentTiposContacto(IReadOnlyList<TipoContacto> tipos) =>
        [.. tipos.Select(t => new TipoContactoDTO { Id = t.Id, Descripcion = t.Descripcion, Formato = t.Formato })];
}
