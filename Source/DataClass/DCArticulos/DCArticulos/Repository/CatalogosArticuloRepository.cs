using BizArticulos.Entities;
using BizArticulos.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCArticulos.Repository;

// Catálogos chicos y sembrados: se traen completos (solo los vigentes), sin paginar.
public class CatalogosArticuloRepository(AppDbContext dbContext) : ICatalogosArticuloRepository
{
    public async Task<IReadOnlyList<ArticuloTipo>> GetTiposAsync(CancellationToken ct) =>
        await dbContext.ArticuloTipo
            .Where(t => t.Activo && !t.IsDeleted)
            .OrderBy(t => t.Descripcion)
            .Select(t => new ArticuloTipo { Id = t.Id, Descripcion = t.Descripcion, Activo = t.Activo })
            .ToListAsync(ct);

    public async Task<IReadOnlyList<UnidadMedida>> GetUnidadesMedidaAsync(CancellationToken ct) =>
        await dbContext.UnidadMedida
            .Where(u => u.Activo && !u.IsDeleted)
            .OrderBy(u => u.Descripcion)
            .Select(u => new UnidadMedida { Id = u.Id, Descripcion = u.Descripcion, Simbolo = u.Simbolo, Activo = u.Activo })
            .ToListAsync(ct);
}
