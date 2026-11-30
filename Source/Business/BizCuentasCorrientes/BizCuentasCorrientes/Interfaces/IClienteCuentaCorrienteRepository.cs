using BizCore.Results;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.Interfaces;

/// <summary>Persistencia de las cuentas corrientes de clientes. Las cuentas borradas nunca se devuelven.</summary>
public interface IClienteCuentaCorrienteRepository
{
    /// <summary>
    /// Inserta la cuenta y devuelve su Id y su RowVersion. Si el cliente ya tiene una cuenta en esa moneda
    /// (índice único), devuelve CCT_CUENTA_DUPLICADA.
    /// </summary>
    Task<Result<ClienteCuentaCorriente>> AddAsync(int userId, ClienteCuentaCorriente cuentaCorriente, CancellationToken ct);

    /// <summary>
    /// Modifica límite, observaciones y activo de cuentas existentes, comparando contra el RowVersion de cada una.
    /// Moneda y titular no cambian. Si una cuenta ya no existe o cambió su versión, devuelve GEN_REGISTRO_MODIFICADO.
    /// </summary>
    Task<Result> UpdateAsync(int userId, IReadOnlyList<ClienteCuentaCorriente> cuentas, CancellationToken ct);

    /// <summary>
    /// Baja lógica de una cuenta y de sus autorizados. Si la versión no coincide, devuelve GEN_REGISTRO_MODIFICADO.
    /// </summary>
    Task<Result> SoftDeleteAsync(int userId, int cuentaId, byte[] rowVersion, CancellationToken ct);

    /// <summary>
    /// Baja lógica de las cuentas del cliente y de sus autorizados, incluidos aquellos donde el cliente figura
    /// como autorizado de una cuenta ajena.
    /// </summary>
    Task SoftDeleteByClienteAsync(int userId, int clienteId, CancellationToken ct);

    /// <summary>Detalle de una cuenta. 404 si no existe o está borrada.</summary>
    Task<Result<CuentaCorrienteDetalle>> GetDetalleAsync(int cuentaId, CancellationToken ct);

    /// <summary>Cuentas del cliente, una por moneda.</summary>
    Task<IReadOnlyList<CuentaCorrienteDetalle>> GetByClienteAsync(int clienteId, CancellationToken ct);

    /// <summary>Búsqueda por código, razón social o CUIT del titular. MonedaId null = todas.</summary>
    Task<IReadOnlyList<CuentaCorrienteDetalle>> BrowseAsync(string texto, int? monedaId, int limite, CancellationToken ct);

    /// <summary>Clientes vigentes que no son titulares de una cuenta en esa moneda.</summary>
    Task<IReadOnlyList<ClienteSinCuenta>> BuscarClientesSinCuentaAsync(
        int monedaId, string texto, int limite, CancellationToken ct);
}
