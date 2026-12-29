using ApiWeb.Contracts.Comun;
using ApiWeb.Contracts.ListasPrecio;
using ApiWeb.Presenters.Comun;
using BizCore.Paginacion;
using BizListaPrecio.Entities;
using BizListaPrecio.QueryResults;

namespace ApiWeb.Presenters.ListasPrecio;

/// <summary>Traduce las listas de precio, sus precios y el precio de un cliente al contrato.</summary>
public static class ListaPrecioPresenter
{
    public static ListaPrecioDTO Present(ListaPrecio lista) => new()
    {
        Id = lista.Id,
        Codigo = lista.Codigo,
        Descripcion = lista.Descripcion,
        MonedaId = lista.MonedaId,
        Activo = lista.Activo,
        EsPredeterminada = lista.EsPredeterminada,
        RowVersion = lista.RowVersion
    };

    public static IReadOnlyList<ListaPrecioDTO> PresentListas(IReadOnlyList<ListaPrecio> listas) => [.. listas.Select(Present)];

    public static PaginaDTO<PrecioListaDTO> PresentPagina(Pagina<PrecioLista> pagina) => PaginaPresenter.Present(pagina, PresentPrecio);

    public static IReadOnlyList<PrecioListaDTO> PresentPrecios(IReadOnlyList<PrecioLista> precios) => [.. precios.Select(PresentPrecio)];

    public static IReadOnlyList<PrecioClienteDTO> PresentPreciosCliente(IReadOnlyList<PrecioResuelto> precios) =>
        [.. precios.Select(p => new PrecioClienteDTO
        {
            ArticuloId = p.ArticuloId,
            Precio = p.Precio,
            ListaPrecioId = p.ListaPrecioId,
            EsPredeterminada = p.EsPredeterminada
        })];

    private static PrecioListaDTO PresentPrecio(PrecioLista precio) => new()
    {
        DetalleId = precio.DetalleId,
        ArticuloId = precio.ArticuloId,
        Codigo = precio.Codigo,
        Descripcion = precio.Descripcion,
        UnidadMedidaSimbolo = precio.UnidadMedidaSimbolo,
        Precio = precio.Precio,
        RowVersion = precio.RowVersion
    };
}
