using BizCore.Results;
using BizEnvases.Entities;
using BizEnvases.QueryResults;

namespace BizEnvases.Interfaces
{
    public interface IEnvaseKardexRepository
    {
        Task<Result<EnvaseKardex>> GetByIdAsync(int id, CancellationToken ct);
        Task<IEnumerable<EnvaseKardex>> GetByClienteAsync(int idCliente, CancellationToken ct);
        Task<IEnumerable<EnvaseKardexMovimientosQueryResult>> GetAllMovimientosKardexAsync(int idCliente, CancellationToken ct);
        Task<Result> RegistrarMovimientoAsync(int userId,IEnumerable<EnvaseKardex> movimientos,CancellationToken ct); // modifica Kardex, Stock, saldo del cliente
    }
}
