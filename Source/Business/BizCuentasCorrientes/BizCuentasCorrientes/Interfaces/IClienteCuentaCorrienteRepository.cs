using BizCore.Results;
using BizCuentasCorrientes.Entities;

namespace BizCuentasCorrientes.Interfaces;

public interface IClienteCuentaCorrienteRepository
{
    Task<Result<ClienteCuentaCorriente>> AddAsync(int userId, ClienteCuentaCorriente cuentaCorriente, CancellationToken ct);
}
