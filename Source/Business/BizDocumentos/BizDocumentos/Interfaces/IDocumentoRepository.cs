using BizDocumentos.Entities;
using BizDocumentos.QueryResults;

namespace BizDocumentos.Interfaces;

/// <summary>Numeración y alta de documentos. Todo corre dentro de la transacción del que emite.</summary>
public interface IDocumentoRepository
{
    /// <summary>El objeto de numeración por su código, o null si no existe.</summary>
    Task<SecuenciaObjeto?> GetObjetoAsync(string codigo, CancellationToken ct);

    /// <summary>Prefijo de la sucursal. Se lee aunque esté dada de baja: el prefijo es de ella para siempre.</summary>
    Task<string?> GetPrefijoSucursalAsync(int sucursalId, CancellationToken ct);

    /// <summary>
    /// Punto de venta con el que factura la sucursal, o null si no tiene. Queda compartido hasta el fin de la transacción:
    /// otras emisiones lo usan a la vez, pero nadie puede cambiarle el número ni darlo de baja en el medio.
    /// </summary>
    Task<PuntoVentaSucursal?> GetPuntoVentaCompartidoAsync(int sucursalId, CancellationToken ct);

    /// <summary>
    /// El último documento de un tipo en un punto de venta, o null si no hay ninguno. Solo es confiable con el número ya
    /// tomado: antes, otra emisión puede estar agregando uno.
    /// </summary>
    Task<UltimoEmitido?> GetUltimoFiscalAsync(int tipoComprobanteId, short puntoVenta, CancellationToken ct);

    /// <summary>
    /// Busca la serie (o la crea con UltimoNumero 0) y le suma 1 con un UPDATE atómico. La fila queda bloqueada hasta
    /// el fin de la transacción: dos emisiones a la vez nunca toman el mismo número, y si la transacción se deshace
    /// el número vuelve a estar libre. Sin una transacción abierta lanza una excepción: el número se perdería.
    /// </summary>
    Task<NumeroTomado> TomarNumeroAsync(int userId, SerieNumeracion serie, CancellationToken ct);

    /// <summary>
    /// Inserta la cabecera del documento y devuelve su Id, o null si su número ya está usado (la serie está
    /// desincronizada). En ese caso no inserta nada y la transacción sigue viva para que el que emite la deshaga.
    /// </summary>
    Task<int?> InsertarAsync(int userId, Documento documento, CancellationToken ct);
}
