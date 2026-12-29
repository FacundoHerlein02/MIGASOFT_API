using ApiWeb.Autenticacion;
using ApiWeb.Contracts.ListasPrecio;
using ApiWeb.Extensions;
using ApiWeb.Presenters.ListasPrecio;
using BizListaPrecio.Commands;
using BizListaPrecio.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.ListasPrecio;

/// <summary>Precios de una lista, sin IVA y por unidad base. Cargarlos o cambiarlos no modifica la lista.</summary>
[Route("MIGASOFT/listas-precio/{listaPrecioId:int}/precios")]
[ApiController]
public class PreciosListaController(
    GetPreciosListaUseCase getPreciosListaUseCase,
    AddPreciosUseCase addPreciosUseCase,
    UpdatePreciosUseCase updatePreciosUseCase,
    DeletePrecioUseCase deletePrecioUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve los precios de la lista, ordenados por descripción del artículo.</summary>
    /// <param name="listaPrecioId">Id de la lista.</param>
    /// <param name="q">Opcional: texto a buscar en el código o la descripción del artículo.</param>
    /// <param name="pagina">Número de página, desde 1.</param>
    /// <param name="tamanio">Filas por página (1 a 200).</param>
    [HttpGet(Name = "ListPreciosLista")]
    [RequierePermiso(CodigosPermiso.ListasPrecioVer)]
    public async Task<ActionResult> List([FromRoute] int listaPrecioId, [FromQuery] string? q, CancellationToken ct,
        [FromQuery] int pagina = 1, [FromQuery] int tamanio = 50)
    {
        var resultado = await getPreciosListaUseCase.ExecuteAsync(
            new FiltroPrecios(listaPrecioId, q ?? string.Empty, pagina, tamanio), ct);
        return resultado.ToActionResult(ListaPrecioPresenter.PresentPagina, "Precios encontrados.");
    }

    /// <summary>Carga precios de artículos que todavía no están en la lista. Todo o nada, hasta 200 por pedido.</summary>
    /// <param name="listaPrecioId">Id de la lista.</param>
    [HttpPost(Name = "AddPreciosLista")]
    [RequierePermiso(CodigosPermiso.ListasPrecioModificar)]
    public async Task<ActionResult> Add([FromRoute] int listaPrecioId, [FromBody] AddPreciosRequest request, CancellationToken ct)
    {
        var resultado = await addPreciosUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, listaPrecioId), ct);
        return resultado.ToCreatedResult("ListPreciosLista", _ => new { listaPrecioId }, ListaPrecioPresenter.PresentPrecios, "Precios cargados.");
    }

    /// <summary>Cambia precios ya cargados: solo las filas enviadas. Si otro usuario cambió alguna, no guarda ninguna y dice cuáles.</summary>
    /// <param name="listaPrecioId">Id de la lista.</param>
    [HttpPut(Name = "UpdatePreciosLista")]
    [RequierePermiso(CodigosPermiso.ListasPrecioModificar)]
    public async Task<ActionResult> Update([FromRoute] int listaPrecioId, [FromBody] UpdatePreciosRequest request, CancellationToken ct)
    {
        var resultado = await updatePreciosUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, listaPrecioId), ct);
        return resultado.ToActionResult(ListaPrecioPresenter.PresentPrecios, "Precios actualizados.");
    }

    /// <summary>Quita el precio de un artículo de la lista.</summary>
    /// <param name="listaPrecioId">Id de la lista.</param>
    /// <param name="detalleId">Id de la fila del precio (detalleId en el GET).</param>
    /// <param name="rowVersion">Versión de esa fila en el GET, en base64 y codificada para la URL.</param>
    [HttpDelete("{detalleId:int}", Name = "DeletePrecioLista")]
    [RequierePermiso(CodigosPermiso.ListasPrecioModificar)]
    public async Task<ActionResult> Delete(
        [FromRoute] int listaPrecioId, [FromRoute] int detalleId, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deletePrecioUseCase.ExecuteAsync(
            new BajaPrecioCommand(sesionActual.UsuarioId, listaPrecioId, detalleId, rowVersion ?? []), ct);
        return resultado.ToActionResult("Precio quitado de la lista.");
    }
}
