using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>
/// Cambia el descuento de una condición de venta, lo único que se edita desde la API. Vale para las ventas nuevas: cada
/// comprobante guarda sus importes.
/// </summary>
public class UpdateCondicionVentaUseCase(ICondicionVentaRepository condiciones)
{
    public Task<Result<CondicionVenta>> ExecuteAsync(ModificacionCondicionVentaCommand comando, CancellationToken ct) =>
        condiciones.UpdateDescuentoAsync(comando.UserId, comando.Id, comando.DescuentoPorcentaje, comando.RowVersion, ct);
}
