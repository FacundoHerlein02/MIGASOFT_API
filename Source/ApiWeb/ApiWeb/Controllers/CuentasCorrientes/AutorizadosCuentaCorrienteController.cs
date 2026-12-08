using ApiWeb.Autenticacion;
using ApiWeb.Contracts.CuentasCorrientes;
using ApiWeb.Extensions;
using ApiWeb.Presenters.CuentasCorrientes;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.CuentasCorrientes;

/// <summary>
/// ABM de las personas autorizadas a comprar con la cuenta corriente de un titular. El autorizado es el deudor de lo
/// que compra y el titular responde por esa deuda. Solo orquesta: las reglas están en los casos de uso.
/// </summary>
[Route("MIGASOFT/cuentas-corrientes/{cuentaId:int}/autorizados")]
[ApiController]
public class AutorizadosCuentaCorrienteController(
    GetAutorizadosCuentaCorrienteUseCase getAutorizadosUseCase,
    GetAutorizadoCuentaCorrienteUseCase getAutorizadoUseCase,
    AddAutorizadoCuentaCorrienteUseCase addAutorizadoUseCase,
    UpdateAutorizadoCuentaCorrienteUseCase updateAutorizadoUseCase,
    DeleteAutorizadoCuentaCorrienteUseCase deleteAutorizadoUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve los autorizados vigentes de la cuenta, con lo que adeuda cada uno.</summary>
    /// <param name="cuentaId">Id de la cuenta corriente.</param>
    [HttpGet(Name = "ListAutorizadosCuentaCorriente")]
    [RequierePermiso(CodigosPermiso.CuentasCorrientesVer)]
    public async Task<ActionResult> List([FromRoute] int cuentaId, CancellationToken ct)
    {
        var resultado = await getAutorizadosUseCase.ExecuteAsync(cuentaId, ct);
        return resultado.ToActionResult(AutorizadoPresenter.PresentLista, "Autorizados de la cuenta corriente.");
    }

    /// <summary>Devuelve un autorizado de la cuenta, con lo que adeuda.</summary>
    /// <param name="cuentaId">Id de la cuenta corriente.</param>
    /// <param name="id">Id del autorizado (no el del cliente).</param>
    [HttpGet("{id:int}", Name = "GetAutorizadoCuentaCorriente")]
    [RequierePermiso(CodigosPermiso.CuentasCorrientesVer)]
    public async Task<ActionResult> Get([FromRoute] int cuentaId, [FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getAutorizadoUseCase.ExecuteAsync(cuentaId, id, ct);
        return resultado.ToActionResult(AutorizadoPresenter.Present, "Autorizado encontrado.");
    }

    /// <summary>Autoriza a un cliente a comprar con la cuenta. No puede ser el titular ni estar ya autorizado.</summary>
    /// <param name="cuentaId">Id de la cuenta corriente.</param>
    [HttpPost(Name = "AddAutorizadoCuentaCorriente")]
    [RequierePermiso(CodigosPermiso.CuentasCorrientesAlta)]
    public async Task<ActionResult> Add([FromRoute] int cuentaId, [FromBody] AddAutorizadoRequest request, CancellationToken ct)
    {
        var resultado = await addAutorizadoUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, cuentaId), ct);
        return resultado.ToCreatedResult("GetAutorizadoCuentaCorriente", a => new { cuentaId = a.CuentaCorrienteId, id = a.Id },
            AutorizadoPresenter.Present, "Autorizado agregado a la cuenta corriente.");
    }

    /// <summary>Modifica las observaciones de un autorizado o lo suspende (activo = false), aunque tenga deuda.</summary>
    /// <param name="cuentaId">Id de la cuenta corriente.</param>
    /// <param name="id">Id del autorizado.</param>
    [HttpPut("{id:int}", Name = "UpdateAutorizadoCuentaCorriente")]
    [RequierePermiso(CodigosPermiso.CuentasCorrientesModificar)]
    public async Task<ActionResult> Update(
        [FromRoute] int cuentaId, [FromRoute] int id, [FromBody] UpdateAutorizadoRequest request, CancellationToken ct)
    {
        var resultado = await updateAutorizadoUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, cuentaId, id), ct);
        return resultado.ToActionResult(AutorizadoPresenter.Present, "Autorizado actualizado.");
    }

    /// <summary>Desvincula (baja lógica) a un autorizado de la cuenta. No se puede mientras tenga deuda propia en la cuenta.</summary>
    /// <param name="cuentaId">Id de la cuenta corriente.</param>
    /// <param name="id">Id del autorizado.</param>
    /// <param name="rowVersion">Versión que vino en el GET, en base64 y codificada para la URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteAutorizadoCuentaCorriente")]
    [RequierePermiso(CodigosPermiso.CuentasCorrientesBaja)]
    public async Task<ActionResult> Delete(
        [FromRoute] int cuentaId, [FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deleteAutorizadoUseCase.ExecuteAsync(
            new BajaAutorizadoCommand(sesionActual.UsuarioId, cuentaId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Autorizado desvinculado de la cuenta corriente.");
    }
}
