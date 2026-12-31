using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Facturacion;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Facturacion;
using BizFacturacion.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Facturacion;

/// <summary>Emisión de facturas. Cada una se consulta en MIGASOFT/comprobantes.</summary>
[Route("MIGASOFT/facturas")]
[ApiController]
public class FacturasController(AddFacturaUseCase addFacturaUseCase, SesionActual sesionActual) : ControllerBase
{
    /// <summary>
    /// Emite una factura de contado o con tarjeta: la numera, guarda los pagos y descuenta el stock. Repetir el pedido con
    /// la misma claveEmision devuelve la factura ya emitida.
    /// </summary>
    [HttpPost(Name = "AddFactura")]
    [RequierePermiso(CodigosPermiso.ComprobantesEmitir)]
    public async Task<ActionResult> Add([FromBody] AddFacturaRequest request, CancellationToken ct)
    {
        var puedeCambiarPrecio = sesionActual.Sesion!.Permisos.Contains(CodigosPermiso.ComprobantesCambiarPrecio);
        var resultado = await addFacturaUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, puedeCambiarPrecio), ct);
        return resultado.ToCreatedResult(
            "GetComprobante", c => new { id = c.Cabecera.Id }, ComprobantePresenter.Present, "Factura emitida.");
    }
}
