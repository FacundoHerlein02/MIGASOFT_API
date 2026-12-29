using BizCore.Interfaces;
using BizCore.Results;
using BizListaPrecio.Entities;

namespace BizListaPrecio.Interfaces;

/// <summary>
/// Persistencia de la cabecera de las listas. El alta y la modificación devuelven la lista guardada, con su versión
/// nueva; un código repetido → LPR_LISTA_CODIGO_EN_USO. Una lista dada de baja no se lee ni se modifica.
/// </summary>
public interface IListaPrecioRepository : IGenericRepository<ListaPrecio>
{
    /// <summary>Listas sin baja, ordenadas por código. Las inactivas, solo si se piden.</summary>
    Task<IReadOnlyList<ListaPrecio>> GetAllAsync(bool incluirInactivas, CancellationToken ct);

    /// <summary>Una lista sin baja, activa o no. Si no existe → LPR_LISTA_NO_ENCONTRADA.</summary>
    Task<Result<ListaPrecio>> GetByIdAsync(int id, CancellationToken ct);

    /// <summary>La lista predeterminada de la moneda, o null si no hay.</summary>
    Task<ListaPrecio?> GetPredeterminadaAsync(int monedaId, CancellationToken ct);

    /// <summary>Hay otra lista vigente con ese código. excluirId deja afuera a la propia.</summary>
    Task<bool> ExisteCodigoAsync(string codigo, int? excluirId, CancellationToken ct);

    /// <summary>true si la moneda existe y está activa.</summary>
    Task<bool> ExisteMonedaAsync(int monedaId, CancellationToken ct);

    /// <summary>true si la tiene asignada algún cliente vigente.</summary>
    Task<bool> TieneClientesAsync(int id, CancellationToken ct);

    /// <summary>
    /// Le saca la marca a la predeterminada de la moneda, si es otra que excluirId. Va en la misma transacción que marca la
    /// nueva, y antes: el índice único no admite dos.
    /// </summary>
    Task QuitarPredeterminadaAsync(int userId, int monedaId, int? excluirId, CancellationToken ct);

    /// <summary>Baja lógica. Si la versión no coincide → GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct);
}
