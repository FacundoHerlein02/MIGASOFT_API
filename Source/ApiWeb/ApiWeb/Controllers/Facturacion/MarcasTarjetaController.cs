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

/// <summary>ABM de marcas de tarjeta. Consultarlas pide solo el token.</summary>
[Route("MIGASOFT/marcas-tarjeta")]
[ApiController]
public class MarcasTarjetaController(
    GetMarcaTarjetaUseCase getMarcaTarjetaUseCase,
    GetMarcasTarjetaUseCase getMarcasTarjetaUseCase,
    AddMarcaTarjetaUseCase addMarcaTarjetaUseCase,
    UpdateMarcaTarjetaUseCase updateMarcaTarjetaUseCase,
    DeleteMarcaTarjetaUseCase deleteMarcaTarjetaUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve una marca de tarjeta, activa o no.</summary>
    /// <param name="id">Id de la marca.</param>
    [HttpGet("{id:int}", Name = "GetMarcaTarjeta")]
    [Authorize]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getMarcaTarjetaUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(FacturacionPresenter.PresentMarcaTarjeta, "Marca de tarjeta encontrada.");
    }

    /// <summary>Devuelve las marcas de tarjeta, ordenadas por descripción.</summary>
    /// <param name="incluirInactivas">true para traer también las inactivas (para administrarlas). false por defecto.</param>
    [HttpGet(Name = "ListMarcasTarjeta")]
    [Authorize]
    public async Task<ActionResult> List(CancellationToken ct, [FromQuery] bool incluirInactivas = false)
    {
        var resultado = await getMarcasTarjetaUseCase.ExecuteAsync(incluirInactivas, ct);
        return resultado.ToActionResult(FacturacionPresenter.PresentMarcasTarjeta, "Marcas de tarjeta encontradas.");
    }

    /// <summary>Da de alta una marca de tarjeta.</summary>
    [HttpPost(Name = "AddMarcaTarjeta")]
    [RequierePermiso(CodigosPermiso.FinanciacionAlta)]
    public async Task<ActionResult> Add([FromBody] AddMarcaTarjetaRequest request, CancellationToken ct)
    {
        var resultado = await addMarcaTarjetaUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId), ct);
        return resultado.ToCreatedResult(
            "GetMarcaTarjeta", m => new { id = m.Id }, FacturacionPresenter.PresentMarcaTarjeta, "Marca de tarjeta creada.");
    }

    /// <summary>Modifica una marca de tarjeta. Al desactivarla dejan de ofrecerse también sus planes.</summary>
    /// <param name="id">Id de la marca.</param>
    [HttpPut("{id:int}", Name = "UpdateMarcaTarjeta")]
    [RequierePermiso(CodigosPermiso.FinanciacionModificar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdateMarcaTarjetaRequest request, CancellationToken ct)
    {
        var resultado = await updateMarcaTarjetaUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(FacturacionPresenter.PresentMarcaTarjeta, "Marca de tarjeta actualizada.");
    }

    /// <summary>Da de baja (lógica) una marca de tarjeta. No se puede si tiene planes vigentes.</summary>
    /// <param name="id">Id de la marca.</param>
    /// <param name="rowVersion">El rowVersion que vino en el GET, codificado para URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteMarcaTarjeta")]
    [RequierePermiso(CodigosPermiso.FinanciacionBaja)]
    public async Task<ActionResult> Delete([FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deleteMarcaTarjetaUseCase.ExecuteAsync(
            new BajaMarcaTarjetaCommand(sesionActual.UsuarioId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Marca de tarjeta dada de baja.");
    }
}
