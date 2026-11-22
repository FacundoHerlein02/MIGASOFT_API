using BizCore.Results;
using BizEnvases.Domain;
using BizEnvases.Entities;
using BizEnvases.QueryResults;

namespace BizEnvases.Interfaces;

public interface IEnvaseKardexRepository
{
    Task<Result<EnvaseKardex>> GetByIdAsync(int id, CancellationToken ct);
    Task<IEnumerable<EnvaseKardex>> GetByClienteAsync(int idCliente, CancellationToken ct);
    Task<IEnumerable<EnvaseKardexMovimientosQueryResult>> GetAllMovimientosKardexAsync(int idCliente, CancellationToken ct);

    /// <summary>
    /// Guarda los movimientos y aplica los deltas ya calculados en una única transacción.
    /// Cada resta se chequea de forma atómica en la base; ante el primer fallo no se guarda nada.
    /// </summary>
    Task<ResultadoRegistroKardex> RegistrarMovimientosAsync(
        int userId,
        IReadOnlyList<EnvaseKardex> movimientos,
        IReadOnlyList<DeltaStock> deltasStock,
        IReadOnlyList<DeltaSaldo> deltasSaldo,
        CancellationToken ct);
}
