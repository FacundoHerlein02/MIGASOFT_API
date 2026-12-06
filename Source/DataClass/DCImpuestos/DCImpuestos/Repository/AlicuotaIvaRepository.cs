using BizImpuestos.Entities;
using BizImpuestos.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCImpuestos.Repository;

// Catálogo chico y sembrado: se trae completo (solo lo vigente), sin paginar.
public class AlicuotaIvaRepository(AppDbContext dbContext) : IAlicuotaIvaRepository
{
    public async Task<IReadOnlyList<AlicuotaIVA>> GetVigentesAsync(CancellationToken ct) =>
        await dbContext.AlicuotaIVA
            .Where(a => !a.IsDeleted)
            .OrderBy(a => a.Alicuota)
            .Select(a => new AlicuotaIVA
            {
                Id = a.Id,
                CodigoArca = a.CodigoArca,
                Descripcion = a.Descripcion,
                Alicuota = a.Alicuota
            })
            .ToListAsync(ct);
}
