using BizClientes.Entities;
using BizClientes.Interfaces;
using BizCore.Results;

namespace BizClientes.UseCases;

/// <summary>Tipos de contacto activos para la ficha del cliente, con el formato que valida su valor.</summary>
public class GetTiposContactoUseCase(ICatalogosClienteRepository catalogosRepository)
{
    public async Task<Result<IReadOnlyList<TipoContacto>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<TipoContacto>>.Success(await catalogosRepository.GetTiposContactoAsync(ct));
}
