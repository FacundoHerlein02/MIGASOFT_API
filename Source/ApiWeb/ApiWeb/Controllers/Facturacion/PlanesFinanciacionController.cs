using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Facturacion;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Facturacion;
using BizFacturacion.Commands;
using BizFacturacion.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Facturacion;

/// <summary>ABM de planes de financiación, propios y de tarjetas. Consultarlos pide solo el token.</summary>
[Route("MIGASOFT/planes-financiacion")]
[ApiController]
public class PlanesFinanciacionController(
    GetPlanFinanciacionUseCase getPlanFinanciacionUseCase,
    GetPlanesFinanciacionUseCase getPlanesFinanciacionUseCase,
    AddPlanFinanciacionUseCase addPlanFinanciacionUseCase,
    UpdatePlanFinanciacionUseCase updatePlanFinanciacionUseCase,
    DeletePlanFinanciacionUseCase deletePlanFinanciacionUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve un plan de financiación, activo o no.</summary>
    /// <param name="id">Id del plan.</param>
    [HttpGet("{id:int}", Name = "GetPlanFinanciacion")]
    [Authorize]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getPlanFinanciacionUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(FacturacionPresenter.PresentPlanFinanciacion, "Plan de financiación encontrado.");
    }

    /// <summary>Devuelve los planes que se pueden usar: primero los propios y después los de cada tarjeta, por cuotas.</summary>
    /// <param name="incluirInactivos">true para traer también los inactivos y los de tarjetas inactivas (para administrarlos). false por defecto.</param>
    [HttpGet(Name = "ListPlanesFinanciacion")]
    [Authorize]
    public async Task<ActionResult> List(CancellationToken ct, [FromQuery] bool incluirInactivos = false)
    {
        var resultado = await getPlanesFinanciacionUseCase.ExecuteAsync(incluirInactivos, ct);
        return resultado.ToActionResult(FacturacionPresenter.PresentPlanesFinanciacion, "Planes de financiación encontrados.");
    }

    /// <summary>Da de alta un plan. Sin marcaTarjetaId es propio, y propio hay uno solo por cantidad de cuotas.</summary>
    [HttpPost(Name = "AddPlanFinanciacion")]
    [RequierePermiso(CodigosPermiso.FinanciacionAlta)]
    public async Task<ActionResult> Add([FromBody] AddPlanFinanciacionRequest request, CancellationToken ct)
    {
        var resultado = await addPlanFinanciacionUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId), ct);
        return resultado.ToCreatedResult(
            "GetPlanFinanciacion", p => new { id = p.Id }, FacturacionPresenter.PresentPlanFinanciacion, "Plan de financiación creado.");
    }

    /// <summary>Modifica la descripción de un plan y si está activo. Para otro interés se carga otro plan.</summary>
    /// <param name="id">Id del plan.</param>
    [HttpPut("{id:int}", Name = "UpdatePlanFinanciacion")]
    [RequierePermiso(CodigosPermiso.FinanciacionModificar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdatePlanFinanciacionRequest request, CancellationToken ct)
    {
        var resultado = await updatePlanFinanciacionUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(FacturacionPresenter.PresentPlanFinanciacion, "Plan de financiación actualizado.");
    }

    /// <summary>Da de baja (lógica) un plan. Las ventas que lo usaron lo conservan.</summary>
    /// <param name="id">Id del plan.</param>
    /// <param name="rowVersion">El rowVersion que vino en el GET, codificado para URL.</param>
    [HttpDelete("{id:int}", Name = "DeletePlanFinanciacion")]
    [RequierePermiso(CodigosPermiso.FinanciacionBaja)]
    public async Task<ActionResult> Delete([FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deletePlanFinanciacionUseCase.ExecuteAsync(
            new BajaPlanFinanciacionCommand(sesionActual.UsuarioId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Plan de financiación dado de baja.");
    }
}
