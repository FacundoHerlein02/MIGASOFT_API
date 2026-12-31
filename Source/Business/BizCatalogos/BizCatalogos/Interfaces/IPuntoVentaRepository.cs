using BizCatalogos.Entities;
using BizCore.Results;

namespace BizCatalogos.Interfaces;

/// <summary>Persistencia de los puntos de venta. Uno dado de baja no se lee ni se modifica.</summary>
public interface IPuntoVentaRepository
{
    /// <summary>Puntos de venta sin baja, ordenados por número. Los inactivos, solo si se piden.</summary>
    Task<IReadOnlyList<PuntoVenta>> GetAllAsync(bool incluirInactivos, CancellationToken ct);

    /// <summary>Un punto de venta sin baja, activo o no. Si no existe → CAT_PUNTO_VENTA_NO_ENCONTRADO.</summary>
    Task<Result<PuntoVenta>> GetByIdAsync(int id, CancellationToken ct);

    /// <summary>
    /// Igual que <see cref="GetByIdAsync"/>, pero deja la fila bloqueada hasta el fin de la transacción: espera a las
    /// emisiones en curso con ese punto de venta y no deja empezar otras. Exige una transacción abierta.
    /// </summary>
    Task<Result<PuntoVenta>> GetByIdBloqueadoAsync(int id, CancellationToken ct);

    /// <summary>true si el número ya lo tiene otro, también entre los dados de baja. excluirId deja afuera al propio.</summary>
    Task<bool> ExisteNumeroAsync(short numero, int? excluirId, CancellationToken ct);

    /// <summary>true si el número ya tiene algún contador: desde ahí es parte de los comprobantes.</summary>
    Task<bool> TieneNumeracionAsync(short numero, CancellationToken ct);

    /// <summary>true si lo usa una sucursal vigente.</summary>
    Task<bool> LoUsanSucursalesAsync(int id, CancellationToken ct);

    /// <summary>Inserta y devuelve el punto de venta con su Id. Número repetido → CAT_PUNTO_VENTA_NUMERO_EN_USO.</summary>
    Task<Result<PuntoVenta>> AddAsync(PuntoVenta puntoVenta, CancellationToken ct);

    /// <summary>
    /// Guarda número, descripción y estado. Número repetido → CAT_PUNTO_VENTA_NUMERO_EN_USO; otra versión →
    /// GEN_REGISTRO_MODIFICADO.
    /// </summary>
    Task<Result<PuntoVenta>> UpdateAsync(PuntoVenta puntoVenta, CancellationToken ct);

    /// <summary>Baja lógica. Si cambió la versión → GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct);
}
