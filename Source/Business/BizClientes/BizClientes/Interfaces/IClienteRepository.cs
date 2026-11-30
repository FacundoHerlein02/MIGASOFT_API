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

    /// <summary>true si el cliente existe y no está borrado.</summary>
    Task<bool> ExisteAsync(int clienteId, CancellationToken ct);

    /// <summary>
    /// Sincroniza cliente, direcciones y contactos con el estado final. Chequea el RowVersion del cliente:
    /// si otro usuario lo modificó, devuelve GEN_REGISTRO_MODIFICADO. Debe correr dentro de una transacción.
    /// </summary>
    Task<Result> UpdateAsync(
        int userId,
        Cliente cliente,
        IReadOnlyList<ClienteDireccion> direcciones,
        IReadOnlyList<ClienteContacto> contactos,
        CancellationToken ct);

    /// <summary>Baja lógica del cliente, sus direcciones y sus contactos, chequeando el RowVersion.</summary>
    Task<Result> SoftDeleteAsync(int userId, int clienteId, byte[] rowVersion, CancellationToken ct);
}