using BizArticulos.QueryResults;

namespace BizArticulos.Interfaces;

/// <summary>Lecturas de validación de un movimiento de stock. Devuelven hechos; el caso de uso decide el error.</summary>
public interface IReferenciasMovimientoStock
{
    /// <summary>El tipo de comprobante vigente (activo y sin baja), o null.</summary>
    Task<TipoMovimientoStock?> GetTipoAsync(int tipoComprobanteId, CancellationToken ct);

    /// <summary>El tipo de comprobante vigente con ese código (ver CodigosTipoComprobante), o null.</summary>
    Task<TipoMovimientoStock?> GetTipoPorCodigoAsync(string codigo, CancellationToken ct);

    /// <summary>true si la sucursal existe y no está dada de baja.</summary>
    Task<bool> ExisteSucursalAsync(int sucursalId, CancellationToken ct);

    /// <summary>Los artículos no borrados de esos Id. Un Id que no vuelve no existe o está dado de baja.</summary>
    Task<IReadOnlyList<ArticuloMovible>> GetArticulosAsync(IReadOnlyCollection<int> articuloIds, CancellationToken ct);
}
