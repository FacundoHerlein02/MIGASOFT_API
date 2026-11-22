using ApiWeb.Contracts.Envases;
using ApiWeb.Extensions;
using ApiWeb.Responses;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Envases;

[Route("MIGASOFT/[controller]")]
[ApiController]
public class EnvaseKardexController : ControllerBase
{
    private readonly IEnvaseKardexRepository _repositoryEnvaseKardex;  
    private readonly AddMovimientoEnvaseKardexUseCase _addMovimientoUseCase;
    private readonly GetEnvaseKardexMovimientosUseCase<EnvaseKardexMovimientosDTO> _getMovimientosUseCase;
    
    public EnvaseKardexController(IEnvaseKardexRepository kardexRepository,
        AddMovimientoEnvaseKardexUseCase addMovimientoUseCase
        , GetEnvaseKardexMovimientosUseCase<EnvaseKardexMovimientosDTO> getMovimientosUseCase)
    {
        _repositoryEnvaseKardex = kardexRepository;
        _addMovimientoUseCase = addMovimientoUseCase;
        _getMovimientosUseCase = getMovimientosUseCase;
    }

    [HttpGet("getMovimientoKardex/{id}", Name = "GetMovimientoEnvaseKardexByidAsync")]
    public async Task<ActionResult> GetMovimientoEnvaseKardexByidAsync(int id, CancellationToken ct)
    {
        var resultado = await _repositoryEnvaseKardex.GetByIdAsync(id, ct);
        return resultado.ToActionResult("Movimiento encontrado.");
    }

    [HttpGet("getAllMovimientosKardexCliente/{clienteId}", Name = "GetAllMovimientosEnvasesKardexByClienteAsync")]
    public async Task<ActionResult> GetAllMovimientosEnvasesKardexByClienteAsync(int clienteId, CancellationToken ct)
    {
        var envasesKardex = await _repositoryEnvaseKardex.GetByClienteAsync(clienteId, ct);

        return Ok(new ApiResponse<IEnumerable<EnvaseKardex>>()
        {
            IsSuccess = true,
            Message = "Movimientos encontrados.",
            Data = envasesKardex
        });
    }

    [HttpGet("getAllMovimientosKardex/{id}", Name = "GetAllMovimientosEnvasesKardexAsync")]
    public async Task<ActionResult> GetAllMovimientosEnvasesKardexAsync(int id,CancellationToken ct)
    {
        var response = await _getMovimientosUseCase.ExecuteAsync(id, ct);

        return Ok(new ApiResponse<IEnumerable<EnvaseKardexMovimientosDTO>>
        {
            IsSuccess = true,
            Data = response,
            Message = "Éxito al realizar la búsqueda"
        });
    }

    [HttpPost("addMovimientosKardex",Name = "AddMovimientosEnvasesKardexAsync")] 
    public async Task<ActionResult> AddMovimientosEnvasesKardexAsync(AddMovimientosKardexRequest request, CancellationToken ct)
    {
        var resultado = await _addMovimientoUseCase.ExecuteAsync(request.UserId, request.Movimientos, ct);
        return resultado.ToActionResult("Movimiento registrado con éxito.");
    }
}
