using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Envases;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Envases;
using ApiWeb.Responses;
using BizEnvases.Interfaces;
using BizEnvases.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Envases;

/// <summary>Movimientos de envases (kardex): cada movimiento actualiza el stock y la deuda del cliente.</summary>
[Route("MIGASOFT/envases/movimientos")]
[ApiController]
public class EnvaseKardexController : ControllerBase
{
    private readonly IEnvaseKardexRepository _repositoryEnvaseKardex;
    private readonly AddMovimientoEnvaseKardexUseCase _addMovimientoUseCase;
    private readonly GetEnvaseKardexMovimientosUseCase<EnvaseKardexMovimientosDTO> _getMovimientosUseCase;
    private readonly SesionActual _sesionActual;

    public EnvaseKardexController(IEnvaseKardexRepository kardexRepository,
        AddMovimientoEnvaseKardexUseCase addMovimientoUseCase
        , GetEnvaseKardexMovimientosUseCase<EnvaseKardexMovimientosDTO> getMovimientosUseCase
        , SesionActual sesionActual)
    {
        _repositoryEnvaseKardex = kardexRepository;
        _addMovimientoUseCase = addMovimientoUseCase;
        _getMovimientosUseCase = getMovimientosUseCase;
        _sesionActual = sesionActual;
    }

    /// <summary>Devuelve un movimiento de kardex.</summary>
    /// <param name="id">Id del movimiento.</param>
    [HttpGet("{id:int}", Name = "GetMovimientoEnvase")]
    [RequierePermiso(CodigosPermiso.EnvasesVer)]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await _repositoryEnvaseKardex.GetByIdAsync(id, ct);
        return resultado.ToActionResult(EnvasePresenter.PresentMovimiento, "Movimiento encontrado.");
    }

    /// <summary>Devuelve los movimientos de kardex con el detalle de envase, sucursal y cliente.</summary>
    /// <param name="clienteId">Opcional: solo los movimientos de ese cliente. Sin él, todos.</param>
    [HttpGet(Name = "ListMovimientosEnvases")]
    [RequierePermiso(CodigosPermiso.EnvasesVer)]
    public async Task<ActionResult> List([FromQuery] int? clienteId, CancellationToken ct)
    {
        var response = await _getMovimientosUseCase.ExecuteAsync(clienteId ?? 0, ct);

        return Ok(new ApiResponse<IEnumerable<EnvaseKardexMovimientosDTO>>
        {
            IsSuccess = true,
            Data = response,
            Message = "Éxito al realizar la búsqueda"
        });
    }

    // Recurso anidado bajo el cliente: la ruta absoluta ("/") no lleva el prefijo del controller.
    /// <summary>Devuelve los movimientos de kardex de un cliente, sin el detalle de envase y sucursal.</summary>
    /// <param name="clienteId">Id del cliente.</param>
    [HttpGet("/MIGASOFT/clientes/{clienteId:int}/movimientos-envases", Name = "ListMovimientosEnvasesCliente")]
    [RequierePermiso(CodigosPermiso.EnvasesVer)]
    public async Task<ActionResult> ListByCliente([FromRoute] int clienteId, CancellationToken ct)
    {
        var movimientos = await _repositoryEnvaseKardex.GetByClienteAsync(clienteId, ct);

        return Ok(new ApiResponse<IReadOnlyList<MovimientoKardexDTO>>()
        {
            IsSuccess = true,
            Message = "Movimientos encontrados.",
            Data = EnvasePresenter.PresentMovimientos(movimientos)
        });
    }

    /// <summary>Registra uno o varios movimientos juntos (todos o ninguno). Sin cliente es un ajuste de stock.</summary>
    [HttpPost(Name = "AddMovimientosEnvases")]
    [RequierePermiso(CodigosPermiso.EnvasesMovimientos)]
    public async Task<ActionResult> Add([FromBody] AddMovimientosKardexRequest request, CancellationToken ct)
    {
        var resultado = await _addMovimientoUseCase.ExecuteAsync(_sesionActual.UsuarioId, request.ToEntities(), ct);
        return resultado.ToActionResult("Movimiento registrado con éxito.");
    }
}
