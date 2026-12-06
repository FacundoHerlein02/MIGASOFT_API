using BizImpuestos.Entities;

namespace BizImpuestos.Interfaces;

/// <summary>Alícuotas de IVA de ARCA.</summary>
public interface IAlicuotaIvaRepository
{
    /// <summary>Alícuotas sin baja, ordenadas por porcentaje.</summary>
    Task<IReadOnlyList<AlicuotaIVA>> GetVigentesAsync(CancellationToken ct);
}
