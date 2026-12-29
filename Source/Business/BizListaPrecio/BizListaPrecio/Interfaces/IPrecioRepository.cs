using BizCore.Paginacion;
using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.QueryResults;

namespace BizListaPrecio.Interfaces;

/// <summary>Persistencia de los precios de una lista. Ninguna operación toca la cabecera.</summary>
public interface IPrecioRepository
{
    /// <summary>Precios vigentes de artículos vigentes, ordenados por descripción del artículo.</summary>
    Task<Pagina<PrecioLista>> GetPaginaAsync(FiltroPrecios filtro, CancellationToken ct);

    /// <summary>Los precios vigentes de la lista con esos Id de fila. Los que no son de la lista o tienen baja no vienen.</summary>
    Task<IReadOnlyList<PrecioLista>> GetPorIdsAsync(int listaPrecioId, IReadOnlyCollection<int> detalleIds, CancellationToken ct);

    /// <summary>Precio de cada artículo en la lista, por ArticuloId. El que no tiene precio no viene.</summary>
    Task<IReadOnlyDictionary<int, decimal>> GetPreciosAsync(int listaPrecioId, IReadOnlyCollection<int> articuloIds, CancellationToken ct);

    /// <summary>Código de cada artículo vigente, por Id. El que no existe o tiene baja no viene.</summary>
    Task<IReadOnlyDictionary<int, string>> GetCodigosArticulosAsync(IReadOnlyCollection<int> articuloIds, CancellationToken ct);

    /// <summary>Inserta los precios y devuelve sus Id. Si alguno ya estaba → LPR_PRECIO_DUPLICADO y no guarda ninguno.</summary>
    Task<Result<IReadOnlyList<int>>> AddAsync(int userId, int listaPrecioId, IReadOnlyList<PrecioNuevo> precios, CancellationToken ct);

    /// <summary>Guarda los precios nuevos. Si la versión de alguno no coincide → GEN_REGISTRO_MODIFICADO y no guarda ninguno.</summary>
    Task<Result> UpdateAsync(int userId, int listaPrecioId, IReadOnlyList<PrecioModificado> precios, CancellationToken ct);

    /// <summary>Baja lógica de un precio. Si la versión no coincide → GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result> SoftDeleteAsync(int userId, int listaPrecioId, int detalleId, byte[] rowVersion, CancellationToken ct);
}
