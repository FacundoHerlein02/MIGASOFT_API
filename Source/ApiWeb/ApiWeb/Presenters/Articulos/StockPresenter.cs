using ApiWeb.Contracts.Articulos;
using ApiWeb.Contracts.Comun;
using ApiWeb.Presenters.Comun;
using BizArticulos.QueryResults;
using BizCore.Paginacion;

namespace ApiWeb.Presenters.Articulos;

/// <summary>Traduce los movimientos de stock, el stock y el kardex al contrato JSON. Funciones puras que usa el controller.</summary>
public static class StockPresenter
{
    public static MovimientoStockDTO PresentMovimiento(MovimientoStockDetalle m) => new()
    {
        Id = m.Id,
        TipoComprobanteId = m.TipoComprobanteId,
        TipoCodigo = m.TipoCodigo,
        TipoDescripcion = m.TipoDescripcion,
        Impacto = m.Impacto,
        SucursalId = m.SucursalId,
        SucursalDescripcion = m.SucursalDescripcion,
        Prefijo = m.Prefijo,
        Numero = m.Numero,
        Fecha = m.Fecha,
        Observaciones = m.Observaciones,
        Anulado = m.Anulado,
        Lineas = [.. m.Lineas.Select(l => new LineaMovimientoStockDTO
        {
            Linea = l.Linea,
            ArticuloId = l.ArticuloId,
            ArticuloCodigo = l.ArticuloCodigo,
            ArticuloDescripcion = l.ArticuloDescripcion,
            UnidadMedidaSimbolo = l.UnidadMedidaSimbolo,
            Cantidad = l.Cantidad
        })]
    };

    public static TransferenciaStockDTO PresentTransferencia(TransferenciaStockDetalle t) => new()
    {
        Salida = PresentMovimiento(t.Salida),
        Entrada = PresentMovimiento(t.Entrada)
    };

    // Los tipos de ajuste siempre tienen impacto: el repositorio solo trae los del grupo de ajustes.
    public static IReadOnlyList<TipoAjusteStockDTO> PresentTiposAjuste(IReadOnlyList<TipoMovimientoStock> tipos) =>
        [.. tipos.Select(t => new TipoAjusteStockDTO
        {
            Id = t.Id,
            Codigo = t.Codigo,
            Descripcion = t.Descripcion,
            ImpactoStock = t.ImpactoStock ?? string.Empty
        })];

    public static PaginaDTO<StockArticuloDTO> PresentStock(Pagina<StockArticulo> pagina) =>
        PaginaPresenter.Present(pagina, s => new StockArticuloDTO
        {
            SucursalId = s.SucursalId,
            SucursalDescripcion = s.SucursalDescripcion,
            ArticuloId = s.ArticuloId,
            ArticuloCodigo = s.ArticuloCodigo,
            ArticuloDescripcion = s.ArticuloDescripcion,
            UnidadMedidaSimbolo = s.UnidadMedidaSimbolo,
            Stock = s.Stock
        });

    public static PaginaDTO<MovimientoKardexDTO> PresentKardex(Pagina<MovimientoKardex> pagina) =>
        PaginaPresenter.Present(pagina, k => new MovimientoKardexDTO
        {
            Id = k.Id,
            DocumentoId = k.DocumentoId,
            TipoCodigo = k.TipoCodigo,
            Prefijo = k.Prefijo,
            PuntoVenta = k.PuntoVenta,
            Numero = k.Numero,
            Anulado = k.Anulado,
            FechaMovimiento = k.FechaMovimiento,
            SucursalId = k.SucursalId,
            SucursalDescripcion = k.SucursalDescripcion,
            ArticuloId = k.ArticuloId,
            ArticuloCodigo = k.ArticuloCodigo,
            ArticuloDescripcion = k.ArticuloDescripcion,
            Impacto = k.Impacto,
            Cantidad = k.Cantidad
        });
}
