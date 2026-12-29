using ApiWeb.Autenticacion;
using ApiWeb.Contracts.ListasPrecio;
using ApiWeb.Extensions;
using ApiWeb.Presenters.ListasPrecio;
using BizListaPrecio.Commands;
using BizListaPrecio.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.ListasPrecio;

/// <summary>Las listas de precio de un cliente y el precio que paga por cada artículo.</summary>
[Route("MIGASOFT/clientes/{clienteId:int}")]
[ApiController]
public class PreciosClienteController(
    GetListasClienteUseCase getListasClienteUseCase,
    AddListaClienteUseCase addListaClienteUseCase,
    DeleteListaClienteUseCase deleteListaClienteUseCase,
    ResolvedorPrecios resolvedorPrecios,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve las listas de precio que el cliente puede usar.</summary>
    /// <param name="clienteId">Id del cliente.</param>
    /// <param name="incluirInactivas">true para traer también las asignadas que hoy están inactivas. false por defecto.</param>
    [HttpGet("listas-precio", Name = "ListListasPrecioCliente")]
    [RequierePermiso(CodigosPermiso.ListasPrecioVer)]
    public async Task<ActionResult> ListListas([FromRoute] int clienteId, CancellationToken ct, [FromQuery] bool incluirInactivas = false)
    {
        var resultado = await getListasClienteUseCase.ExecuteAsync(clienteId, incluirInactivas, ct);
        return resultado.ToActionResult(ListaPrecioPresenter.PresentListas, "Listas del cliente encontradas.");
    }

    /// <summary>Asigna una lista de precios activa a un cliente. Puede tener varias.</summary>
    /// <param name="clienteId">Id del cliente.</param>
    [HttpPost("listas-precio", Name = "AddListaPrecioCliente")]
    [RequierePermiso(CodigosPermiso.ListasPrecioModificar)]
    public async Task<ActionResult> AddLista([FromRoute] int clienteId, [FromBody] AddListaClienteRequest request, CancellationToken ct)
    {
        var resultado = await addListaClienteUseCase.ExecuteAsync(
            new ListaClienteCommand(sesionActual.UsuarioId, clienteId, request.ListaPrecioId), ct);
        return resultado.ToCreatedResult("ListListasPrecioCliente", _ => new { clienteId }, ListaPrecioPresenter.Present, "Lista asignada al cliente.");
    }

    /// <summary>Le quita una lista de precios a un cliente.</summary>
    /// <param name="clienteId">Id del cliente.</param>
    /// <param name="listaPrecioId">Id de la lista.</param>
    [HttpDelete("listas-precio/{listaPrecioId:int}", Name = "DeleteListaPrecioCliente")]
    [RequierePermiso(CodigosPermiso.ListasPrecioModificar)]
    public async Task<ActionResult> DeleteLista([FromRoute] int clienteId, [FromRoute] int listaPrecioId, CancellationToken ct)
    {
        var resultado = await deleteListaClienteUseCase.ExecuteAsync(
            new ListaClienteCommand(sesionActual.UsuarioId, clienteId, listaPrecioId), ct);
        return resultado.ToActionResult("Lista quitada al cliente.");
    }

    /// <summary>
    /// Devuelve qué precio sin IVA paga el cliente por cada artículo: el de su lista o, si no está ahí, el de la predeterminada
    /// de la moneda. Si alguno no tiene precio, responde 422 y dice cuáles.
    /// </summary>
    /// <param name="clienteId">Id del cliente.</param>
    /// <param name="articuloId">Artículos a consultar. Se repite el parámetro por cada uno, hasta 200.</param>
    /// <param name="monedaId">Moneda de la venta.</param>
    /// <param name="listaPrecioId">Lista elegida entre las del cliente. Solo es obligatoria si tiene varias en esa moneda.</param>
    [HttpGet("precios", Name = "ListPreciosCliente")]
    [RequierePermiso(CodigosPermiso.ListasPrecioVer)]
    public async Task<ActionResult> ListPrecios([FromRoute] int clienteId, [FromQuery] int[] articuloId, [FromQuery] int monedaId,
        [FromQuery] int? listaPrecioId, CancellationToken ct)
    {
        var resultado = await resolvedorPrecios.ExecuteAsync(new ConsultaPreciosCliente(clienteId, monedaId, listaPrecioId, articuloId), ct);
        return resultado.ToActionResult(ListaPrecioPresenter.PresentPreciosCliente, "Precios encontrados.");
    }
}
