using BizFacturacion.Entities;
using BizFacturacion.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCFacturacion.Repository;

public class TipoMedioPagoRepository(AppDbContext dbContext) : ITipoMedioPagoRepository
{
    // Catálogo chico y sembrado: se trae completo (solo lo vigente), sin paginar.
    public async Task<IReadOnlyList<TipoMedioPago>> GetAllAsync(CancellationToken ct) =>
        await dbContext.TipoMedioPago
            .Where(t => t.Activo && !t.IsDeleted)
            .OrderBy(t => t.Descripcion)
            .Select(t => new TipoMedioPago
            {
                Id = t.Id,
                Codigo = t.Codigo,
                Descripcion = t.Descripcion,
                EsTarjeta = t.EsTarjeta,
                RequiereReferencia = t.RequiereReferencia,
                Activo = t.Activo
            })
            .ToListAsync(ct);
}
