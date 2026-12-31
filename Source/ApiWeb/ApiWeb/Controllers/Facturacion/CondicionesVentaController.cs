using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Facturacion;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Facturacion;
using BizFacturacion.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Facturacion;

/// <summary>Condiciones de venta. Son fijas (se cargan por script): desde la API solo cambia el descuento.</summary>
[Route("MIGASOFT/condiciones-venta")]
[ApiController]
public class CondicionesVentaController(
    GetCondicionVentaUseCase getCondicionVentaUseCase,
    GetCondicionesVentaUseCase getCondicionesVentaUseCase,
    UpdateCondicionVentaUseCase updateCondicionVentaUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve una condición de venta.</summary>
    /// <param name="id">Id de la condición de venta.</param>
    [HttpGet("{id:int}", Name = "GetCondicionVenta")]
    [Authorize]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getCondicionVentaUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(FacturacionPresenter.PresentCondicionVenta, "Condición de venta encontrada.");
    }

    /// <summary>Devuelve las condiciones de venta activas, ordenadas por descripción.</summary>
    [HttpGet(Name = "ListCondicionesVenta")]
    [Authorize]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getCondicionesVentaUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(FacturacionPresenter.PresentCondicionesVenta, "Condiciones de venta encontradas.");
    }

    /// <summary>Cambia el descuento de una condición de venta. Vale para las ventas nuevas.</summary>
    /// <param name="id">Id de la condición de venta.</param>
    [HttpPut("{id:int}", Name = "UpdateCondicionVenta")]
    [RequierePermiso(CodigosPermiso.FinanciacionModificar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdateCondicionVentaRequest request, CancellationToken ct)
    {
        var resultado = await updateCondicionVentaUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(FacturacionPresenter.PresentCondicionVenta, "Descuento actualizado.");
    }
}
