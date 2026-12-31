using BizCore.Results;
using BizFacturacion.Entities;

namespace BizFacturacion.Interfaces;

/// <summary>Persistencia de las condiciones de venta. No tiene alta ni baja: se cargan por script.</summary>
public interface ICondicionVentaRepository
{
    /// <summary>Condiciones activas, ordenadas por descripción.</summary>
    Task<IReadOnlyList<CondicionVenta>> GetAllAsync(CancellationToken ct);

    /// <summary>Una condición sin baja, activa o no. Si no existe → FAC_CONDICION_VENTA_NO_ENCONTRADA.</summary>
    Task<Result<CondicionVenta>> GetByIdAsync(int id, CancellationToken ct);

    /// <summary>
    /// Guarda solo el descuento y devuelve la condición. Si no existe → FAC_CONDICION_VENTA_NO_ENCONTRADA; otra versión →
    /// GEN_REGISTRO_MODIFICADO.
    /// </summary>
    Task<Result<CondicionVenta>> UpdateDescuentoAsync(int userId, int id, decimal descuentoPorcentaje, byte[] rowVersion, CancellationToken ct);
}
