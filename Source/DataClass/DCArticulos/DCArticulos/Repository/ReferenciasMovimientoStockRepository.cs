using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCArticulos.Repository;

public class ReferenciasMovimientoStockRepository(AppDbContext dbContext) : IReferenciasMovimientoStock
{
    public Task<TipoMovimientoStock?> GetTipoAsync(int tipoComprobanteId, CancellationToken ct) =>
        dbContext.TipoComprobante
            .Where(t => t.Id == tipoComprobanteId && t.Activo && !t.IsDeleted)
            .Select(t => new TipoMovimientoStock(t.Id, t.Codigo, t.Descripcion, t.ImpactoStock, t.TipoComprobanteGrupo.Codigo))
            .FirstOrDefaultAsync(ct);

    public Task<TipoMovimientoStock?> GetTipoPorCodigoAsync(string codigo, CancellationToken ct) =>
        dbContext.TipoComprobante
            .Where(t => t.Codigo == codigo && t.Activo && !t.IsDeleted)
            .Select(t => new TipoMovimientoStock(t.Id, t.Codigo, t.Descripcion, t.ImpactoStock, t.TipoComprobanteGrupo.Codigo))
            .FirstOrDefaultAsync(ct);

    public Task<bool> ExisteSucursalAsync(int sucursalId, CancellationToken ct) =>
        dbContext.Sucursal.AnyAsync(s => s.Id == sucursalId && !s.IsDeleted, ct);

    public async Task<IReadOnlyList<ArticuloMovible>> GetArticulosAsync(IReadOnlyCollection<int> articuloIds, CancellationToken ct) =>
        await dbContext.Articulo
            .Where(a => articuloIds.Contains(a.Id) && !a.IsDeleted)
            .Select(a => new ArticuloMovible(a.Id, a.Codigo, a.Activo, a.ControlaStock))
            .ToListAsync(ct);
}
