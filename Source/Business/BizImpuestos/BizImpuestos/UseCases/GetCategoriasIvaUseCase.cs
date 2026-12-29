using BizCore.Results;
using BizImpuestos.Entities;
using BizImpuestos.Interfaces;

namespace BizImpuestos.UseCases;

/// <summary>Categorías de IVA vigentes para asignar a un cliente.</summary>
public class GetCategoriasIvaUseCase(ICategoriaIvaRepository categoriaIvaRepository)
{
    public async Task<Result<IReadOnlyList<CategoriaIVA>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<CategoriaIVA>>.Success(await categoriaIvaRepository.GetVigentesAsync(ct));
}
