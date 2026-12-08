using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCSeguridad.Repository;

public class OpcionRepository(AppDbContext dbContext) : IOpcionRepository
{
    // Trae el menú entero a propósito: es un catálogo chico que solo se carga por script, y para saber si una carpeta se
    // ve hay que conocer todo lo que cuelga de ella.
    public async Task<IReadOnlyList<OpcionCatalogo>> GetActivasAsync(CancellationToken ct) =>
        await dbContext.Opcion
            .AsNoTracking()
            .Where(o => !o.IsDeleted && o.Activo)
            .Select(o => new OpcionCatalogo(
                o.Id, o.PadreId, o.Codigo, o.Descripcion, o.Tooltip, o.Icono, o.Orden,
                o.Permiso != null ? o.Permiso.Codigo : null))
            .ToListAsync(ct);
}
