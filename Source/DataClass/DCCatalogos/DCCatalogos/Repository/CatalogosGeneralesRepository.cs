using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCCatalogos.Repository;

// Catálogos chicos y sembrados: se traen completos (solo lo vigente), sin paginar.
public class CatalogosGeneralesRepository(AppDbContext dbContext) : ICatalogosGeneralesRepository
{
    public async Task<IReadOnlyList<Moneda>> GetMonedasAsync(CancellationToken ct) =>
        await dbContext.Moneda
            .Where(m => m.Activo && !m.IsDeleted)
            .OrderBy(m => m.Codigo)
            .Select(m => new Moneda { Id = m.Id, Codigo = m.Codigo, Descripcion = m.Descripcion, Activo = m.Activo })
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Provincia>> GetProvinciasAsync(CancellationToken ct) =>
        await dbContext.Provincia
            .Where(p => p.Activo && !p.IsDeleted)
            .OrderBy(p => p.Nombre)
            .Select(p => new Provincia { Id = p.Id, Codigo = p.Codigo, Nombre = p.Nombre, Activo = p.Activo })
            .ToListAsync(ct);
}
