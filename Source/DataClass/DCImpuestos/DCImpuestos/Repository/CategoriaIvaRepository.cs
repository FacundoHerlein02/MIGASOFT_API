using BizImpuestos.Entities;
using BizImpuestos.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCImpuestos.Repository;

// Catálogo chico y sembrado: se trae completo (solo lo vigente), sin paginar.
public class CategoriaIvaRepository(AppDbContext dbContext) : ICategoriaIvaRepository
{
    public async Task<IReadOnlyList<CategoriaIVA>> GetVigentesAsync(CancellationToken ct) =>
        await dbContext.CategoriaIVA
            .Where(c => !c.IsDeleted)
            .OrderBy(c => c.Descripcion)
            .Select(c => new CategoriaIVA
            {
                Id = c.Id,
                Codigo = c.Codigo,
                Descripcion = c.Descripcion,
                CodigoArca = c.CodigoArca,
                LetraFactura = c.LetraFactura
            })
            .ToListAsync(ct);
}
