using ApiWeb.Extensions;
using ApiWeb.Presenters.Facturacion;
using BizFacturacion.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Facturacion;

/// <summary>Medios de pago. Es un catálogo de sistema: solo lectura.</summary>
[Route("MIGASOFT/medios-pago")]
[ApiController]
public class MediosPagoController(GetMediosPagoUseCase getMediosPagoUseCase) : ControllerBase
{
    /// <summary>Devuelve los medios de pago activos, ordenados por descripción.</summary>
    [HttpGet(Name = "ListMediosPago")]
    [Authorize]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getMediosPagoUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(FacturacionPresenter.PresentMediosPago, "Medios de pago encontrados.");
    }
}
