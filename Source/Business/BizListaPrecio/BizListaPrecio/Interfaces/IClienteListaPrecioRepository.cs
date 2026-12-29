using BizCore.Results;
using BizListaPrecio.Entities;

namespace BizListaPrecio.Interfaces;

/// <summary>Las listas que tiene asignadas cada cliente.</summary>
public interface IClienteListaPrecioRepository
{
    /// <summary>true si el cliente existe y no está dado de baja.</summary>
    Task<bool> ExisteClienteAsync(int clienteId, CancellationToken ct);

    /// <summary>Listas sin baja asignadas al cliente, ordenadas por código. Las inactivas, solo si se piden.</summary>
    Task<IReadOnlyList<ListaPrecio>> GetListasAsync(int clienteId, bool incluirInactivas, CancellationToken ct);

    /// <summary>Asigna la lista. Si ya la tenía → LPR_LISTA_YA_ASIGNADA.</summary>
    Task<Result> AddAsync(int userId, int clienteId, int listaPrecioId, CancellationToken ct);

    /// <summary>Quita la lista (baja lógica). Si no la tenía → LPR_LISTA_NO_ASIGNADA.</summary>
    Task<Result> SoftDeleteAsync(int userId, int clienteId, int listaPrecioId, CancellationToken ct);
}
