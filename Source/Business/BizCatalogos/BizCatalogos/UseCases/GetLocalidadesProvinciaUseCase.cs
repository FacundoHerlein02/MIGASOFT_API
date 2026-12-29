using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Localidades de una provincia. Sin localidades = lista vacía. Las inactivas se piden aparte, para administrarlas.</summary>
public class GetLocalidadesProvinciaUseCase(ILocalidadRepository localidadRepository)
{
    public async Task<Result<IReadOnlyList<Localidad>>> ExecuteAsync(int provinciaId, bool incluirInactivas, CancellationToken ct) =>
        Result<IReadOnlyList<Localidad>>.Success(await localidadRepository.GetByProvinciaAsync(provinciaId, incluirInactivas, ct));
}
