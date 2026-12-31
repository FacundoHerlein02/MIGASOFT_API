using BizCore.Results;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>Una condición de venta.</summary>
public class GetCondicionVentaUseCase(ICondicionVentaRepository condiciones)
{
    public Task<Result<CondicionVenta>> ExecuteAsync(int id, CancellationToken ct) => condiciones.GetByIdAsync(id, ct);
}
