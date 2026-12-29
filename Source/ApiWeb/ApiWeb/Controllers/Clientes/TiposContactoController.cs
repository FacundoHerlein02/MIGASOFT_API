using ApiWeb.Extensions;
using ApiWeb.Presenters.Clientes;
using BizClientes.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Clientes;

/// <summary>Catálogo de tipos de contacto de los clientes.</summary>
[Route("MIGASOFT/tipos-contacto")]
[ApiController]
[Authorize]
public class TiposContactoController(GetTiposContactoUseCase getTiposContactoUseCase) : ControllerBase
{
    /// <summary>Devuelve los tipos de contacto activos con su formato, ordenados por descripción.</summary>
    [HttpGet(Name = "ListTiposContacto")]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getTiposContactoUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(CatalogosClientePresenter.PresentTiposContacto, "Tipos de contacto encontrados.");
    }
}
