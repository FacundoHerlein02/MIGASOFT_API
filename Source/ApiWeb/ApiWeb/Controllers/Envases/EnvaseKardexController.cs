using ApiWeb.Contracts.Envases;
using ApiWeb.Extensions;
using ApiWeb.Responses;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using BizEnvases.UseCases;
using DCEnvases.DTO;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Envases
{
    [Route("MIGASOFT/[controller]")]
    [ApiController]
    public class EnvaseKardexController : ControllerBase
    {
        private readonly IEnvaseKardexRepository _repositoryEnvaseKardex;  
        private readonly AddMovimientoEnvaseKardexUseCase<EnvaseKardex> _kardexUseCase;
        private readonly IEnvasesPresenter<EnvaseKardexMovimientosQueryResult, EnvaseKardexMovimientosDTO> _presenter;
        public EnvaseKardexController(IEnvaseKardexRepository kardexRepository,
            AddMovimientoEnvaseKardexUseCase<EnvaseKardex> kardexUseCase
            ,IEnvasesPresenter<EnvaseKardexMovimientosQueryResult, EnvaseKardexMovimientosDTO> presenter)
        {
            _repositoryEnvaseKardex = kardexRepository;            
            _kardexUseCase = kardexUseCase;
            _presenter = presenter;
        }

        [HttpGet("getMovimientoKardex/{id}", Name = "GetMovimientoEnvaseKardexByidAsync")]
        public async Task<ActionResult> GetMovimientoEnvaseKardexByidAsync(int id, CancellationToken ct)
        {
            var resultado = await _repositoryEnvaseKardex.GetByIdAsync(id, ct);
            return resultado.ToActionResult("Movimiento encontrado.");
        }

        [HttpGet("getAllMovimientosKardexCliente/{idCliente}", Name = "GetAllMovimientosEnvasesKardexByClienteAsync")]
        public async Task<ActionResult> GetAllMovimientosEnvasesKardexByClienteAsync(int idCliente, CancellationToken ct)
        {
            var envasesKardex = await _repositoryEnvaseKardex.GetByClienteAsync(idCliente, ct);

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
            var useCase = new GetEnvaseKardexMovimientosUseCase<EnvaseKardexMovimientosDTO>(_repositoryEnvaseKardex, _presenter);
            var response = await useCase.ExecuteAsync(id,ct);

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
            var resultado = await _kardexUseCase.ExecuteAsync(request.UserId, request.Movimientos, ct);
            return resultado.ToActionResult("Movimiento registrado con éxito.");
        }
    }
}
