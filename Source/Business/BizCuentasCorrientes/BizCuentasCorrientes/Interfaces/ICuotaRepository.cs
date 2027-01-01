using BizCuentasCorrientes.Domain;

namespace BizCuentasCorrientes.Interfaces;

/// <summary>Persistencia de las cuotas de un comprobante (ComprobanteVencimiento). Solo inserción: una cuota no se modifica.</summary>
public interface ICuotaRepository
{
    /// <summary>Guarda las cuotas de un comprobante ya grabado, dentro de la transacción que lo emite.</summary>
    Task AddAsync(int userId, int comprobanteId, IReadOnlyList<Cuota> cuotas, CancellationToken ct);
}
