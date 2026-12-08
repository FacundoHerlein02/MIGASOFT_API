using ApiWeb.Extensions;
using ApiWeb.Presenters.Articulos;
using BizArticulos.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Articulos;

/// <summary>Catálogo de unidades de medida de los artículos.</summary>
[Route("MIGASOFT/unidades-medida")]
[ApiController]
[Authorize]
public class UnidadesMedidaController(GetUnidadesMedidaUseCase getUnidadesMedidaUseCase) : ControllerBase
{
    /// <summary>Devuelve las unidades de medida vigentes, ordenadas por descripción.</summary>
    [HttpGet(Name = "ListUnidadesMedida")]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getUnidadesMedidaUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(CatalogosArticuloPresenter.PresentUnidades, "Unidades de medida encontradas.");
    }
}
