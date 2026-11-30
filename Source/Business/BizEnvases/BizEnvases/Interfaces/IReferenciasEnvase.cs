using BizEnvases.Entities;
using BizEnvases.QueryResults;

namespace BizEnvases.Interfaces;

/// <summary>
/// Lecturas de validación de los casos de uso de envases. Un registro dado de baja cuenta como inexistente.
/// BizEnvases no referencia a BizClientes: al cliente lo conoce solo por su Id.
/// </summary>
public interface IReferenciasEnvase
{
    /// <summary>Hay otro envase vigente con ese código. excluirEnvaseId deja afuera al propio envase en una modificación.</summary>
    Task<bool> ExisteCodigoAsync(string codigo, int? excluirEnvaseId, CancellationToken ct);

    /// <summary>Envases, sucursales y clientes de los movimientos que no existen o están dados de baja. Sin cliente (0 o null) es un ajuste.</summary>
    Task<IReadOnlyList<ReferenciaInexistente>> BuscarInexistentesAsync(IReadOnlyList<EnvaseKardex> movimientos, CancellationToken ct);

    /// <summary>true si el envase tiene stock en alguna sucursal vigente.</summary>
    Task<bool> TieneStockAsync(int envaseId, CancellationToken ct);

    /// <summary>true si algún cliente vigente tiene ese envase prestado sin devolver.</summary>
    Task<bool> LoAdeudanClientesAsync(int envaseId, CancellationToken ct);
}
