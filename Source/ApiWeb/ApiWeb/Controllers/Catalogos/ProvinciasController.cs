using ApiWeb.Extensions;
using ApiWeb.Presenters.Catalogos;
using BizCatalogos.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Catalogos;

/// <summary>Catálogo de provincias.</summary>
[Route("MIGASOFT/provincias")]
[ApiController]
[Authorize]
public class ProvinciasController(GetProvinciasUseCase getProvinciasUseCase) : ControllerBase
{
    /// <summary>Devuelve las provincias activas, ordenadas por nombre.</summary>
    [HttpGet(Name = "ListProvincias")]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getProvinciasUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(CatalogosPresenter.PresentProvincias, "Provincias encontradas.");
    }
}
