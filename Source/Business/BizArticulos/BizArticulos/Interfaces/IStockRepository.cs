using BizArticulos.Commands;
using BizArticulos.QueryResults;

namespace BizArticulos.Interfaces;

/// <summary>Escritura del stock y el kardex general.</summary>
public interface IStockRepository
{
    /// <summary>
    /// Escribe una fila de kardex por línea y actualiza el stock de la sucursal: si suma y no hay fila, la crea; si
    /// resta, solo con stock suficiente (UPDATE atómico). Devuelve null si registró todo, o el primer artículo sin stock
    /// (y no escribe el kardex). Debe correr dentro de una transacción: lo que ya actualizó se deshace con ella.
    /// </summary>
    Task<ArticuloSinStock?> RegistrarAsync(int userId, MovimientoStock movimiento, CancellationToken ct);
}
