using BizArticulos.QueryResults;

namespace BizArticulos.Interfaces;

/// <summary>Consultas de los documentos de stock.</summary>
public interface IMovimientoStockRepository
{
    /// <summary>Tipos vigentes del grupo de ajustes (los que se cargan a mano), ordenados por descripción.</summary>
    Task<IReadOnlyList<TipoMovimientoStock>> GetTiposAjusteAsync(CancellationToken ct);

    /// <summary>
    /// Un documento de stock (de ajustes o de transferencias) con sus líneas. NotFound si no existe o es de otra familia.
    /// </summary>
    Task<MovimientoStockDetalle?> GetDetalleAsync(int documentoId, CancellationToken ct);
}
