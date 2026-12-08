using ApiWeb.Extensions;
using ApiWeb.Presenters.Impuestos;
using BizImpuestos.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Impuestos;

/// <summary>Catálogo de alícuotas de IVA.</summary>
[Route("MIGASOFT/alicuotas-iva")]
[ApiController]
[Authorize]
public class AlicuotasIvaController(GetAlicuotasIvaUseCase getAlicuotasIvaUseCase) : ControllerBase
{
    /// <summary>Devuelve las alícuotas de IVA vigentes, ordenadas por porcentaje.</summary>
    [HttpGet(Name = "ListAlicuotasIva")]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getAlicuotasIvaUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(AlicuotaIvaPresenter.PresentLista, "Alícuotas de IVA encontradas.");
    }
}
