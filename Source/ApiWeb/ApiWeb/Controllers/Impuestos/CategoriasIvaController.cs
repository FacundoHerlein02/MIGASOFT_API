using ApiWeb.Extensions;
using ApiWeb.Presenters.Impuestos;
using BizImpuestos.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Impuestos;

/// <summary>Catálogo de categorías de IVA de los clientes.</summary>
[Route("MIGASOFT/categorias-iva")]
[ApiController]
[Authorize]
public class CategoriasIvaController(GetCategoriasIvaUseCase getCategoriasIvaUseCase) : ControllerBase
{
    /// <summary>Devuelve las categorías de IVA vigentes, ordenadas por descripción.</summary>
    [HttpGet(Name = "ListCategoriasIva")]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getCategoriasIvaUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(CategoriaIvaPresenter.PresentLista, "Categorías de IVA encontradas.");
    }
}
