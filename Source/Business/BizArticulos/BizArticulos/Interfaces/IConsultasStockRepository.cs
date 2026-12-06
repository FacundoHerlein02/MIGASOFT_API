using BizArticulos.Commands;
using BizArticulos.QueryResults;
using BizCore.Paginacion;

namespace BizArticulos.Interfaces;

/// <summary>Consultas paginadas del stock y el kardex.</summary>
public interface IConsultasStockRepository
{
    /// <summary>Stock de artículos y sucursales vigentes, ordenado por sucursal y descripción del artículo.</summary>
    Task<Pagina<StockArticulo>> GetStockAsync(FiltroStock filtro, CancellationToken ct);

    /// <summary>Kardex completo (también de datos ya dados de baja: es historia), del más nuevo al más viejo.</summary>
    Task<Pagina<MovimientoKardex>> GetKardexAsync(FiltroKardex filtro, CancellationToken ct);
}
