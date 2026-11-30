using BizCore.Results;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.Interfaces;

/// <summary>
/// Persistencia de los autorizados de una cuenta corriente. Un autorizado siempre se busca dentro de su cuenta:
/// el de otra cuenta, el desvinculado o el de una cuenta borrada no existe.
/// </summary>
public interface IAutorizadoCuentaCorrienteRepository
{
    /// <summary>
    /// Inserta el autorizado y devuelve su Id. Si el cliente ya está autorizado en la cuenta (índice único),
    /// devuelve CCT_AUTORIZADO_DUPLICADO.
    /// </summary>
    Task<Result<ClienteCuentaCorrienteAutorizado>> AddAsync(
        int userId, ClienteCuentaCorrienteAutorizado autorizado, CancellationToken ct);

    /// <summary>
    /// Modifica observaciones y activo comparando contra el RowVersion. Si ya no existe o cambió su versión,
    /// devuelve GEN_REGISTRO_MODIFICADO.
    /// </summary>
    Task<Result> UpdateAsync(int userId, ClienteCuentaCorrienteAutorizado autorizado, CancellationToken ct);

    /// <summary>Baja lógica. Si ya no existe o cambió su versión, devuelve GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct);

    /// <summary>Detalle de un autorizado de la cuenta, con su deuda. 404 si no existe en esa cuenta.</summary>
    Task<Result<AutorizadoDetalle>> GetDetalleAsync(int cuentaId, int id, CancellationToken ct);

    /// <summary>Autorizados vigentes de la cuenta, con la deuda de cada uno.</summary>
    Task<IReadOnlyList<AutorizadoDetalle>> GetByCuentaAsync(int cuentaId, CancellationToken ct);
}
