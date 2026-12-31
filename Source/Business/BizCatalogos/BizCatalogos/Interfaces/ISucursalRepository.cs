using BizCatalogos.Entities;
using BizCatalogos.QueryResults;
using BizCore.Results;

namespace BizCatalogos.Interfaces;

/// <summary>Persistencia de las sucursales. Una sucursal dada de baja no se lee ni se modifica.</summary>
public interface ISucursalRepository
{
    /// <summary>Sucursales vigentes, ordenadas por código.</summary>
    Task<IReadOnlyList<Sucursal>> GetVigentesAsync(CancellationToken ct);

    /// <summary>Una sucursal vigente. Si no existe → CAT_SUCURSAL_NO_ENCONTRADA.</summary>
    Task<Result<Sucursal>> GetByIdAsync(int id, CancellationToken ct);

    /// <summary>
    /// Qué datos ya tomó otra sucursal. Código y descripción cuentan solo entre las vigentes; el prefijo, también entre
    /// las dadas de baja y las series que ya numeraron con él. excluirId deja afuera a la propia sucursal.
    /// </summary>
    Task<DatosSucursalEnUso> BuscarEnUsoAsync(string codigo, string descripcion, string prefijo, int? excluirId, CancellationToken ct);

    /// <summary>true si la sucursal ya tiene alguna serie de numeración: desde ahí su prefijo es parte de sus documentos.</summary>
    Task<bool> TieneNumeracionAsync(int id, CancellationToken ct);

    /// <summary>true si el punto de venta existe, está activo y no está dado de baja.</summary>
    Task<bool> ExistePuntoVentaAsync(int puntoVentaId, CancellationToken ct);

    /// <summary>true si el cliente existe, está activo y está marcado como consumidor final.</summary>
    Task<bool> ExisteConsumidorFinalAsync(int clienteId, CancellationToken ct);

    /// <summary>true si le queda stock de artículos o de envases.</summary>
    Task<bool> TieneStockAsync(int id, CancellationToken ct);

    /// <summary>Inserta y devuelve la sucursal con su Id. Un dato repetido → CAT_SUCURSAL_*_EN_USO.</summary>
    Task<Result<Sucursal>> AddAsync(Sucursal sucursal, CancellationToken ct);

    /// <summary>
    /// Guarda código, descripción, prefijo, punto de venta y consumidor final. Un dato repetido → CAT_SUCURSAL_*_EN_USO; otra versión →
    /// GEN_REGISTRO_MODIFICADO.
    /// </summary>
    Task<Result<Sucursal>> UpdateAsync(Sucursal sucursal, CancellationToken ct);

    /// <summary>Baja lógica. Si cambió la versión → GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct);
}
