using ApiWeb.Autenticacion;
using ApiWeb.Contracts.ListasPrecio;
using ApiWeb.Extensions;
using ApiWeb.Presenters.ListasPrecio;
using BizListaPrecio.Commands;
using BizListaPrecio.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.ListasPrecio;

/// <summary>ABM de listas de precio. Sus precios se administran en los endpoints de precios.</summary>
[Route("MIGASOFT/listas-precio")]
[ApiController]
public class ListasPrecioController(
    GetListasPrecioUseCase getListasPrecioUseCase,
    GetListaPrecioUseCase getListaPrecioUseCase,
    AddListaPrecioUseCase addListaPrecioUseCase,
    UpdateListaPrecioUseCase updateListaPrecioUseCase,
    DeleteListaPrecioUseCase deleteListaPrecioUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve las listas de precio, ordenadas por código y sin sus precios.</summary>
    /// <param name="incluirInactivas">true para traer también las inactivas (para administrarlas). false por defecto.</param>
    [HttpGet(Name = "ListListasPrecio")]
    [RequierePermiso(CodigosPermiso.ListasPrecioVer)]
    public async Task<ActionResult> List(CancellationToken ct, [FromQuery] bool incluirInactivas = false)
    {
        var resultado = await getListasPrecioUseCase.ExecuteAsync(incluirInactivas, ct);
        return resultado.ToActionResult(ListaPrecioPresenter.PresentListas, "Listas de precio encontradas.");
    }

    /// <summary>Devuelve una lista de precios, activa o no, sin sus precios.</summary>
    /// <param name="id">Id de la lista.</param>
    [HttpGet("{id:int}", Name = "GetListaPrecio")]
    [RequierePermiso(CodigosPermiso.ListasPrecioVer)]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getListaPrecioUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(ListaPrecioPresenter.Present, "Lista de precios encontrada.");
    }

    /// <summary>Da de alta una lista de precios. Si nace predeterminada, reemplaza a la que lo era en su moneda.</summary>
    [HttpPost(Name = "AddListaPrecio")]
    [RequierePermiso(CodigosPermiso.ListasPrecioAlta)]
    public async Task<ActionResult> Add([FromBody] AddListaPrecioRequest request, CancellationToken ct)
    {
        var resultado = await addListaPrecioUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId), ct);
        return resultado.ToCreatedResult("GetListaPrecio", l => new { id = l.Id }, ListaPrecioPresenter.Present, "Lista de precios creada.");
    }

    /// <summary>Modifica una lista de precios. La moneda no cambia. Marcarla predeterminada reemplaza a la que lo era en su moneda.</summary>
    /// <param name="id">Id de la lista.</param>
    [HttpPut("{id:int}", Name = "UpdateListaPrecio")]
    [RequierePermiso(CodigosPermiso.ListasPrecioModificar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdateListaPrecioRequest request, CancellationToken ct)
    {
        var resultado = await updateListaPrecioUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(ListaPrecioPresenter.Present, "Lista de precios actualizada.");
    }

    /// <summary>Da de baja (lógica) una lista. No se puede si es la predeterminada o si la tiene algún cliente.</summary>
    /// <param name="id">Id de la lista.</param>
    /// <param name="rowVersion">Versión que vino en el GET, en base64 y codificada para la URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteListaPrecio")]
    [RequierePermiso(CodigosPermiso.ListasPrecioBaja)]
    public async Task<ActionResult> Delete([FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deleteListaPrecioUseCase.ExecuteAsync(
            new BajaListaPrecioCommand(sesionActual.UsuarioId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Lista de precios dada de baja.");
    }
}
