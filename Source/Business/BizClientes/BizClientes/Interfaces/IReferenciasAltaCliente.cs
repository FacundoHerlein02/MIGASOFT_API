using BizClientes.Commands;
using BizClientes.QueryResults;

namespace BizClientes.Interfaces;

/// <summary>
/// Consultas de solo lectura que necesita el alta de cliente para validar contra la base.
/// Devuelve hechos; qué error corresponde lo decide el caso de uso.
/// </summary>
public interface IReferenciasAltaCliente
{
    Task<bool> ExisteCuitAsync(string cuit, CancellationToken ct);
    Task<bool> ExisteCodigoAsync(string codigo, CancellationToken ct);
    Task<IReadOnlyList<ReferenciaInexistente>> BuscarInexistentesAsync(AltaClienteCommand comando, CancellationToken ct);

    /// <summary>Tipos de contacto no borrados con su formato. Un id que no vuelve, no existe.</summary>
    Task<IReadOnlyList<TipoContactoFormato>> ObtenerTiposContactoAsync(IEnumerable<int> tipoContactoIds, CancellationToken ct);
}
