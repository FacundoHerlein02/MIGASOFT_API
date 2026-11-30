using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCEnvases.Repository;

/// <summary>Lecturas de validación de envases. Todo registro dado de baja cuenta como inexistente.</summary>
public class ReferenciasEnvaseRepository(AppDbContext dbContext) : IReferenciasEnvase
{
    public Task<bool> ExisteCodigoAsync(string codigo, int? excluirEnvaseId, CancellationToken ct) =>
        dbContext.Envase.AnyAsync(e => e.Codigo == codigo && !e.IsDeleted
            && (excluirEnvaseId == null || e.Id != excluirEnvaseId), ct);

    public async Task<IReadOnlyList<ReferenciaInexistente>> BuscarInexistentesAsync(
        IReadOnlyList<EnvaseKardex> movimientos, CancellationToken ct)
    {
        var inexistentes = new List<ReferenciaInexistente>();

        await AgregarInexistentesAsync(inexistentes, "el envase",
            movimientos.Select(m => m.EnvaseId), dbContext.Envase.Where(e => !e.IsDeleted).Select(e => e.Id), ct);

        await AgregarInexistentesAsync(inexistentes, "la sucursal",
            movimientos.Select(m => m.SucursalId), dbContext.Sucursal.Where(s => !s.IsDeleted).Select(s => s.Id), ct);

        // Sin cliente (0 o null) es un ajuste: no hay cliente que validar.
        await AgregarInexistentesAsync(inexistentes, "el cliente",
            movimientos.Where(m => m.ClienteId is > 0).Select(m => m.ClienteId!.Value),
            dbContext.Cliente.Where(c => !c.IsDeleted).Select(c => c.Id), ct);

        return inexistentes;
    }

    // Una sucursal dada de baja no existe para la API: su stock no se puede mover, así que no cuenta.
    public Task<bool> TieneStockAsync(int envaseId, CancellationToken ct) =>
        dbContext.EnvaseStock.AnyAsync(s => s.EnvaseId == envaseId && s.Stock > 0 && !s.Sucursal.IsDeleted, ct);

    public Task<bool> LoAdeudanClientesAsync(int envaseId, CancellationToken ct) =>
        dbContext.ClienteEnvaseSaldo.AnyAsync(s => s.EnvaseId == envaseId && s.CantidadPrestada > 0 && !s.Cliente.IsDeleted, ct);

    // Una sola consulta por tabla: trae cuáles de los Ids pedidos existen y anota el resto.
    private static async Task AgregarInexistentesAsync(List<ReferenciaInexistente> inexistentes, string campo,
        IEnumerable<int> ids, IQueryable<int> idsVigentes, CancellationToken ct)
    {
        var pedidos = ids.Distinct().ToList();
        if (pedidos.Count == 0)
            return;

        var encontrados = await idsVigentes.Where(id => pedidos.Contains(id)).ToListAsync(ct);
        inexistentes.AddRange(pedidos.Except(encontrados).Select(id => new ReferenciaInexistente(campo, id)));
    }
}
