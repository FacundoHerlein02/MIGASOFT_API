using ApiWeb.Contracts.Articulos;
using BizArticulos.QueryResults;

namespace ApiWeb.Presenters.Articulos;

/// <summary>Traduce los resultados de artículo al contrato JSON. Funciones puras que usa el controller.</summary>
public static class ArticuloPresenter
{
    public static ArticuloDetalleDTO Present(ArticuloDetalle detalle) => new()
    {
        Id = detalle.Articulo.Id,
        Codigo = detalle.Articulo.Codigo,
        Descripcion = detalle.Articulo.Descripcion,
        ArticuloTipoId = detalle.Articulo.ArticuloTipoId,
        UnidadMedidaId = detalle.Articulo.UnidadMedidaId,
        ControlaStock = detalle.Articulo.ControlaStock,
        AlicuotaIVAId = detalle.Articulo.AlicuotaIVAId,
        TratamientoIVA = detalle.Articulo.TratamientoIVA,
        Activo = detalle.Articulo.Activo,
        RowVersion = detalle.Articulo.RowVersion,
        Codigos = [.. detalle.Codigos.Select(c => new CodigoArticuloDTO
        {
            Id = c.Id,
            Codigo = c.Codigo,
            EsInterno = c.EsInterno,
            Activo = c.Activo
        })]
    };

    public static IReadOnlyList<ArticuloResumenDTO> PresentResumenes(IReadOnlyList<ArticuloResumen> articulos) =>
        [.. articulos.Select(a => new ArticuloResumenDTO
        {
            Id = a.Id,
            Codigo = a.Codigo,
            Descripcion = a.Descripcion,
            ArticuloTipoId = a.ArticuloTipoId,
            UnidadMedidaSimbolo = a.UnidadMedidaSimbolo,
            ControlaStock = a.ControlaStock,
            Activo = a.Activo
        })];
}
