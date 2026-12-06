using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCSeguridad.Repository;

public class PermisoRepository(AppDbContext dbContext) : IPermisoRepository
{
    public async Task<IReadOnlyList<PermisoItem>> GetAllAsync(CancellationToken ct) =>
        await dbContext.Permiso
            .AsNoTracking()
            .Where(p => !p.IsDeleted && p.Activo)
            .OrderBy(p => p.Modulo).ThenBy(p => p.Codigo)
            .Select(p => new PermisoItem(p.Id, p.Codigo, p.Descripcion, p.Modulo))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<int>> BuscarInexistentesAsync(IReadOnlyList<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0)
            return [];

        var existentes = await dbContext.Permiso
            .Where(p => ids.Contains(p.Id) && !p.IsDeleted)
            .Select(p => p.Id)
            .ToListAsync(ct);
        return [.. ids.Except(existentes).Order()];
    }
}
