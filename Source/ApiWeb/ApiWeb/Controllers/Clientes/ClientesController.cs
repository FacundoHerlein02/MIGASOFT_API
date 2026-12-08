using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Clientes;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Clientes;
using ApiWeb.Responses;
using BizClientes.Commands;
using BizClientes.Entities;
using BizClientes.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Clientes;

/// <summary>Ficha del cliente: alta, consulta, búsqueda, modificación y baja.</summary>
[Route("MIGASOFT/clientes")]
[ApiController]
public class ClientesController : ControllerBase
{
    private readonly IGenericBrowseRepository<Cliente> _svClienteBrowse;
    private readonly UpdateClienteUseCase _updateClienteUseCase;
    private readonly AddClienteUseCase _addClienteUseCase;
    private readonly DeleteClienteUseCase _deleteClienteUseCase;
    private readonly GetClienteUseCase _getClienteUseCase;
    private readonly SesionActual _sesionActual;

    public ClientesController(IGenericBrowseRepository<Cliente> svClienteBrowse,
        UpdateClienteUseCase updateClienteUseCase,
        AddClienteUseCase addClienteUseCase,
        DeleteClienteUseCase deleteClienteUseCase,
        GetClienteUseCase getClienteUseCase,
        SesionActual sesionActual)
    {
        _svClienteBrowse = svClienteBrowse;
        _updateClienteUseCase = updateClienteUseCase;
        _addClienteUseCase = addClienteUseCase;
        _deleteClienteUseCase = deleteClienteUseCase;
        _getClienteUseCase = getClienteUseCase;
        _sesionActual = sesionActual;
    }

    /// <summary>Devuelve la ficha completa de un cliente: direcciones, contactos y cuentas corrientes.</summary>
    /// <param name="id">Id del cliente.</param>
    [HttpGet("{id:int}", Name = "GetCliente")]
    [RequierePermiso(CodigosPermiso.ClientesVer)]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await _getClienteUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(ClienteDetallePresenter.Present, "Cliente encontrado.");
    }

    /// <summary>Busca clientes vigentes por razón social o CUIT.</summary>
    /// <param name="q">Texto a buscar, de 2 caracteres o más.</param>
    /// <param name="limite">Cantidad máxima de resultados (mayor a 0).</param>
    [HttpGet("buscar", Name = "SearchClientes")]
    [RequierePermiso(CodigosPermiso.ClientesVer)]
    public async Task<ActionResult> Search([FromQuery] string q, [FromQuery] int limite, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2 || limite <= 0)
            return BadRequest(new ApiResponse<object>
            {
                IsSuccess = false,
                Message = "Error al realizar la búsqueda",
                Errors = [Errors.Generales.ParametrosInvalidos.ToApiError()]
            });

        var response = await _svClienteBrowse.BrowseAsync(q, limite, ct);

        return Ok(new ApiResponse<IEnumerable<Cliente>>()
        {
            IsSuccess = true,
            Data = response,
            Message = "Clientes encontrados."
        });
    }

    /// <summary>Da de alta un cliente con sus direcciones y contactos, y le crea su cuenta corriente.</summary>
    [HttpPost(Name = "AddCliente")]
    [RequierePermiso(CodigosPermiso.ClientesAlta)]
    public async Task<ActionResult> Add([FromBody] AddClienteRequest request, CancellationToken ct)
    {
        var resultado = await _addClienteUseCase.ExecuteAsync(request.ToCommand(_sesionActual.UsuarioId), ct);
        return resultado.ToCreatedResult("GetCliente", c => new { id = c.Id }, c => c, "Cliente creado.");
    }

    /// <summary>Modifica un cliente. Recibe el estado final: hijos con Id se modifican, sin Id se agregan y los que faltan se dan de baja.</summary>
    /// <param name="id">Id del cliente.</param>
    [HttpPut("{id:int}", Name = "UpdateCliente")]
    [RequierePermiso(CodigosPermiso.ClientesModificar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdateClienteRequest request, CancellationToken ct)
    {
        var resultado = await _updateClienteUseCase.ExecuteAsync(request.ToCommand(_sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(ClienteDetallePresenter.Present, "Cliente actualizado.");
    }

    /// <summary>Da de baja (lógica) un cliente. No se puede si adeuda envases o tiene deuda en cuenta corriente.</summary>
    /// <param name="id">Id del cliente.</param>
    /// <param name="rowVersion">Versión que vino en el GET, en base64 y codificada para la URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteCliente")]
    [RequierePermiso(CodigosPermiso.ClientesBaja)]
    public async Task<ActionResult> Delete(
        [FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await _deleteClienteUseCase.ExecuteAsync(new BajaClienteCommand(_sesionActual.UsuarioId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Cliente dado de baja.");
    }
}
