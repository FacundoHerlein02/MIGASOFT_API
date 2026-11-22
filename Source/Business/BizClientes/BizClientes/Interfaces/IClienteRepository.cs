using BizClientes.Entities;
using BizClientes.QueryResults;
using BizCore.Results;

namespace BizClientes.Interfaces;

public interface IClienteRepository
{
    Task<Result<Cliente>> AddAsync(
        int userId,
        Cliente cliente,
        IReadOnlyList<ClienteDireccion> direcciones,
        IReadOnlyList<ClienteContacto> contactos,
        CancellationToken ct);

    /// <summary>Cliente no borrado con sus hijos no borrados. NotFound si no existe o está borrado.</summary>
    Task<Result<ClienteDetalle>> GetDetalleAsync(int clienteId, CancellationToken ct);
}