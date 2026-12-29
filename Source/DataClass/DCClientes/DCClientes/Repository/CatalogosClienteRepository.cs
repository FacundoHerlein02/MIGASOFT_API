using BizClientes.Entities;
using BizClientes.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCClientes.Repository;

// Catálogos chicos y sembrados: se traen completos (solo lo vigente), sin paginar.
public class CatalogosClienteRepository(AppDbContext dbContext) : ICatalogosClienteRepository
{
    public async Task<IReadOnlyList<TipoDireccion>> GetTiposDireccionAsync(CancellationToken ct) =>
        await dbContext.TipoDireccion
            .Where(t => t.Activo && !t.IsDeleted)
            .OrderBy(t => t.Descripcion)
            .Select(t => new TipoDireccion { Id = t.Id, Descripcion = t.Descripcion, Activo = t.Activo })
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TipoContacto>> GetTiposContactoAsync(CancellationToken ct) =>
        await dbContext.TipoContacto
            .Where(t => t.Activo && !t.IsDeleted)
            .OrderBy(t => t.Descripcion)
            .Select(t => new TipoContacto { Id = t.Id, Descripcion = t.Descripcion, Formato = t.Formato, Activo = t.Activo })
            .ToListAsync(ct);
}
