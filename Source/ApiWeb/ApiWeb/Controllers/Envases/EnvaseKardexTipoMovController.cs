using ApiWeb.Extensions;
using ApiWeb.Responses;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Envases
{
    [Route("MIGASOFT/[controller]")]
    [ApiController]
    public class EnvaseKardexTipoMovController : ControllerBase
    {
        private readonly IReadOnlyRepository<EnvaseKardexTipoMov,string> _readOnlyRepository;
        public EnvaseKardexTipoMovController(IReadOnlyRepository<EnvaseKardexTipoMov,string> readOnlyRepository)
        {
            _readOnlyRepository = readOnlyRepository;
        }

        [HttpGet("GetEnvaseKardexTipoMov/{id}",Name = "GetEnvaseKardexTipoMovByIdAsync")]
        public async Task<ActionResult> GetEnvaseKardexTipoMovByIdAsync(string id, CancellationToken ct)
        {
            var resultado = await _readOnlyRepository.GetByIdAsync(id,ct);
            return resultado.ToActionResult("Tipo de movimiento encontrado.");           
        }

        [HttpGet("GetAllEnvasesKardexTiposMovs", Name = "GetAllEnvaseKardexTiposMovsAsync")]
        public async Task<ActionResult> GetAllEnvaseKardexTiposMovsAsync(CancellationToken ct)
        {
            var tiposMovsKardex = await _readOnlyRepository.GetAllAsync(ct);

            return Ok(new ApiResponse<IEnumerable<EnvaseKardexTipoMov>>
            {
                IsSuccess = true,
                Data = tiposMovsKardex,
                Message = "Tipos de movimientos encontrados."
            });
        }

    }
}
