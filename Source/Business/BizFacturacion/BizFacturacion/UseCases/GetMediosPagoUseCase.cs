using BizCore.Results;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>Medios de pago con los que se puede cobrar.</summary>
public class GetMediosPagoUseCase(ITipoMedioPagoRepository mediosPago)
{
    public async Task<Result<IReadOnlyList<TipoMedioPago>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<TipoMedioPago>>.Success(await mediosPago.GetAllAsync(ct));
}
