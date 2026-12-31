using BizClientes.Entities;
using BizClientes.QueryResults;

namespace BizClientes.Interfaces;

/// <summary>
/// Consultas de solo lectura para validar el alta, la modificación y la baja de cliente contra la base.
/// Devuelve hechos; qué error corresponde lo decide el caso de uso.
/// </summary>
public interface IReferenciasCliente
{
    /// <summary>
    /// true si otro cliente no borrado ya usa ese CUIT. En la modificación se excluye al propio cliente. Los consumidores
    /// finales llevan todos el de la empresa: entre ellos no cuenta como repetido.
    /// </summary>
    Task<bool> ExisteCuitAsync(string cuit, bool esConsumidorFinal, int? excluirClienteId, CancellationToken ct);

    /// <summary>true si otro cliente no borrado ya usa ese código. En la modificación se excluye al propio cliente.</summary>
    Task<bool> ExisteCodigoAsync(string codigo, int? excluirClienteId, CancellationToken ct);

    /// <summary>true si alguna sucursal vigente lo tiene asignado como su consumidor final.</summary>
    Task<bool> EsConsumidorFinalDeSucursalAsync(int clienteId, CancellationToken ct);

    /// <summary>Código de la categoría de IVA (CodigosCategoriaIVA). null si no existe.</summary>
    Task<string?> GetCodigoCategoriaIvaAsync(int categoriaIvaId, CancellationToken ct);

    /// <summary>true si el cliente es titular o autorizado de alguna cuenta corriente vigente.</summary>
    Task<bool> TieneCuentaCorrienteAsync(int clienteId, CancellationToken ct);

    /// <summary>Categoría de IVA, localidades, tipos de dirección y moneda (si viene) que no existen.</summary>
    Task<IReadOnlyList<ReferenciaInexistente>> BuscarInexistentesAsync(
        int categoriaIVAId, IReadOnlyList<ClienteDireccion> direcciones, int? monedaId, CancellationToken ct);

    /// <summary>Tipos de contacto no borrados con su formato. Un id que no vuelve, no existe.</summary>
    Task<IReadOnlyList<TipoContactoFormato>> ObtenerTiposContactoAsync(IEnumerable<int> tipoContactoIds, CancellationToken ct);
}
