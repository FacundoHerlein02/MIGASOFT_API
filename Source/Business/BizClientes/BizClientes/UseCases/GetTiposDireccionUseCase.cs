using BizClientes.Entities;
using BizClientes.Interfaces;
using BizCore.Results;

namespace BizClientes.UseCases;

/// <summary>Tipos de dirección activos para la ficha del cliente.</summary>
public class GetTiposDireccionUseCase(ICatalogosClienteRepository catalogosRepository)
{
    public async Task<Result<IReadOnlyList<TipoDireccion>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<TipoDireccion>>.Success(await catalogosRepository.GetTiposDireccionAsync(ct));
}
