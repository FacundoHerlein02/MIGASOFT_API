using BizCore.Results;
using BizImpuestos.Entities;
using BizImpuestos.Interfaces;

namespace BizImpuestos.UseCases;

/// <summary>Alícuotas de IVA vigentes para asignar a un artículo.</summary>
public class GetAlicuotasIvaUseCase(IAlicuotaIvaRepository alicuotaIvaRepository)
{
    public async Task<Result<IReadOnlyList<AlicuotaIVA>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<AlicuotaIVA>>.Success(await alicuotaIvaRepository.GetVigentesAsync(ct));
}
