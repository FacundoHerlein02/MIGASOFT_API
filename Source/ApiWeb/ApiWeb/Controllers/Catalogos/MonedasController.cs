using ApiWeb.Extensions;
using ApiWeb.Presenters.Catalogos;
using BizCatalogos.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Catalogos;

/// <summary>Catálogo de monedas.</summary>
[Route("MIGASOFT/monedas")]
[ApiController]
[Authorize]
public class MonedasController(GetMonedasUseCase getMonedasUseCase) : ControllerBase
{
    /// <summary>Devuelve las monedas activas, ordenadas por código.</summary>
    [HttpGet(Name = "ListMonedas")]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getMonedasUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(CatalogosPresenter.PresentMonedas, "Monedas encontradas.");
    }
}
