using System.Linq.Expressions;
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

    private static readonly Expression<Func<Models.Sucursal, Sucursal>> AEntidad = s => new Sucursal
    {
        Id = s.Id,
        Codigo = s.Codigo,
        Descripcion = s.Descripcion,
        Prefijo = s.Prefijo,
        PuntoVentaId = s.PuntoVentaId,
        ClienteConsumidorFinalId = s.ClienteConsumidorFinalId,
        RowVersion = s.RowVersion
    };

    private DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    private IQueryable<Models.Sucursal> Vigentes => dbContext.Sucursal.Where(s => !s.IsDeleted);

    // Las sucursales de una empresa son pocas: se traen completas, sin paginar.
    public async Task<IReadOnlyList<Sucursal>> GetVigentesAsync(CancellationToken ct) =>
        await Vigentes
            .OrderBy(s => s.Codigo)
            .Select(AEntidad)
            .ToListAsync(ct);

    public async Task<Result<Sucursal>> GetByIdAsync(int id, CancellationToken ct)
    {
        var sucursal = await Vigentes
            .Where(s => s.Id == id)
            .Select(AEntidad)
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

    public Task<bool> ExistePuntoVentaAsync(int puntoVentaId, CancellationToken ct) =>
        dbContext.PuntoVenta.AnyAsync(p => p.Id == puntoVentaId && p.Activo && !p.IsDeleted, ct);

    public Task<bool> ExisteConsumidorFinalAsync(int clienteId, CancellationToken ct) =>
        dbContext.Cliente.AnyAsync(c => c.Id == clienteId && c.EsConsumidorFinal && c.Activo && !c.IsDeleted, ct);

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
            PuntoVentaId = sucursal.PuntoVentaId,
            ClienteConsumidorFinalId = sucursal.ClienteConsumidorFinalId,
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

        // La fila se leyó recién: EF tiene que comparar contra la versión que vio quien edita.
        dbContext.Entry(row).Property(s => s.RowVersion).OriginalValue = sucursal.RowVersion;

        row.Codigo = sucursal.Codigo;
        row.Descripcion = sucursal.Descripcion;
        row.Prefijo = sucursal.Prefijo;
        row.PuntoVentaId = sucursal.PuntoVentaId;
        row.ClienteConsumidorFinalId = sucursal.ClienteConsumidorFinalId;
        row.UpdatedUserId = sucursal.UpdatedUserId;
        row.UpdatedDateUtc = AhoraUtc;
        return await GuardarAsync(row, ct);
    }

    // ExecuteUpdate no chequea la versión: va a mano en el Where, y 0 filas significa que otro usuario la modificó.
    public async Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var filas = await Vigentes
            .Where(s => s.Id == id && s.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsDeleted, true)
                .SetProperty(x => x.DeletedUserId, userId)
                .SetProperty(x => x.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.Generales.RegistroModificado) : Result.Success();
    }

    private async Task<Result<Sucursal>> GuardarAsync(Models.Sucursal row, CancellationToken ct) =>
        await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result<Sucursal>.Failure(error)
            : Result<Sucursal>.Success(new Sucursal
            {
                Id = row.Id,
                Codigo = row.Codigo,
                Descripcion = row.Descripcion,
                Prefijo = row.Prefijo,
                PuntoVentaId = row.PuntoVentaId,
                ClienteConsumidorFinalId = row.ClienteConsumidorFinalId,
                RowVersion = row.RowVersion
            });
}
