using BizFacturacion.Entities;

namespace BizFacturacion.Interfaces;

/// <summary>Lectura de los medios de pago. Se cargan por script.</summary>
public interface ITipoMedioPagoRepository
{
    /// <summary>Medios de pago activos, ordenados por descripción.</summary>
    Task<IReadOnlyList<TipoMedioPago>> GetAllAsync(CancellationToken ct);
}
