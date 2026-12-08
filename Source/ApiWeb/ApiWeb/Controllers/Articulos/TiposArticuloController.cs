using ApiWeb.Extensions;
using ApiWeb.Presenters.Articulos;
using BizArticulos.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Articulos;

/// <summary>Catálogo de tipos de artículo.</summary>
[Route("MIGASOFT/tipos-articulo")]
[ApiController]
[Authorize]
public class TiposArticuloController(GetTiposArticuloUseCase getTiposArticuloUseCase) : ControllerBase
{
    /// <summary>Devuelve los tipos de artículo vigentes, ordenados por descripción.</summary>
    [HttpGet(Name = "ListTiposArticulo")]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getTiposArticuloUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(CatalogosArticuloPresenter.PresentTipos, "Tipos de artículo encontrados.");
    }
}
