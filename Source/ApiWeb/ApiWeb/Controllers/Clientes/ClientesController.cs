using ApiWeb.Extensions;
using ApiWeb.Responses;
using BizClientes.Entities;
using BizClientes.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Clientes
{
    [Route("MIGASOFT/[controller]")]
    [ApiController]
    public class ClientesController : ControllerBase
    {
        private readonly IGenericBrowseRepository<Cliente> _svClienteBrowse;
        private readonly UpdateClienteUseCase _updateClienteUseCase;
        private readonly AddClienteUseCase _addClienteUseCase;

        public ClientesController(IGenericBrowseRepository<Cliente> svClienteBrowse,
            UpdateClienteUseCase updateClienteUseCase,
            AddClienteUseCase addClienteUseCase) 
        {
            _svClienteBrowse=svClienteBrowse;
            _updateClienteUseCase=updateClienteUseCase;
            _addClienteUseCase = addClienteUseCase;
        }

        [HttpGet("browseClientes",Name = "BrowseByFiledsClientes")]
        public async Task<ActionResult> BrowseByFiledsClientes([FromQuery] string q, [FromQuery] int l,CancellationToken ct)
        {
            if (String.IsNullOrWhiteSpace(q) || q.Length < 2 || l <= 0)
                return BadRequest(new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Error al realizar la búsqueda",
                    Errors = [Errors.Generales.ParametrosInvalidos.ToApiError()]
                });

            var response = await _svClienteBrowse.BrowseAsync(q, l,ct);

            return Ok(new ApiResponse<IEnumerable<Cliente>>()
            {
                IsSuccess = true,
                Data = response,
                Message = "Clientes encontrados."
               
            });
        }

        [HttpPost("addClientes", Name = "AddCliente")]
        public async Task<ActionResult> Add([FromBody] Cliente cliente, CancellationToken ct)
        {            
            var resultado = await _addClienteUseCase.ExecuteAsync(cliente, ct);
            return resultado.ToActionResult("Cliente creado.");
        }

        [HttpPut("{id:int}", Name = "UpdateCliente")]
        public async Task<ActionResult> Update([FromRoute] int id, [FromBody] Cliente cliente, CancellationToken ct)
        {
            cliente.Id = id;
            var resultado = await _updateClienteUseCase.ExecuteAsync(cliente, ct);
            return resultado.ToActionResult("Cliente actualizado.");
        }
    }
}