using BizCore.Results;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>Condiciones de venta que se pueden elegir al facturar.</summary>
public class GetCondicionesVentaUseCase(ICondicionVentaRepository condiciones)
{
    public async Task<Result<IReadOnlyList<CondicionVenta>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<CondicionVenta>>.Success(await condiciones.GetAllAsync(ct));
}
