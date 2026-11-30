using ApiWeb.Contracts.CuentasCorrientes;
using ApiWeb.Extensions;
using ApiWeb.Presenters.CuentasCorrientes;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.CuentasCorrientes;

/// <summary>ABM de las cuentas corrientes de clientes. Solo orquesta: las reglas están en los casos de uso.</summary>
[Route("MIGASOFT/cuentas-corrientes")]
[ApiController]
public class CuentasCorrientesController(
    GetCuentaCorrienteUseCase getCuentaCorrienteUseCase,
    GetCuentasCorrientesClienteUseCase getCuentasCorrientesClienteUseCase,
    BrowseCuentasCorrientesUseCase browseCuentasCorrientesUseCase,
    BuscarClientesSinCuentaUseCase buscarClientesSinCuentaUseCase,
    AddCuentaCorrienteUseCase addCuentaCorrienteUseCase,
    UpdateCuentaCorrienteUseCase updateCuentaCorrienteUseCase,
    DeleteCuentaCorrienteUseCase deleteCuentaCorrienteUseCase) : ControllerBase
{
    /// <summary>Devuelve una cuenta corriente.</summary>
    /// <param name="id">Id de la cuenta corriente.</param>
    [HttpGet("{id:int}", Name = "GetCuentaCorriente")]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getCuentaCorrienteUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(CuentaCorrientePresenter.Present, "Cuenta corriente encontrada.");
    }

    // Recurso anidado bajo el cliente: la ruta absoluta ("/") no lleva el prefijo del controller.
    /// <summary>Devuelve las cuentas corrientes vigentes de un cliente.</summary>
    /// <param name="clienteId">Id del cliente titular.</param>
    [HttpGet("/MIGASOFT/clientes/{clienteId:int}/cuentas-corrientes", Name = "ListCuentasCorrientesCliente")]
    public async Task<ActionResult> ListByCliente([FromRoute] int clienteId, CancellationToken ct)
    {
        var resultado = await getCuentasCorrientesClienteUseCase.ExecuteAsync(clienteId, ct);
        return resultado.ToActionResult(CuentaCorrientePresenter.PresentLista, "Cuentas corrientes del cliente.");
    }

    /// <summary>Busca cuentas corrientes por datos del titular.</summary>
    /// <param name="q">Código, razón social o CUIT del titular.</param>
    /// <param name="limite">Cantidad máxima de resultados.</param>
    /// <param name="monedaId">Opcional: solo cuentas en esa moneda.</param>
    [HttpGet("buscar", Name = "SearchCuentasCorrientes")]
    public async Task<ActionResult> Search(
        [FromQuery] string? q, [FromQuery] int limite, [FromQuery] int? monedaId, CancellationToken ct)
    {
        var resultado = await browseCuentasCorrientesUseCase.ExecuteAsync(
            new BusquedaCuentasCorrientesCommand(q ?? string.Empty, limite, monedaId), ct);
        return resultado.ToActionResult(CuentaCorrientePresenter.PresentLista, "Cuentas corrientes encontradas.");
    }

    /// <summary>Busca clientes sin cuenta en la moneda elegida: alimenta el selector de titular del alta.</summary>
    /// <param name="monedaId">Moneda de la cuenta a crear.</param>
    /// <param name="q">Texto a buscar del cliente.</param>
    /// <param name="limite">Cantidad máxima de resultados.</param>
    [HttpGet("clientes-sin-cuenta", Name = "SearchClientesSinCuentaCorriente")]
    public async Task<ActionResult> SearchClientesSinCuenta(
        [FromQuery] int monedaId, [FromQuery] string? q, [FromQuery] int limite, CancellationToken ct)
    {
        var resultado = await buscarClientesSinCuentaUseCase.ExecuteAsync(
            new BusquedaClientesSinCuentaCommand(monedaId, q ?? string.Empty, limite), ct);
        return resultado.ToActionResult(CuentaCorrientePresenter.PresentClientes, "Clientes sin cuenta corriente.");
    }

    /// <summary>Da de alta una cuenta corriente para un cliente.</summary>
    [HttpPost(Name = "AddCuentaCorriente")]
    public async Task<ActionResult> Add([FromBody] AddCuentaCorrienteRequest request, CancellationToken ct)
    {
        var resultado = await addCuentaCorrienteUseCase.ExecuteAsync(request.ToCommand(), ct);
        return resultado.ToCreatedResult("GetCuentaCorriente", c => new { id = c.Id },
            CuentaCorrientePresenter.Present, "Cuenta corriente creada.");
    }

    /// <summary>Modifica una cuenta corriente.</summary>
    /// <param name="id">Id de la cuenta corriente.</param>
    [HttpPut("{id:int}", Name = "UpdateCuentaCorriente")]
    public async Task<ActionResult> Update(
        [FromRoute] int id, [FromBody] UpdateCuentaCorrienteRequest request, CancellationToken ct)
    {
        var resultado = await updateCuentaCorrienteUseCase.ExecuteAsync(request.ToCommand(id), ct);
        return resultado.ToActionResult(CuentaCorrientePresenter.Present, "Cuenta corriente actualizada.");
    }

    /// <summary>Da de baja (lógica) una cuenta corriente. No se puede si tiene deuda pendiente.</summary>
    /// <param name="id">Id de la cuenta corriente.</param>
    /// <param name="userId">Usuario que da de baja.</param>
    /// <param name="rowVersion">Versión que vino en el GET, en base64 y codificada para la URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteCuentaCorriente")]
    public async Task<ActionResult> Delete(
        [FromRoute] int id, [FromQuery] int userId, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deleteCuentaCorrienteUseCase.ExecuteAsync(
            new BajaCuentaCorrienteCommand(userId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Cuenta corriente dada de baja.");
    }
}
