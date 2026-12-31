using ApiWeb.Autenticacion;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Facturacion;
using BizFacturacion.Commands;
using BizFacturacion.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Facturacion;

/// <summary>Consulta de los comprobantes de clientes. Un comprobante emitido no se modifica ni se borra.</summary>
[Route("MIGASOFT/comprobantes")]
[ApiController]
public class ComprobantesController(
    GetComprobanteUseCase getComprobanteUseCase, GetComprobantesUseCase getComprobantesUseCase) : ControllerBase
{
    /// <summary>Devuelve un comprobante con sus renglones, pagos, IVA por alícuota y demás tributos.</summary>
    /// <param name="id">Id del comprobante.</param>
    [HttpGet("{id:int}", Name = "GetComprobante")]
    [RequierePermiso(CodigosPermiso.ComprobantesVer)]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getComprobanteUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(ComprobantePresenter.Present, "Comprobante encontrado.");
    }

    /// <summary>Devuelve los comprobantes con sus totales, del más nuevo al más viejo.</summary>
    /// <param name="desde">Opcional: desde ese día, inclusive (yyyy-MM-dd).</param>
    /// <param name="hasta">Opcional: hasta ese día, inclusive (yyyy-MM-dd).</param>
    /// <param name="clienteId">Opcional: solo los de ese cliente.</param>
    /// <param name="tipo">Opcional: código del tipo, por ejemplo FACTA o FACTB.</param>
    /// <param name="numero">Opcional: solo los de ese número, de cualquier punto de venta.</param>
    /// <param name="pagina">Número de página, desde 1.</param>
    /// <param name="tamanio">Filas por página (1 a 200).</param>
    [HttpGet(Name = "ListComprobantes")]
    [RequierePermiso(CodigosPermiso.ComprobantesVer)]
    public async Task<ActionResult> List(
        [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, [FromQuery] int? clienteId, [FromQuery] string? tipo,
        [FromQuery] long? numero, CancellationToken ct, [FromQuery] int pagina = 1, [FromQuery] int tamanio = 50)
    {
        var resultado = await getComprobantesUseCase.ExecuteAsync(
            new FiltroComprobantes(desde, hasta, clienteId, tipo, numero, pagina, tamanio), ct);
        return resultado.ToActionResult(ComprobantePresenter.PresentPagina, "Comprobantes encontrados.");
    }
}
