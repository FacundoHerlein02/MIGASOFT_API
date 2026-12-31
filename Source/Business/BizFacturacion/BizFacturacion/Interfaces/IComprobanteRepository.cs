using BizCore.Paginacion;
using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Entities;
using BizFacturacion.QueryResults;

namespace BizFacturacion.Interfaces;

/// <summary>Persistencia de los comprobantes de clientes. Solo inserción: un comprobante emitido no se modifica.</summary>
public interface IComprobanteRepository
{
    /// <summary>La venta que ya usó esa clave. null si está libre.</summary>
    Task<FacturaEmitida?> GetPorClaveAsync(Guid claveEmision, CancellationToken ct);

    /// <summary>
    /// Guarda el comprobante de un Documento ya emitido, con sus renglones y pagos. Va dentro de la transacción que emitió
    /// el documento. Si otra venta usó la clave al mismo tiempo → FAC_CLAVE_EMISION_EN_USO.
    /// </summary>
    Task<Result> AddAsync(int userId, Comprobante comprobante, IReadOnlyList<ComprobanteDetalle> renglones,
        IReadOnlyList<ComprobanteMedioPago> pagos, CancellationToken ct);

    /// <summary>Un comprobante completo. null si no existe o el documento no es de un cliente.</summary>
    Task<ComprobanteConsultado?> GetDetalleAsync(int id, CancellationToken ct);

    /// <summary>Del más nuevo al más viejo.</summary>
    Task<Pagina<ComprobanteResumen>> GetPaginaAsync(FiltroComprobantes filtro, CancellationToken ct);
}
