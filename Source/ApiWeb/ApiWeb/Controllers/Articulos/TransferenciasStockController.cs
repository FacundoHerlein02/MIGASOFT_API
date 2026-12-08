using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Articulos;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Articulos;
using BizArticulos.Commands;
using BizArticulos.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Articulos;

/// <summary>Transferencias de mercadería entre sucursales. Cada documento se consulta en MIGASOFT/movimientos-stock.</summary>
[Route("MIGASOFT/transferencias-stock")]
[ApiController]
public class TransferenciasStockController(
    AddTransferenciaStockUseCase addTransferenciaStockUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>
    /// Transfiere mercadería: emite la salida en el origen y la entrada en el destino, y mueve el stock de las dos
    /// sucursales. El header Location apunta a la salida.
    /// </summary>
    [HttpPost(Name = "AddTransferenciaStock")]
    [RequierePermiso(CodigosPermiso.StockTransferir)]
    public async Task<ActionResult> Add([FromBody] AddTransferenciaStockRequest request, CancellationToken ct)
    {
        var comando = new TransferenciaStockCommand(sesionActual.UsuarioId, request.SucursalOrigenId, request.SucursalDestinoId,
            request.Observaciones, [.. request.Lineas.Select(l => new LineaStock(l.ArticuloId, l.Cantidad))]);

        var resultado = await addTransferenciaStockUseCase.ExecuteAsync(comando, ct);
        return resultado.ToCreatedResult("GetMovimientoStock", t => new { id = t.Salida.Id },
            StockPresenter.PresentTransferencia, "Transferencia registrada.");
    }
}
