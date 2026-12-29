using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCatalogos.QueryResults;
using BizCore.Results;
using DCCore.Persistence;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCCatalogos.Repository;

public class SucursalRepository(AppDbContext dbContext, TimeProvider timeProvider) : ISucursalRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_Sucursal_Codigo"] = Errors.Catalogos.SucursalCodigoEnUso,
        ["UX_Sucursal_Descripcion"] = Errors.Catalogos.SucursalDescripcionEnUso,
        ["UX_Sucursal_Prefijo"] = Errors.Catalogos.SucursalPrefijoEnUso
    };

    private DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    private IQueryable<Models.Sucursal> Vigentes => dbContext.Sucursal.Where(s => !s.IsDeleted);

    // Las sucursales de una empresa son pocas: se traen completas, sin paginar.
    public async Task<IReadOnlyList<Sucursal>> GetVigentesAsync(CancellationToken ct) =>
        await Vigentes
            .OrderBy(s => s.Codigo)
            .Select(s => new Sucursal { Id = s.Id, Codigo = s.Codigo, Descripcion = s.Descripcion, Prefijo = s.Prefijo })
            .ToListAsync(ct);

    public async Task<Result<Sucursal>> GetByIdAsync(int id, CancellationToken ct)
    {
        var sucursal = await Vigentes
            .Where(s => s.Id == id)
            .Select(s => new Sucursal { Id = s.Id, Codigo = s.Codigo, Descripcion = s.Descripcion, Prefijo = s.Prefijo })
            .FirstOrDefaultAsync(ct);

        return sucursal is null
            ? Result<Sucursal>.Failure(Errors.Catalogos.SucursalNoEncontrada)
            : Result<Sucursal>.Success(sucursal);
    }

    public async Task<DatosSucursalEnUso> BuscarEnUsoAsync(
        string codigo, string descripcion, string prefijo, int? excluirId, CancellationToken ct)
    {
        var otras = dbContext.Sucursal.Where(s => excluirId == null || s.Id != excluirId);

        return new DatosSucursalEnUso(
            Codigo: await otras.AnyAsync(s => s.Codigo == codigo && !s.IsDeleted, ct),
            Descripcion: await otras.AnyAsync(s => s.Descripcion == descripcion && !s.IsDeleted, ct),
            // Sin filtro de baja, y mirando también las series: un prefijo que ya numeró documentos no se repite nunca.
            Prefijo: await otras.AnyAsync(s => s.Prefijo == prefijo || s.SecuenciaNumerica.Any(n => n.Prefijo == prefijo), ct));
    }

    public Task<bool> TieneNumeracionAsync(int id, CancellationToken ct) =>
        dbContext.SecuenciaNumerica.AnyAsync(n => n.SucursalId == id, ct);

    public async Task<bool> TieneStockAsync(int id, CancellationToken ct) =>
        await dbContext.ArticuloStock.AnyAsync(s => s.SucursalId == id && s.Stock > 0, ct)
        || await dbContext.EnvaseStock.AnyAsync(s => s.SucursalId == id && s.Stock > 0, ct);

    public async Task<Result<Sucursal>> AddAsync(Sucursal sucursal, CancellationToken ct)
    {
        var row = new Models.Sucursal
        {
            Codigo = sucursal.Codigo,
            Descripcion = sucursal.Descripcion,
            Prefijo = sucursal.Prefijo,
            CreateUserId = sucursal.CreateUserId,
            CreatedDateUtc = AhoraUtc
        };

        dbContext.Sucursal.Add(row);
        return await GuardarAsync(row, ct);
    }

    public async Task<Result<Sucursal>> UpdateAsync(Sucursal sucursal, CancellationToken ct)
    {
        var row = await Vigentes.FirstOrDefaultAsync(s => s.Id == sucursal.Id, ct);
        if (row is null)
            return Result<Sucursal>.Failure(Errors.Catalogos.SucursalNoEncontrada);

        row.Codigo = sucursal.Codigo;
        row.Descripcion = sucursal.Descripcion;
        row.Prefijo = sucursal.Prefijo;
        row.UpdatedUserId = sucursal.UpdatedUserId;
        row.UpdatedDateUtc = AhoraUtc;
        return await GuardarAsync(row, ct);
    }

    public async Task<Result> SoftDeleteAsync(int userId, int id, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var filas = await Vigentes
            .Where(s => s.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsDeleted, true)
                .SetProperty(x => x.DeletedUserId, userId)
                .SetProperty(x => x.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.Catalogos.SucursalNoEncontrada) : Result.Success();
    }

    private async Task<Result<Sucursal>> GuardarAsync(Models.Sucursal row, CancellationToken ct) =>
        await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result<Sucursal>.Failure(error)
            : Result<Sucursal>.Success(new Sucursal
            {
                Id = row.Id,
                Codigo = row.Codigo,
                Descripcion = row.Descripcion,
                Prefijo = row.Prefijo
            });
}
