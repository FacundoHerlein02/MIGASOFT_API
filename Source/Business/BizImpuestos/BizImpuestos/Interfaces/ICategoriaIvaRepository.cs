using BizImpuestos.Entities;

namespace BizImpuestos.Interfaces;

/// <summary>Categorías de IVA de los clientes (responsable inscripto, monotributo…). Se cargan solo por script.</summary>
public interface ICategoriaIvaRepository
{
    /// <summary>Categorías sin baja, ordenadas por descripción.</summary>
    Task<IReadOnlyList<CategoriaIVA>> GetVigentesAsync(CancellationToken ct);
}
