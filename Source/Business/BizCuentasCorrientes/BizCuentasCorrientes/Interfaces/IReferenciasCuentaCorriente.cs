namespace BizCuentasCorrientes.Interfaces;

/// <summary>
/// Lecturas de validación de los casos de uso de cuenta corriente. Conoce al cliente solo por su Id:
/// BizCuentasCorrientes nunca referencia a BizClientes.
/// </summary>
public interface IReferenciasCuentaCorriente
{
    /// <summary>El cliente existe y no está borrado.</summary>
    Task<bool> ExisteClienteAsync(int clienteId, CancellationToken ct);

    /// <summary>true si es el cliente fijo para vender a quien no da sus datos.</summary>
    Task<bool> EsConsumidorFinalAsync(int clienteId, CancellationToken ct);

    /// <summary>La moneda existe y no está borrada.</summary>
    Task<bool> ExisteMonedaAsync(int monedaId, CancellationToken ct);

    /// <summary>El cliente ya es titular de una cuenta vigente en esa moneda.</summary>
    Task<bool> ExisteCuentaAsync(int clienteId, int monedaId, CancellationToken ct);

    /// <summary>Algún comprobante vigente de la cuenta tiene cuotas con saldo sin imputar.</summary>
    Task<bool> TieneDeudaPendienteAsync(int cuentaId, CancellationToken ct);

    /// <summary>
    /// Algún comprobante vigente de la cuenta a nombre de ese cliente (lo que compró él) tiene cuotas con saldo sin imputar.
    /// </summary>
    Task<bool> TieneDeudaPendienteDeClienteAsync(int cuentaId, int clienteId, CancellationToken ct);

    /// <summary>El cliente ya es autorizado vigente de la cuenta.</summary>
    Task<bool> EsAutorizadoAsync(int cuentaId, int clienteId, CancellationToken ct);

    /// <summary>El cliente es autorizado vigente de la cuenta y no está suspendido: puede comprar.</summary>
    Task<bool> EsAutorizadoHabilitadoAsync(int cuentaId, int clienteId, CancellationToken ct);
}
