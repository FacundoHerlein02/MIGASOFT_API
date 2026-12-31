using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCArticulos.Repository;

public class ReferenciasArticuloRepository(AppDbContext dbContext) : IReferenciasArticulo
{
    public Task<bool> ExisteCodigoAsync(string codigo, int? excluirArticuloId, CancellationToken ct) =>
        dbContext.Articulo.AnyAsync(a => a.Codigo == codigo && !a.IsDeleted
            && (excluirArticuloId == null || a.Id != excluirArticuloId), ct);

    public async Task<IReadOnlyList<string>> BuscarCodigosEnUsoAsync(
        IReadOnlyList<string> codigos, int? excluirArticuloId, CancellationToken ct)
    {
        if (codigos.Count == 0)
            return [];

        return await dbContext.ArticuloCodigo
            .Where(c => codigos.Contains(c.Codigo) && !c.IsDeleted
                && (excluirArticuloId == null || c.ArticuloId != excluirArticuloId))
            .Select(c => c.Codigo)
            .Distinct()
            .ToListAsync(ct);
    }

    // Una consulta por catálogo, solo para los que se pidieron: son a lo sumo tres búsquedas por clave primaria.
    public async Task<IReadOnlyList<ReferenciaInexistente>> BuscarInexistentesAsync(
        string? articuloTipoId, int? unidadMedidaId, int? alicuotaIvaId, CancellationToken ct)
    {
        var inexistentes = new List<ReferenciaInexistente>();

        if (articuloTipoId is not null
            && !await dbContext.ArticuloTipo.AnyAsync(t => t.Id == articuloTipoId && t.Activo && !t.IsDeleted, ct))
            inexistentes.Add(new ReferenciaInexistente("el tipo de artículo", articuloTipoId));

        if (unidadMedidaId is { } unidadId
            && !await dbContext.UnidadMedida.AnyAsync(u => u.Id == unidadId && u.Activo && !u.IsDeleted, ct))
            inexistentes.Add(new ReferenciaInexistente("la unidad de medida", unidadId.ToString()));

        if (alicuotaIvaId is { } alicuotaId
            && !await dbContext.AlicuotaIVA.AnyAsync(a => a.Id == alicuotaId && !a.IsDeleted, ct))
            inexistentes.Add(new ReferenciaInexistente("la alícuota de IVA", alicuotaId.ToString()));

        return inexistentes;
    }

    public Task<decimal?> GetPorcentajeAlicuotaAsync(int alicuotaIvaId, CancellationToken ct) =>
        dbContext.AlicuotaIVA
            .Where(a => a.Id == alicuotaIvaId && !a.IsDeleted)
            .Select(a => (decimal?)a.Alicuota)
            .FirstOrDefaultAsync(ct);

    public Task<bool> TieneStockAsync(int articuloId, CancellationToken ct) =>
        dbContext.ArticuloStock.AnyAsync(s => s.ArticuloId == articuloId && s.Stock > 0 && !s.Sucursal.IsDeleted, ct);

    public Task<bool> TieneMovimientosAsync(int articuloId, CancellationToken ct) =>
        dbContext.ArticuloKardex.AnyAsync(k => k.ArticuloId == articuloId, ct);
}
