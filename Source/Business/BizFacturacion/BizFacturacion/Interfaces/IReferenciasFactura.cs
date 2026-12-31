using BizFacturacion.QueryResults;

namespace BizFacturacion.Interfaces;

/// <summary>
/// Lecturas para armar una factura. Devuelven hechos; qué error corresponde lo decide el caso de uso. Un registro dado de
/// baja cuenta como inexistente.
/// </summary>
public interface IReferenciasFactura
{
    /// <summary>La sucursal. null si no existe.</summary>
    Task<SucursalVenta?> GetSucursalAsync(int sucursalId, CancellationToken ct);

    /// <summary>El cliente, activo o no. null si no existe.</summary>
    Task<ClienteVenta?> GetClienteAsync(int clienteId, CancellationToken ct);

    /// <summary>Los artículos pedidos, activos o no. El que no existe no viene.</summary>
    Task<IReadOnlyList<ArticuloVenta>> GetArticulosAsync(IReadOnlyCollection<int> articuloIds, CancellationToken ct);

    /// <summary>Id de una moneda vigente por su código. null si falta la semilla.</summary>
    Task<int?> GetMonedaIdAsync(string codigo, CancellationToken ct);

    /// <summary>Id de un tipo de comprobante vigente por su código. null si falta la semilla.</summary>
    Task<int?> GetTipoComprobanteIdAsync(string codigo, CancellationToken ct);
}
