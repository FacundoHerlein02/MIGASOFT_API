using ApiWeb.Contracts.Impuestos;
using BizImpuestos.Entities;

namespace ApiWeb.Presenters.Impuestos;

/// <summary>Traduce las categorías de IVA al contrato JSON.</summary>
public static class CategoriaIvaPresenter
{
    public static IReadOnlyList<CategoriaIvaDTO> PresentLista(IReadOnlyList<CategoriaIVA> categorias) =>
        [.. categorias.Select(c => new CategoriaIvaDTO
        {
            Id = c.Id,
            Codigo = c.Codigo,
            Descripcion = c.Descripcion,
            LetraFactura = c.LetraFactura
        })];
}
