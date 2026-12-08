using ApiWeb.Autenticacion;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Articulos;
using BizArticulos.Commands;
using BizArticulos.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Articulos;

/// <summary>Consultas del stock y del kardex general de artículos, paginadas.</summary>
[Route("MIGASOFT/articulos")]
[ApiController]
public class StockArticulosController(
    GetStockArticulosUseCase getStockArticulosUseCase,
    GetKardexArticulosUseCase getKardexArticulosUseCase) : ControllerBase
{
    /// <summary>Devuelve el stock por sucursal y artículo.</summary>
    /// <param name="sucursalId">Opcional: solo esa sucursal.</param>
    /// <param name="articuloId">Opcional: solo ese artículo.</param>
    /// <param name="pagina">Número de página, desde 1.</param>
    /// <param name="tamanio">Filas por página (1 a 200).</param>
    [HttpGet("stock", Name = "ListStockArticulos")]
    [RequierePermiso(CodigosPermiso.StockVer)]
    public async Task<ActionResult> ListStock(
        [FromQuery] int? sucursalId, [FromQuery] int? articuloId, CancellationToken ct,
        [FromQuery] int pagina = 1, [FromQuery] int tamanio = 50)
    {
        var resultado = await getStockArticulosUseCase.ExecuteAsync(new FiltroStock(sucursalId, articuloId, pagina, tamanio), ct);
        return resultado.ToActionResult(StockPresenter.PresentStock, "Stock encontrado.");
    }

    /// <summary>Devuelve el kardex general, del movimiento más nuevo al más viejo.</summary>
    /// <param name="articuloId">Opcional: solo ese artículo.</param>
    /// <param name="sucursalId">Opcional: solo esa sucursal.</param>
    /// <param name="desde">Opcional: desde ese día, inclusive (yyyy-MM-dd).</param>
    /// <param name="hasta">Opcional: hasta ese día, inclusive (yyyy-MM-dd).</param>
    /// <param name="tipoComprobanteId">Opcional: solo ese tipo de comprobante.</param>
    /// <param name="pagina">Número de página, desde 1.</param>
    /// <param name="tamanio">Filas por página (1 a 200).</param>
    [HttpGet("kardex", Name = "ListKardexArticulos")]
    [RequierePermiso(CodigosPermiso.StockVer)]
    public async Task<ActionResult> ListKardex(
        [FromQuery] int? articuloId, [FromQuery] int? sucursalId, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta,
        [FromQuery] int? tipoComprobanteId, CancellationToken ct, [FromQuery] int pagina = 1, [FromQuery] int tamanio = 50)
    {
        var resultado = await getKardexArticulosUseCase.ExecuteAsync(
            new FiltroKardex(articuloId, sucursalId, desde, hasta, tipoComprobanteId, pagina, tamanio), ct);
        return resultado.ToActionResult(StockPresenter.PresentKardex, "Kardex encontrado.");
    }
}
