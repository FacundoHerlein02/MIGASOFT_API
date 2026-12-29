using ApiWeb.Extensions;
using ApiWeb.Presenters.Clientes;
using BizClientes.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Clientes;

/// <summary>Catálogo de tipos de dirección de los clientes.</summary>
[Route("MIGASOFT/tipos-direccion")]
[ApiController]
[Authorize]
public class TiposDireccionController(GetTiposDireccionUseCase getTiposDireccionUseCase) : ControllerBase
{
    /// <summary>Devuelve los tipos de dirección activos, ordenados por descripción.</summary>
    [HttpGet(Name = "ListTiposDireccion")]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getTiposDireccionUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(CatalogosClientePresenter.PresentTiposDireccion, "Tipos de dirección encontrados.");
    }
}
