using BizArticulos.QueryResults;

namespace BizArticulos.Interfaces;

/// <summary>
/// Lecturas de validación de los casos de uso de artículos. Devuelven hechos; qué error corresponde lo decide el caso de uso.
/// Un registro dado de baja cuenta como inexistente.
/// </summary>
public interface IReferenciasArticulo
{
    /// <summary>Hay otro artículo vigente con ese código. excluirArticuloId deja afuera al propio artículo en una modificación.</summary>
    Task<bool> ExisteCodigoAsync(string codigo, int? excluirArticuloId, CancellationToken ct);

    /// <summary>De los códigos de barras pedidos, los que ya usa otro artículo vigente.</summary>
    Task<IReadOnlyList<string>> BuscarCodigosEnUsoAsync(IReadOnlyList<string> codigos, int? excluirArticuloId, CancellationToken ct);

    /// <summary>
    /// Tipo, unidad de medida y alícuota que no existen o no están vigentes. Un parámetro null no se valida
    /// (en la modificación solo se valida lo que cambió).
    /// </summary>
    Task<IReadOnlyList<ReferenciaInexistente>> BuscarInexistentesAsync(
        string? articuloTipoId, int? unidadMedidaId, int? alicuotaIvaId, CancellationToken ct);

    /// <summary>Porcentaje de una alícuota de IVA vigente. null si no existe.</summary>
    Task<decimal?> GetPorcentajeAlicuotaAsync(int alicuotaIvaId, CancellationToken ct);

    /// <summary>true si el artículo tiene stock en alguna sucursal vigente.</summary>
    Task<bool> TieneStockAsync(int articuloId, CancellationToken ct);

    /// <summary>true si el artículo tiene algún movimiento en el kardex.</summary>
    Task<bool> TieneMovimientosAsync(int articuloId, CancellationToken ct);
}
