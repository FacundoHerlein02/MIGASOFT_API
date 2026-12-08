using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Articulos;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Articulos;
using BizArticulos.Commands;
using BizArticulos.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Articulos;

/// <summary>Documentos de stock: ajustes manuales (ingreso, egreso, merma) y consulta de un movimiento.</summary>
[Route("MIGASOFT/movimientos-stock")]
[ApiController]
public class MovimientosStockController(
    GetTiposAjusteStockUseCase getTiposAjusteStockUseCase,
    GetMovimientoStockUseCase getMovimientoStockUseCase,
    AddAjusteStockUseCase addAjusteStockUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve los tipos de ajuste que se pueden cargar a mano.</summary>
    [HttpGet("tipos-ajuste", Name = "ListTiposAjusteStock")]
    [Authorize]
    public async Task<ActionResult> ListTiposAjuste(CancellationToken ct)
    {
        var resultado = await getTiposAjusteStockUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(StockPresenter.PresentTiposAjuste, "Tipos de ajuste encontrados.");
    }

    /// <summary>Devuelve un movimiento de stock con sus líneas.</summary>
    /// <param name="id">Id del documento.</param>
    [HttpGet("{id:int}", Name = "GetMovimientoStock")]
    [RequierePermiso(CodigosPermiso.StockVer)]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getMovimientoStockUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(StockPresenter.PresentMovimiento, "Movimiento encontrado.");
    }

    /// <summary>Carga un ajuste de stock: lo numera, lo registra en el kardex y actualiza el stock de la sucursal.</summary>
    [HttpPost(Name = "AddMovimientoStock")]
    [RequierePermiso(CodigosPermiso.StockAjustar)]
    public async Task<ActionResult> Add([FromBody] AddAjusteStockRequest request, CancellationToken ct)
    {
        var comando = new AjusteStockCommand(sesionActual.UsuarioId, request.TipoComprobanteId, request.SucursalId, request.Observaciones,
            [.. request.Lineas.Select(l => new LineaStock(l.ArticuloId, l.Cantidad))]);

        var resultado = await addAjusteStockUseCase.ExecuteAsync(comando, ct);
        return resultado.ToCreatedResult("GetMovimientoStock", m => new { id = m.Id },
            StockPresenter.PresentMovimiento, "Ajuste registrado.");
    }
}
